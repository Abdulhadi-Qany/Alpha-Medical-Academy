using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Payments;
using AlphaMedicalAcademy.Server.Services.Promotions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class PromotionsModuleTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static PaymentOptions Payment() => new() { DefaultCurrency = "USD", TaxRatePercent = 0m };

    private static DiscountService BuildDiscount(ApplicationDbContext db)
        => new(db, new PricingService(db, Options.Create(Payment())), Options.Create(Payment()));

    private static Guid SeedCourse(ApplicationDbContext db, decimal price)
    {
        var id = Guid.NewGuid();
        db.Courses.Add(new Course { Id = id, Title = "Course", Status = CourseStatus.Published, Price = price });
        return id;
    }

    private static async Task AssertThrowsAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (InvalidOperationException)
        {
            return;
        }
        Assert.Fail("Expected InvalidOperationException.");
    }

    private static Coupon SeedCoupon(ApplicationDbContext db, CouponType type, decimal value, CouponScope scope = CouponScope.All, decimal min = 0m, bool active = true)
    {
        var coupon = new Coupon
        {
            Id = Guid.NewGuid(),
            Code = $"C{Guid.NewGuid():N}"[..10].ToUpperInvariant(),
            Type = type,
            Value = value,
            Currency = "USD",
            Scope = scope,
            MinPurchaseAmount = min,
            PerUserLimit = 1,
            StartsAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(1),
            IsActive = active
        };
        db.Coupons.Add(coupon);
        return coupon;
    }

    private static async Task<DiscountResult> Evaluate(ApplicationDbContext db, Guid courseId, string? code = null, Guid? campaignId = null)
    {
        var items = new List<PricingItemRequest> { new(OrderItemType.Course, courseId, null, 1) };
        return await BuildDiscount(db).EvaluateAsync(new DiscountRequest(Guid.NewGuid(), items, code, campaignId), CancellationToken.None);
    }

    [TestMethod]
    public async Task CouponPercentage_AppliesDiscount()
    {
        using var db = NewContext();
        var courseId = SeedCourse(db, 100m);
        var coupon = SeedCoupon(db, CouponType.Percentage, 10m);
        await db.SaveChangesAsync();

        var result = await Evaluate(db, courseId, coupon.Code);

        Assert.AreEqual(100m, result.Subtotal);
        Assert.AreEqual(10m, result.Discount);
        Assert.AreEqual(90m, result.Total);
        Assert.AreEqual(coupon.Id, result.CouponId);
    }

    [TestMethod]
    public async Task CouponFixedAmount_RespectsMaxDiscountCap()
    {
        using var db = NewContext();
        var courseId = SeedCourse(db, 20m);
        var coupon = SeedCoupon(db, CouponType.FixedAmount, 25m);
        await db.SaveChangesAsync();

        var result = await Evaluate(db, courseId, coupon.Code);

        Assert.AreEqual(20m, result.Discount);
        Assert.AreEqual(0m, result.Total);
    }

    [TestMethod]
    public async Task CouponBelowMinimumPurchase_Throws()
    {
        using var db = NewContext();
        var courseId = SeedCourse(db, 20m);
        var coupon = SeedCoupon(db, CouponType.FixedAmount, 5m, min: 50m);
        await db.SaveChangesAsync();

        await AssertThrowsAsync(() => Evaluate(db, courseId, coupon.Code));
    }

    [TestMethod]
    public async Task CouponWithCampaign_Throws()
    {
        using var db = NewContext();
        var courseId = SeedCourse(db, 100m);
        var coupon = SeedCoupon(db, CouponType.Percentage, 10m);
        var campaign = new Campaign
        {
            Id = Guid.NewGuid(), Name = "Winter", StartsAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            EndsAtUtc = DateTimeOffset.UtcNow.AddDays(1), Status = CampaignStatus.Active,
            DiscountType = CouponType.Percentage, DiscountValue = 20m, Currency = "USD"
        };
        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();

        await AssertThrowsAsync(() => Evaluate(db, courseId, coupon.Code, campaign.Id));
    }

    [TestMethod]
    public async Task CampaignDiscount_AppliesWhenNoCoupon()
    {
        using var db = NewContext();
        var courseId = SeedCourse(db, 100m);
        var campaign = new Campaign
        {
            Id = Guid.NewGuid(), Name = "Winter", StartsAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            EndsAtUtc = DateTimeOffset.UtcNow.AddDays(1), Status = CampaignStatus.Active,
            DiscountType = CouponType.Percentage, DiscountValue = 20m, Currency = "USD"
        };
        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();

        var result = await Evaluate(db, courseId, campaignId: campaign.Id);

        Assert.AreEqual(20m, result.Discount);
        Assert.AreEqual(campaign.Id, result.CampaignId);
    }

    [TestMethod]
    public async Task InactiveCoupon_Throws()
    {
        using var db = NewContext();
        var courseId = SeedCourse(db, 100m);
        var coupon = SeedCoupon(db, CouponType.Percentage, 10m, active: false);
        await db.SaveChangesAsync();

        await AssertThrowsAsync(() => Evaluate(db, courseId, coupon.Code));
    }

    [TestMethod]
    public async Task RecordRedemption_CountsTowardUsageLimit()
    {
        using var db = NewContext();
        var courseId = SeedCourse(db, 100m);
        var coupon = SeedCoupon(db, CouponType.Percentage, 10m);
        var studentId = Guid.NewGuid();
        coupon.UsageLimit = 1;
        await db.SaveChangesAsync();

        await BuildDiscount(db).RecordRedemptionAsync(coupon.Id, studentId, Guid.NewGuid(), 10m, "USD", CancellationToken.None);
        await db.SaveChangesAsync();

        await AssertThrowsAsync(() => Evaluate(db, courseId, coupon.Code));
    }

    [TestMethod]
    public async Task ScholarshipApplyThenApprove_CreatesEnrollment()
    {
        using var db = NewContext();
        var studentId = Guid.NewGuid();
        var courseId = SeedCourse(db, 100m);
        var scholarship = new Scholarship
        {
            Id = Guid.NewGuid(), Name = "Merit", Type = ScholarshipType.Partial, CoveragePercent = 50m,
            Currency = "USD", DurationMonths = 12, StartsAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            EndsAtUtc = DateTimeOffset.UtcNow.AddDays(30), Status = ScholarshipStatus.Active, ApplicationOpen = true
        };
        db.Scholarships.Add(scholarship);
        db.ScholarshipCourses.Add(new ScholarshipCourse { Id = Guid.NewGuid(), ScholarshipId = scholarship.Id, CourseId = courseId });
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "Ada", LastName = "L", Email = "a@test.com", UserName = "a" });
        await db.SaveChangesAsync();
        var service = new ScholarshipService(db);

        var application = await service.ApplyAsync(studentId, scholarship.Id, new ScholarshipApplicationInput("Statement", null, null), CancellationToken.None);
        var reviewed = await service.ReviewAsync(Guid.NewGuid(), application.Id, true, "Approved", null, CancellationToken.None);

        Assert.AreEqual(ScholarshipApplicationStatus.Approved, reviewed.Status);
        var enrollment = await db.Enrollments.SingleAsync(e => e.CourseId == courseId);
        Assert.AreEqual(EnrollmentMethod.Scholarship, enrollment.Method);
        Assert.AreEqual(50m, enrollment.AmountPaid);
    }

    [TestMethod]
    public async Task ScholarshipDoubleApply_Throws()
    {
        using var db = NewContext();
        var studentId = Guid.NewGuid();
        var scholarship = new Scholarship
        {
            Id = Guid.NewGuid(), Name = "Merit", Type = ScholarshipType.Partial, CoveragePercent = 50m,
            Currency = "USD", DurationMonths = 12, StartsAtUtc = DateTimeOffset.UtcNow.AddDays(-1),
            EndsAtUtc = DateTimeOffset.UtcNow.AddDays(30), Status = ScholarshipStatus.Active, ApplicationOpen = true
        };
        db.Scholarships.Add(scholarship);
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "Ada", LastName = "L", Email = "a@test.com", UserName = "a" });
        await db.SaveChangesAsync();
        var service = new ScholarshipService(db);

        await service.ApplyAsync(studentId, scholarship.Id, new ScholarshipApplicationInput("One", null, null), CancellationToken.None);
        await AssertThrowsAsync(
            () => service.ApplyAsync(studentId, scholarship.Id, new ScholarshipApplicationInput("Two", null, null), CancellationToken.None));
    }

    [TestMethod]
    public async Task Organization_EnforcesSeatLimitAndEnrollsMembers()
    {
        using var db = NewContext();
        var courseId = SeedCourse(db, 100m);
        var organization = new Organization { Id = Guid.NewGuid(), Name = "Hospital", Type = OrganizationType.Hospital, AllocatedSeats = 1, Status = OrganizationStatus.Active };
        db.Organizations.Add(organization);
        db.OrganizationCourses.Add(new OrganizationCourse { Id = Guid.NewGuid(), OrganizationId = organization.Id, CourseId = courseId });
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        db.Users.Add(new ApplicationUser { Id = first, FirstName = "A", LastName = "B", Email = "a@test.com", UserName = "a" });
        db.Users.Add(new ApplicationUser { Id = second, FirstName = "C", LastName = "D", Email = "c@test.com", UserName = "c" });
        await db.SaveChangesAsync();
        var service = new OrganizationService(db);

        await service.AllocateMemberAsync(organization.Id, first, CancellationToken.None);
        await AssertThrowsAsync(() => service.AllocateMemberAsync(organization.Id, second, CancellationToken.None));

        var enrollment = await db.Enrollments.SingleAsync(e => e.StudentUserId == first);
        Assert.AreEqual(EnrollmentMethod.InstitutionSponsored, enrollment.Method);
    }

    [TestMethod]
    public async Task Organization_RevokeMember_MarksRevoked()
    {
        using var db = NewContext();
        var organization = new Organization { Id = Guid.NewGuid(), Name = "Hospital", Type = OrganizationType.Hospital, Status = OrganizationStatus.Active };
        db.Organizations.Add(organization);
        var studentId = Guid.NewGuid();
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "A", LastName = "B", Email = "a@test.com", UserName = "a" });
        await db.SaveChangesAsync();
        var service = new OrganizationService(db);

        await service.AllocateMemberAsync(organization.Id, studentId, CancellationToken.None);
        await service.RevokeMemberAsync(organization.Id, studentId, CancellationToken.None);

        var member = await db.OrganizationMembers.SingleAsync(m => m.OrganizationId == organization.Id);
        Assert.AreEqual(OrganizationMemberStatus.Revoked, member.Status);
    }
}