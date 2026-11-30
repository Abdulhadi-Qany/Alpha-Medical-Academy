using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Promotions;

public sealed record DiscountRequest(
    Guid StudentId,
    IReadOnlyList<PricingItemRequest> Items,
    string? CouponCode,
    Guid? CampaignId);

public sealed record DiscountLine(Guid? CourseId, Guid? MembershipPlanId, string Description, decimal Amount);

public sealed record DiscountResult(
    string Currency,
    decimal Subtotal,
    decimal Discount,
    decimal Tax,
    decimal Total,
    Guid? CouponId,
    string? CouponCode,
    Guid? CampaignId,
    string? CampaignName,
    IReadOnlyList<DiscountLine> Lines);

// Server-authoritative discount engine. All coupon/campaign rules are validated here; client amounts are ignored.
public sealed class DiscountService(
    ApplicationDbContext dbContext,
    PricingService pricingService,
    IOptions<PaymentOptions> paymentOptions)
{
    private readonly PaymentOptions _payment = paymentOptions.Value;

    public async Task<DiscountResult> EvaluateAsync(DiscountRequest request, CancellationToken cancellationToken)
    {
        var pricing = await pricingService.PriceAsync(request.Items, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.CouponCode) && request.CampaignId is not null)
            throw new InvalidOperationException("A coupon and a campaign cannot be combined.");

        var courseIds = pricing.Items
            .Where(i => i.CourseId is not null)
            .Select(i => i.CourseId!.Value)
            .Distinct()
            .ToList();
        var categoryByCourse = courseIds.Count == 0
            ? new Dictionary<Guid, Guid>()
            : await dbContext.Courses.AsNoTracking()
                .Where(c => courseIds.Contains(c.Id))
                .Select(c => new { c.Id, c.CategoryId })
                .ToDictionaryAsync(c => c.Id, c => c.CategoryId, cancellationToken);

        Coupon? coupon = null;
        Campaign? campaign = null;

        if (!string.IsNullOrWhiteSpace(request.CouponCode))
            coupon = await ValidateCouponAsync(request, pricing.Subtotal, cancellationToken);
        else if (request.CampaignId is { } campaignId)
            campaign = await ValidateCampaignAsync(campaignId, pricing.Subtotal, cancellationToken);

        var (discount, lines) = coupon is not null
            ? ComputeCouponDiscount(coupon, pricing.Items, categoryByCourse)
            : campaign is not null
                ? ComputeCampaignDiscount(campaign, pricing.Items, categoryByCourse)
                : (0m, (IReadOnlyList<DiscountLine>)Array.Empty<DiscountLine>());

        var taxable = Math.Max(0m, pricing.Subtotal - discount);
        var tax = Math.Round(taxable * _payment.TaxRatePercent / 100m, 2);
        var total = Math.Round(taxable + tax, 2);

        return new DiscountResult(
            pricing.Currency, pricing.Subtotal, discount, tax, total,
            coupon?.Id, coupon?.Code, campaign?.Id, campaign?.Name, lines);
    }

    public Task RecordRedemptionAsync(Guid couponId, Guid studentId, Guid orderId, decimal amount, string currency, CancellationToken cancellationToken)
    {
        dbContext.CouponRedemptions.Add(new CouponRedemption
        {
            Id = Guid.NewGuid(),
            CouponId = couponId,
            StudentUserId = studentId,
            OrderId = orderId,
            Amount = amount,
            Currency = currency,
            RedeemedAtUtc = DateTimeOffset.UtcNow
        });
        return Task.CompletedTask;
    }

    private async Task<Coupon> ValidateCouponAsync(DiscountRequest request, decimal subtotal, CancellationToken cancellationToken)
    {
        var code = request.CouponCode!.Trim();
        var coupon = await dbContext.Coupons
            .Include(c => c.Courses)
            .Include(c => c.Categories)
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken)
            ?? throw new InvalidOperationException($"Coupon '{code}' is not valid.");

        var now = DateTimeOffset.UtcNow;
        if (!coupon.IsActive) throw new InvalidOperationException("This coupon is no longer active.");
        if (coupon.StartsAtUtc is { } start && now < start) throw new InvalidOperationException("This coupon is not active yet.");
        if (coupon.ExpiresAtUtc is { } expiry && now > expiry) throw new InvalidOperationException("This coupon has expired.");
        if (subtotal < coupon.MinPurchaseAmount)
            throw new InvalidOperationException($"This coupon requires a minimum purchase of {coupon.MinPurchaseAmount:0.00} {coupon.Currency}.");

        if (coupon.UsageLimit is { } usageLimit)
        {
            var used = await dbContext.CouponRedemptions.CountAsync(r => r.CouponId == coupon.Id, cancellationToken);
            if (used >= usageLimit) throw new InvalidOperationException("This coupon has reached its usage limit.");
        }

        var perUser = await dbContext.CouponRedemptions.CountAsync(r => r.CouponId == coupon.Id && r.StudentUserId == request.StudentId, cancellationToken);
        if (perUser >= coupon.PerUserLimit)
            throw new InvalidOperationException("You have already used this coupon the maximum number of times.");

        if (coupon.FirstPurchaseOnly)
        {
            var hasPrevious = await dbContext.PaymentOrders.AnyAsync(
                o => o.StudentUserId == request.StudentId && o.Status == OrderStatus.Completed, cancellationToken);
            if (hasPrevious) throw new InvalidOperationException("This coupon is only valid for a first purchase.");
        }

        if (coupon.Scope == CouponScope.Membership && coupon.MembershipPlanId is null)
            throw new InvalidOperationException("This coupon is misconfigured (no membership plan).");

        return coupon;
    }

    private async Task<Campaign> ValidateCampaignAsync(Guid campaignId, decimal subtotal, CancellationToken cancellationToken)
    {
        var campaign = await dbContext.Campaigns
            .Include(c => c.Courses)
            .Include(c => c.Categories)
            .FirstOrDefaultAsync(c => c.Id == campaignId, cancellationToken)
            ?? throw new InvalidOperationException("Campaign not found.");

        var now = DateTimeOffset.UtcNow;
        if (campaign.Status != CampaignStatus.Active) throw new InvalidOperationException("This campaign is not active.");
        if (now < campaign.StartsAtUtc) throw new InvalidOperationException("This campaign has not started yet.");
        if (now > campaign.EndsAtUtc) throw new InvalidOperationException("This campaign has ended.");
        if (subtotal < campaign.MinPurchaseAmount)
            throw new InvalidOperationException($"This campaign requires a minimum purchase of {campaign.MinPurchaseAmount:0.00} {campaign.Currency}.");

        return campaign;
    }

    private static (decimal Discount, IReadOnlyList<DiscountLine> Lines) ComputeCouponDiscount(
        Coupon coupon, IReadOnlyList<PricedItem> items, IReadOnlyDictionary<Guid, Guid> categoryByCourse)
    {
        var eligible = new List<(int Index, decimal Amount)>();
        for (var i = 0; i < items.Count; i++)
        {
            if (IsEligible(coupon.Scope, coupon.MembershipPlanId, coupon.Courses.Select(c => c.CourseId).ToHashSet(), coupon.Categories.Select(c => c.CategoryId).ToHashSet(), items[i], categoryByCourse))
                eligible.Add((i, items[i].LineTotal));
        }

        return Allocate(coupon.Type, coupon.Value, coupon.MaxDiscountAmount, items, eligible);
    }

    private static (decimal Discount, IReadOnlyList<DiscountLine> Lines) ComputeCampaignDiscount(
        Campaign campaign, IReadOnlyList<PricedItem> items, IReadOnlyDictionary<Guid, Guid> categoryByCourse)
    {
        var courseIds = campaign.Courses.Select(c => c.CourseId).ToHashSet();
        var categoryIds = campaign.Categories.Select(c => c.CategoryId).ToHashSet();
        var eligible = new List<(int Index, decimal Amount)>();
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var matches = (courseIds.Count == 0 && categoryIds.Count == 0)
                || (item.CourseId is { } courseId && (courseIds.Contains(courseId) || (categoryByCourse.TryGetValue(courseId, out var cat) && categoryIds.Contains(cat))));
            if (matches) eligible.Add((i, item.LineTotal));
        }

        return Allocate(campaign.DiscountType, campaign.DiscountValue, null, items, eligible);
    }

    private static bool IsEligible(
        CouponScope scope,
        Guid? membershipPlanId,
        HashSet<Guid> courseIds,
        HashSet<Guid> categoryIds,
        PricedItem item,
        IReadOnlyDictionary<Guid, Guid> categoryByCourse)
    {
        switch (scope)
        {
            case CouponScope.All:
                return true;
            case CouponScope.Course:
                return item.CourseId is { } courseId && courseIds.Contains(courseId);
            case CouponScope.Category:
                return item.CourseId is { } courseId2 && categoryByCourse.TryGetValue(courseId2, out var cat) && categoryIds.Contains(cat);
            case CouponScope.Membership:
                if (item.ItemType is not (OrderItemType.Membership or OrderItemType.Subscription)) return false;
                return membershipPlanId is null || item.MembershipPlanId == membershipPlanId;
            default:
                return false;
        }
    }

    private static (decimal Discount, IReadOnlyList<DiscountLine> Lines) Allocate(
        CouponType type, decimal value, decimal? max, IReadOnlyList<PricedItem> items, List<(int Index, decimal Amount)> eligible)
    {
        var eligibleTotal = eligible.Sum(e => e.Amount);
        if (eligibleTotal <= 0m) return (0m, Array.Empty<DiscountLine>());

        var raw = type == CouponType.Percentage ? Math.Round(eligibleTotal * value / 100m, 2) : value;
        if (max is { } cap) raw = Math.Min(raw, cap);
        var discount = Math.Max(0m, Math.Min(raw, eligibleTotal));

        var lines = new List<DiscountLine>();
        decimal allocated = 0m;
        for (var i = 0; i < eligible.Count; i++)
        {
            var (index, amount) = eligible[i];
            var share = i == eligible.Count - 1
                ? Math.Round(discount - allocated, 2)
                : Math.Round(discount * amount / eligibleTotal, 2);
            allocated += share;
            var item = items[index];
            lines.Add(new DiscountLine(item.CourseId, item.MembershipPlanId, item.Description, share));
        }

        return (discount, lines);
    }
}