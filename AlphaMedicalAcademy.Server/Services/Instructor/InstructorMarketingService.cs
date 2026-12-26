using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorMarketingService(ApplicationDbContext dbContext)
{
    public async Task<Guid?> GetUserIdAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorProfiles.AsNoTracking()
            .Where(p => p.Id == instructorProfileId)
            .Select(p => p.UserId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<List<Guid>> GetAuthorizedCourseIdsAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == instructorProfileId && a.CanManageContent)
            .Select(a => a.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> CanManageCourseAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .AnyAsync(a => a.InstructorProfileId == instructorProfileId
                && a.CourseId == courseId && a.CanManageContent, cancellationToken);
    }

    public async Task<MarketingDashboardDto> GetDashboardAsync(
        Guid instructorProfileId, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var courseIds = await GetAuthorizedCourseIdsAsync(instructorProfileId, cancellationToken);
        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId) && e.EnrolledAtUtc >= from && e.EnrolledAtUtc <= to)
            .ToListAsync(cancellationToken);
        var visits = await dbContext.MarketingEvents.AsNoTracking()
            .CountAsync(e => e.EventType == MarketingEventType.CoursePageVisit
                && e.CourseId != null && courseIds.Contains(e.CourseId.Value)
                && e.OccurredAtUtc >= from && e.OccurredAtUtc <= to, cancellationToken);
        var activeCampaigns = await dbContext.Campaigns.AsNoTracking()
            .CountAsync(c => c.InstructorProfileId == instructorProfileId
                && c.Status == CampaignStatus.Active
                && c.StartsAtUtc <= DateTimeOffset.UtcNow && c.EndsAtUtc >= DateTimeOffset.UtcNow, cancellationToken);
        var activeCoupons = await dbContext.Coupons.AsNoTracking()
            .CountAsync(c => c.InstructorProfileId == instructorProfileId && c.IsActive && !c.IsArchived
                && (c.StartsAtUtc == null || c.StartsAtUtc <= DateTimeOffset.UtcNow)
                && (c.ExpiresAtUtc == null || c.ExpiresAtUtc >= DateTimeOffset.UtcNow), cancellationToken);
        var redemptions = await dbContext.CouponRedemptions.AsNoTracking()
            .Include(r => r.Coupon)
            .Where(r => r.Coupon.InstructorProfileId == instructorProfileId
                && r.RedeemedAtUtc >= from && r.RedeemedAtUtc <= to)
            .ToListAsync(cancellationToken);

        var courseOrders = await dbContext.PaymentOrders.AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.Status == OrderStatus.Completed
                && o.PaidAtUtc >= from && o.PaidAtUtc <= to
                && o.Items.Any(i => i.CourseId != null && courseIds.Contains(i.CourseId.Value)))
            .ToListAsync(cancellationToken);
        var gross = courseOrders.Sum(o => o.SubtotalAmount);
        var discounts = courseOrders.Sum(o => o.DiscountAmount);
        var refunds = await dbContext.PaymentRefunds.AsNoTracking()
            .Where(r => r.Status == PaymentRefundStatus.Succeeded
                && r.CreatedAtUtc >= from && r.CreatedAtUtc <= to)
            .SumAsync(r => (decimal?)r.Amount, cancellationToken) ?? 0m;
        var net = Math.Max(0m, gross - discounts - refunds);
        var conversion = visits == 0 ? (double?)null : Math.Round(enrollments.Count * 100d / visits, 2);

        return new MarketingDashboardDto(
            visits,
            enrollments.Count,
            conversion,
            activeCampaigns,
            activeCoupons,
            redemptions.Count,
            redemptions.Sum(r => r.Amount),
            gross,
            discounts,
            net,
            refunds);
    }

    public async Task<List<MarketingCourseDto>> GetCoursesAsync(
        Guid instructorProfileId, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize is < 1 or > 100) throw new InvalidOperationException("Invalid pagination.");
        var courseIds = await GetAuthorizedCourseIdsAsync(instructorProfileId, cancellationToken);
        var query = dbContext.Courses.AsNoTracking()
            .Include(c => c.Category)
            .Where(c => courseIds.Contains(c.Id));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.Title.Contains(term));
        }
        var courses = await query.OrderByDescending(c => c.UpdatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var result = new List<MarketingCourseDto>();
        foreach (var course in courses)
        {
            var enrollmentCount = await dbContext.Enrollments.CountAsync(e => e.CourseId == course.Id, cancellationToken);
            var visits = await dbContext.MarketingEvents.CountAsync(e => e.CourseId == course.Id
                && e.EventType == MarketingEventType.CoursePageVisit, cancellationToken);
            var activeCampaignCount = await dbContext.Campaigns.CountAsync(c => c.Status == CampaignStatus.Active
                && c.Courses.Any(cc => cc.CourseId == course.Id)
                && c.StartsAtUtc <= DateTimeOffset.UtcNow && c.EndsAtUtc >= DateTimeOffset.UtcNow, cancellationToken);
            var activeCouponCount = await dbContext.Coupons.CountAsync(c => c.IsActive && !c.IsArchived
                && c.Courses.Any(cc => cc.CourseId == course.Id), cancellationToken);
            result.Add(new MarketingCourseDto(
                course.Id, course.Title, course.Category.Name, course.Status.ToString(),
                course.Price, course.DiscountPrice, enrollmentCount, visits,
                visits == 0 ? null : Math.Round(enrollmentCount * 100d / visits, 2),
                activeCampaignCount, activeCouponCount, course.UpdatedAtUtc));
        }
        return result;
    }

    public async Task RecordEventAsync(
        MarketingEventType eventType, Guid? courseId, Guid? campaignId, Guid? couponId,
        Guid? studentId, MarketingAttributionSource source, string? sourceParameter,
        CancellationToken cancellationToken)
    {
        dbContext.MarketingEvents.Add(new MarketingEvent
        {
            Id = Guid.NewGuid(),
            EventType = eventType,
            CourseId = courseId,
            CampaignId = campaignId,
            CouponId = couponId,
            StudentUserId = studentId,
            AttributionSource = source,
            SourceParameter = sourceParameter
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ConversionDto> GetConversionAsync(Guid instructorProfileId, Guid? courseId,
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var courseIds = await GetAuthorizedCourseIdsAsync(instructorProfileId, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) throw new InvalidOperationException("You are not authorized to view this course.");
            courseIds = [selected];
        }
        var events = dbContext.MarketingEvents.AsNoTracking()
            .Where(e => e.CourseId != null && courseIds.Contains(e.CourseId.Value)
                && e.OccurredAtUtc >= from && e.OccurredAtUtc <= to);
        var visits = await events.CountAsync(e => e.EventType == MarketingEventType.CoursePageVisit, cancellationToken);
        var interactions = await events.CountAsync(e => e.EventType == MarketingEventType.CourseDetailInteraction, cancellationToken);
        var checkouts = await events.CountAsync(e => e.EventType == MarketingEventType.CheckoutStarted, cancellationToken);
        var couponApplied = await events.CountAsync(e => e.EventType == MarketingEventType.CouponApplied, cancellationToken);
        var purchases = await events.CountAsync(e => e.EventType == MarketingEventType.PaymentCompleted, cancellationToken);
        var enrollments = await events.CountAsync(e => e.EventType == MarketingEventType.EnrollmentCreated, cancellationToken);
        return new ConversionDto(visits, interactions, checkouts, couponApplied, purchases, enrollments);
    }
}

public sealed record MarketingDashboardDto(
    int TotalCoursePageVisits,
    int TotalCourseEnrollments,
    double? EnrollmentConversionRate,
    int ActiveCampaigns,
    int ActiveCoupons,
    int CouponRedemptions,
    decimal CouponDiscountGiven,
    decimal GrossSales,
    decimal TotalDiscounts,
    decimal NetRevenue,
    decimal RefundAmount);

public sealed record MarketingCourseDto(
    Guid Id,
    string Title,
    string Category,
    string Status,
    decimal Price,
    decimal? PromotionalPrice,
    int EnrollmentCount,
    int PageVisits,
    double? ConversionRate,
    int ActiveCampaignCount,
    int ActiveCouponCount,
    DateTimeOffset UpdatedAtUtc);

public sealed record ConversionDto(
    int Visits,
    int DetailInteractions,
    int CheckoutStarts,
    int CouponApplied,
    int Purchases,
    int Enrollments);
