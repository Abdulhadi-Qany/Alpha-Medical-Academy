using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Subscriptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class SubscriptionModuleTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static SubscriptionService BuildService(ApplicationDbContext db, SubscriptionOptions? options = null)
    {
        var subscriptionOptions = Options.Create(options ?? new SubscriptionOptions());
        var paymentOptions = Options.Create(new PaymentOptions { DefaultCurrency = "USD", TaxRatePercent = 0m });
        return new SubscriptionService(db, new NoopEmailSender(), subscriptionOptions, paymentOptions);
    }

    private sealed class NoopEmailSender : AlphaMedicalAcademy.Server.Auth.IEmailSender
    {
        public Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class RecordingEmailSender : AlphaMedicalAcademy.Server.Auth.IEmailSender
    {
        public List<(string Recipient, string Subject)> Sent { get; } = new();

        public Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
        {
            Sent.Add((recipient, subject));
            return Task.CompletedTask;
        }
    }

    private static (Guid StudentId, MembershipPlan Plan) SeedPlan(
        ApplicationDbContext db,
        string name = "Professional",
        decimal monthly = 29m,
        decimal? yearly = 290m,
        int trialDays = 0,
        int? accessLimit = null,
        bool certificateEligible = true)
    {
        var studentId = Guid.NewGuid();
        var plan = new MembershipPlan
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = name.ToLowerInvariant(),
            MonthlyPrice = monthly,
            YearlyPrice = yearly,
            Currency = "USD",
            TrialDays = trialDays,
            AccessLimit = accessLimit,
            CertificateEligible = certificateEligible,
            Status = PlanStatus.Active,
            IsActive = true
        };
        db.Users.Add(new ApplicationUser { Id = studentId, FirstName = "Ada", LastName = "Lovelace", Email = "ada@test.com", UserName = "ada" });
        db.MembershipPlans.Add(plan);
        return (studentId, plan);
    }

    [TestMethod]
    public async Task Subscribe_CreatesPendingSubscriptionAndOrder()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);

        Assert.AreEqual(SubscriptionStatus.PendingPayment, result.Subscription.Status);
        Assert.AreEqual(plan.Id, result.Subscription.MembershipPlanId);
        Assert.AreEqual(29m, result.Order.TotalAmount);
        Assert.AreEqual(result.Subscription.Id, result.Order.SubscriptionId);
        Assert.IsFalse(await service.IsEntitledAsync(studentId, CancellationToken.None));
    }

    [TestMethod]
    public async Task ActivateFromOrder_GrantsAccessAndCreatesPointer()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);
        var access = await service.GetAccessAsync(studentId, CancellationToken.None);
        Assert.IsTrue(access.IsEntitled);
        Assert.AreEqual("Active", access.Status);
        Assert.AreEqual(1, await db.UserMemberships.CountAsync());
        Assert.AreEqual(MembershipStatus.Active, (await db.UserMemberships.SingleAsync()).Status);
    }

    [TestMethod]
    public async Task ExpiredSubscription_DeniesAccess()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        var subscription = await db.Subscriptions.SingleAsync();
        subscription.CurrentPeriodEndUtc = DateTimeOffset.UtcNow.AddDays(-1);
        await db.SaveChangesAsync();

        await service.ExpireSubscriptionsAsync(CancellationToken.None);

        Assert.AreEqual(SubscriptionStatus.Expired, (await db.Subscriptions.SingleAsync()).Status);
        Assert.IsFalse(await service.IsEntitledAsync(studentId, CancellationToken.None));
    }

    [TestMethod]
    public async Task PastDue_WithinGrace_AllowsAccessThenDenies()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var service = BuildService(db, new SubscriptionOptions { GracePeriodDays = 3 });

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        var subscription = await db.Subscriptions.SingleAsync();
        subscription.Status = SubscriptionStatus.PastDue;
        subscription.CurrentPeriodEndUtc = DateTimeOffset.UtcNow.AddDays(-1);
        subscription.GracePeriodEndsAtUtc = DateTimeOffset.UtcNow.AddDays(1);
        await db.SaveChangesAsync();

        Assert.IsTrue(await service.IsEntitledAsync(studentId, CancellationToken.None));

        subscription.GracePeriodEndsAtUtc = DateTimeOffset.UtcNow.AddDays(-1);
        await db.SaveChangesAsync();
        Assert.IsFalse(await service.IsEntitledAsync(studentId, CancellationToken.None));
    }

    [TestMethod]
    public async Task CancelAtPeriodEnd_KeepsAccessUntilPeriodEnd()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        await service.CancelAsync(studentId, result.Subscription.Id, immediate: false, actorUserId: studentId, CancellationToken.None);

        var access = await service.GetAccessAsync(studentId, CancellationToken.None);
        Assert.IsTrue(access.CancelAtPeriodEnd);
        Assert.IsTrue(access.IsEntitled);
    }

    [TestMethod]
    public async Task Upgrade_ProratesAndCreatesOrder()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db, "Basic", 9m, 90m);
        var premium = new MembershipPlan { Id = Guid.NewGuid(), Name = "Premium", Slug = "premium", MonthlyPrice = 59m, YearlyPrice = 590m, Currency = "USD", Status = PlanStatus.Active, IsActive = true };
        db.MembershipPlans.Add(premium);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        var change = await service.UpgradeAsync(studentId, result.Subscription.Id, premium.Id, CancellationToken.None);

        Assert.IsNotNull(change.Order);
        Assert.AreEqual(premium.Id, change.Subscription.PendingPlanId);
        Assert.IsTrue(change.Order!.TotalAmount > 0m);
    }

    [TestMethod]
    public async Task Downgrade_SchedulesAtPeriodEnd()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db, "Premium", 59m, 590m);
        var basic = new MembershipPlan { Id = Guid.NewGuid(), Name = "Basic", Slug = "basic", MonthlyPrice = 9m, YearlyPrice = 90m, Currency = "USD", Status = PlanStatus.Active, IsActive = true };
        db.MembershipPlans.Add(basic);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);
        var periodEnd = result.Subscription.CurrentPeriodEndUtc;

        var subscription = await service.DowngradeAsync(studentId, result.Subscription.Id, basic.Id, CancellationToken.None);

        Assert.AreEqual(basic.Id, subscription.PendingPlanId);
        Assert.AreEqual(periodEnd, subscription.PendingChangeAtUtc);
    }

    [TestMethod]
    public async Task Pause_DeniesAccess_ResumeRestores()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        await service.PauseAsync(studentId, result.Subscription.Id, studentId, CancellationToken.None);
        Assert.IsFalse(await service.IsEntitledAsync(studentId, CancellationToken.None));

        await service.ResumeAsync(studentId, result.Subscription.Id, studentId, CancellationToken.None);
        Assert.IsTrue(await service.IsEntitledAsync(studentId, CancellationToken.None));
    }

    [TestMethod]
    public async Task CertificateEligibility_RequiresEntitledEligiblePlan()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db, "Free", 0m, 0m, certificateEligible: false);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        Assert.IsTrue(await service.IsEntitledAsync(studentId, CancellationToken.None));
        Assert.IsFalse(await service.IsCertificateEligibleAsync(studentId, CancellationToken.None));
    }

    [TestMethod]
    public async Task CanAccessCourse_RespectsAccessLimit()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db, "Basic", 9m, 90m, accessLimit: 1);
        var includedCourseId = Guid.NewGuid();
        var otherCourseId = Guid.NewGuid();
        db.Courses.Add(new Course { Id = includedCourseId, Title = "Included", Status = CourseStatus.Published });
        db.Courses.Add(new Course { Id = otherCourseId, Title = "Other", Status = CourseStatus.Published });
        db.MembershipPlanCourses.Add(new MembershipPlanCourse { Id = Guid.NewGuid(), MembershipPlanId = plan.Id, CourseId = includedCourseId });
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        Assert.IsTrue(await service.CanAccessCourseAsync(studentId, includedCourseId, CancellationToken.None));
        Assert.IsFalse(await service.CanAccessCourseAsync(studentId, otherCourseId, CancellationToken.None));
    }

    [TestMethod]
    public async Task ExpireSubscriptions_AppliesScheduledDowngrade()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db, "Premium", 59m, 590m);
        var basic = new MembershipPlan { Id = Guid.NewGuid(), Name = "Basic", Slug = "basic", MonthlyPrice = 9m, YearlyPrice = 90m, Currency = "USD", Status = PlanStatus.Active, IsActive = true };
        db.MembershipPlans.Add(basic);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);
        await service.DowngradeAsync(studentId, result.Subscription.Id, basic.Id, CancellationToken.None);

        var subscription = await db.Subscriptions.SingleAsync();
        subscription.PendingChangeAtUtc = DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();

        await service.ExpireSubscriptionsAsync(CancellationToken.None);

        Assert.AreEqual(basic.Id, (await db.Subscriptions.SingleAsync()).MembershipPlanId);
    }

    [TestMethod]
    public async Task Subscribe_CreatesInitialInvoiceLinkedToOrder()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var service = BuildService(db);

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);

        var invoice = await db.SubscriptionInvoices.SingleAsync();
        Assert.AreEqual(result.Order.Id, invoice.PaymentOrderId);
        Assert.AreEqual(SubscriptionInvoiceStatus.Open, invoice.Status);
        Assert.AreEqual(29m, invoice.Amount);
    }

    [TestMethod]
    public async Task RetryFailedInvoices_CreatesNewAttempt()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var service = BuildService(db, new SubscriptionOptions { MaxRetryAttempts = 3, RetryIntervalHours = 24 });

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        var subscription = await db.Subscriptions.SingleAsync();
        subscription.Status = SubscriptionStatus.PastDue;
        subscription.GracePeriodEndsAtUtc = DateTimeOffset.UtcNow.AddDays(3);
        var invoice = await db.SubscriptionInvoices.SingleAsync();
        var originalOrderId = invoice.PaymentOrderId;
        invoice.Status = SubscriptionInvoiceStatus.Open;
        invoice.AttemptCount = 1;
        invoice.NextRetryAtUtc = DateTimeOffset.UtcNow.AddHours(-1);
        await db.SaveChangesAsync();

        var attempts = await service.RetryFailedInvoicesAsync(CancellationToken.None);

        var refreshed = await db.SubscriptionInvoices.SingleAsync();
        Assert.AreEqual(1, attempts);
        Assert.AreEqual(2, refreshed.AttemptCount);
        Assert.AreNotEqual(originalOrderId, refreshed.PaymentOrderId);
        Assert.IsNotNull(refreshed.NextRetryAtUtc);
    }

    [TestMethod]
    public async Task SendRenewalReminders_SendsOncePerPeriod()
    {
        using var db = NewContext();
        var (studentId, plan) = SeedPlan(db);
        await db.SaveChangesAsync();
        var sender = new RecordingEmailSender();
        var service = new SubscriptionService(
            db,
            sender,
            Options.Create(new SubscriptionOptions { RenewalReminderDays = 7 }),
            Options.Create(new PaymentOptions { DefaultCurrency = "USD", TaxRatePercent = 0m }));

        var result = await service.SubscribeAsync(studentId, plan.Id, BillingInterval.Monthly, CancellationToken.None);
        await service.ActivateFromOrderAsync(result.Order, CancellationToken.None);

        var subscription = await db.Subscriptions.SingleAsync();
        subscription.CurrentPeriodEndUtc = DateTimeOffset.UtcNow.AddDays(3);
        await db.SaveChangesAsync();

        var firstRun = await service.SendRenewalRemindersAsync(CancellationToken.None);
        var secondRun = await service.SendRenewalRemindersAsync(CancellationToken.None);

        Assert.AreEqual(1, firstRun);
        Assert.AreEqual(0, secondRun);
        Assert.AreEqual(1, sender.Sent.Count);
    }
}