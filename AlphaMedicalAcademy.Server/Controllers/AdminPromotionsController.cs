using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/promotions")]
[Authorize(Policy = "coupons.view")]
public sealed class AdminPromotionsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("coupons")]
    public async Task<IActionResult> Coupons(CancellationToken cancellationToken)
    {
        var coupons = await dbContext.Coupons.AsNoTracking()
            .Include(c => c.Courses)
            .Include(c => c.Categories)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return Ok(coupons.Select(c => new
        {
            c.Id,
            c.Code,
            c.Description,
            type = c.Type.ToString(),
            c.Value,
            c.Currency,
            scope = c.Scope.ToString(),
            c.MinPurchaseAmount,
            c.MaxDiscountAmount,
            c.StartsAtUtc,
            c.ExpiresAtUtc,
            c.UsageLimit,
            c.PerUserLimit,
            c.FirstPurchaseOnly,
            c.MembershipPlanId,
            c.IsActive,
            courseIds = c.Courses.Select(x => x.CourseId),
            categoryIds = c.Categories.Select(x => x.CategoryId)
        }));
    }

    [HttpPost("coupons")]
    [Authorize(Policy = "coupons.manage")]
    public async Task<IActionResult> CreateCoupon([FromBody] CouponRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Coupon code is required." });
        if (await dbContext.Coupons.AnyAsync(c => c.Code == request.Code.Trim(), cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "A coupon with this code already exists." });

        var coupon = new Coupon();
        Apply(coupon, request);
        dbContext.Coupons.Add(coupon);
        await ReplaceScopesAsync(coupon, request, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { coupon.Id });
    }

    [HttpPut("coupons/{id:guid}")]
    [Authorize(Policy = "coupons.manage")]
    public async Task<IActionResult> UpdateCoupon(Guid id, [FromBody] CouponRequest request, CancellationToken cancellationToken)
    {
        var coupon = await dbContext.Coupons.Include(c => c.Courses).Include(c => c.Categories)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (coupon is null) return NotFound();
        Apply(coupon, request);
        await ReplaceScopesAsync(coupon, request, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { coupon.Id });
    }

    [HttpPost("coupons/{id:guid}/archive")]
    [Authorize(Policy = "coupons.manage")]
    public async Task<IActionResult> ArchiveCoupon(Guid id, CancellationToken cancellationToken)
    {
        var coupon = await dbContext.Coupons.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (coupon is null) return NotFound();
        coupon.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { coupon.Id, coupon.IsActive });
    }

    [HttpGet("campaigns")]
    [Authorize(Policy = "campaigns.view")]
    public async Task<IActionResult> Campaigns(CancellationToken cancellationToken)
    {
        var campaigns = await dbContext.Campaigns.AsNoTracking()
            .Include(c => c.Courses)
            .Include(c => c.Categories)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return Ok(campaigns.Select(c => new
        {
            c.Id,
            c.Name,
            c.Description,
            c.StartsAtUtc,
            c.EndsAtUtc,
            status = c.Status.ToString(),
            discountType = c.DiscountType.ToString(),
            c.DiscountValue,
            c.Currency,
            c.MinPurchaseAmount,
            courseIds = c.Courses.Select(x => x.CourseId),
            categoryIds = c.Categories.Select(x => x.CategoryId)
        }));
    }

    [HttpPost("campaigns")]
    [Authorize(Policy = "campaigns.manage")]
    public async Task<IActionResult> CreateCampaign([FromBody] CampaignRequest request, CancellationToken cancellationToken)
    {
        var campaign = new Campaign();
        Apply(campaign, request);
        dbContext.Campaigns.Add(campaign);
        await ReplaceScopesAsync(campaign, request, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { campaign.Id });
    }

    [HttpPut("campaigns/{id:guid}")]
    [Authorize(Policy = "campaigns.manage")]
    public async Task<IActionResult> UpdateCampaign(Guid id, [FromBody] CampaignRequest request, CancellationToken cancellationToken)
    {
        var campaign = await dbContext.Campaigns.Include(c => c.Courses).Include(c => c.Categories)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (campaign is null) return NotFound();
        Apply(campaign, request);
        await ReplaceScopesAsync(campaign, request, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { campaign.Id });
    }

    [HttpPost("campaigns/{id:guid}/status")]
    [Authorize(Policy = "campaigns.manage")]
    public async Task<IActionResult> SetCampaignStatus(Guid id, [FromBody] StatusRequest request, CancellationToken cancellationToken)
    {
        var campaign = await dbContext.Campaigns.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (campaign is null) return NotFound();
        campaign.Status = Enum.TryParse<CampaignStatus>(request.Status, ignoreCase: true, out var status) ? status : campaign.Status;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { campaign.Id, status = campaign.Status.ToString() });
    }

    [HttpGet("campaigns/{id:guid}/performance")]
    [Authorize(Policy = "campaigns.view")]
    public async Task<IActionResult> CampaignPerformance(Guid id, CancellationToken cancellationToken)
    {
        var campaign = await dbContext.Campaigns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (campaign is null) return NotFound();
        var orders = await dbContext.PaymentOrders.AsNoTracking()
            .Where(o => o.CampaignId == id)
            .Select(o => new { o.TotalAmount, o.Status })
            .ToListAsync(cancellationToken);
        return Ok(new
        {
            campaign.Id,
            campaign.Name,
            orderCount = orders.Count,
            completedOrders = orders.Count(o => o.Status == OrderStatus.Completed),
            totalRevenue = orders.Where(o => o.Status == OrderStatus.Completed).Sum(o => o.TotalAmount),
            totalDiscount = await dbContext.PaymentOrders.AsNoTracking()
                .Where(o => o.CampaignId == id).SumAsync(o => o.DiscountAmount, cancellationToken)
        });
    }

    private static void Apply(Coupon coupon, CouponRequest request)
    {
        coupon.Code = request.Code.Trim().ToUpperInvariant();
        coupon.Description = request.Description?.Trim() ?? string.Empty;
        coupon.Type = Enum.TryParse<CouponType>(request.Type, true, out var type) ? type : CouponType.Percentage;
        coupon.Value = request.Value;
        coupon.Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim();
        coupon.Scope = Enum.TryParse<CouponScope>(request.Scope, true, out var scope) ? scope : CouponScope.All;
        coupon.MinPurchaseAmount = request.MinPurchaseAmount;
        coupon.MaxDiscountAmount = request.MaxDiscountAmount;
        coupon.StartsAtUtc = request.StartsAtUtc;
        coupon.ExpiresAtUtc = request.ExpiresAtUtc;
        coupon.UsageLimit = request.UsageLimit;
        coupon.PerUserLimit = request.PerUserLimit < 1 ? 1 : request.PerUserLimit;
        coupon.FirstPurchaseOnly = request.FirstPurchaseOnly;
        coupon.MembershipPlanId = request.MembershipPlanId;
        coupon.IsActive = request.IsActive;
    }

    private async Task ReplaceScopesAsync(Coupon coupon, CouponRequest request, CancellationToken cancellationToken)
    {
        if (request.CourseIds is not null)
        {
            dbContext.CouponCourses.RemoveRange(dbContext.CouponCourses.Where(c => c.CouponId == coupon.Id));
            foreach (var courseId in request.CourseIds.Distinct())
                dbContext.CouponCourses.Add(new CouponCourse { Id = Guid.NewGuid(), CouponId = coupon.Id, CourseId = courseId });
        }
        if (request.CategoryIds is not null)
        {
            dbContext.CouponCategories.RemoveRange(dbContext.CouponCategories.Where(c => c.CouponId == coupon.Id));
            foreach (var categoryId in request.CategoryIds.Distinct())
                dbContext.CouponCategories.Add(new CouponCategory { Id = Guid.NewGuid(), CouponId = coupon.Id, CategoryId = categoryId });
        }
        await Task.CompletedTask;
    }

    private static void Apply(Campaign campaign, CampaignRequest request)
    {
        campaign.Name = request.Name.Trim();
        campaign.Description = request.Description?.Trim() ?? string.Empty;
        campaign.StartsAtUtc = request.StartsAtUtc;
        campaign.EndsAtUtc = request.EndsAtUtc;
        campaign.Status = Enum.TryParse<CampaignStatus>(request.Status, true, out var status) ? status : CampaignStatus.Draft;
        campaign.DiscountType = Enum.TryParse<CouponType>(request.DiscountType, true, out var type) ? type : CouponType.Percentage;
        campaign.DiscountValue = request.DiscountValue;
        campaign.Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim();
        campaign.MinPurchaseAmount = request.MinPurchaseAmount;
    }

    private async Task ReplaceScopesAsync(Campaign campaign, CampaignRequest request, CancellationToken cancellationToken)
    {
        if (request.CourseIds is not null)
        {
            dbContext.CampaignCourses.RemoveRange(dbContext.CampaignCourses.Where(c => c.CampaignId == campaign.Id));
            foreach (var courseId in request.CourseIds.Distinct())
                dbContext.CampaignCourses.Add(new CampaignCourse { Id = Guid.NewGuid(), CampaignId = campaign.Id, CourseId = courseId });
        }
        if (request.CategoryIds is not null)
        {
            dbContext.CampaignCategories.RemoveRange(dbContext.CampaignCategories.Where(c => c.CampaignId == campaign.Id));
            foreach (var categoryId in request.CategoryIds.Distinct())
                dbContext.CampaignCategories.Add(new CampaignCategory { Id = Guid.NewGuid(), CampaignId = campaign.Id, CategoryId = categoryId });
        }
        await Task.CompletedTask;
    }

    public sealed record CouponRequest(
        string Code, string? Description, string? Type, decimal Value, string? Currency, string? Scope,
        decimal MinPurchaseAmount, decimal? MaxDiscountAmount, DateTimeOffset? StartsAtUtc, DateTimeOffset? ExpiresAtUtc,
        int? UsageLimit, int PerUserLimit, bool FirstPurchaseOnly, Guid? MembershipPlanId, bool IsActive,
        IReadOnlyList<Guid>? CourseIds, IReadOnlyList<Guid>? CategoryIds);

    public sealed record CampaignRequest(
        string Name, string? Description, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, string? Status,
        string? DiscountType, decimal DiscountValue, string? Currency, decimal MinPurchaseAmount,
        IReadOnlyList<Guid>? CourseIds, IReadOnlyList<Guid>? CategoryIds);

    public sealed record StatusRequest(string? Status);
}