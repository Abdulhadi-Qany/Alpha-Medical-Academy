using System.Globalization;
using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/marketing")]
[Authorize]
public sealed class InstructorMarketingController(
    ApplicationDbContext dbContext,
    InstructorProfileService profiles,
    InstructorMarketingService marketing) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var end = to ?? DateTimeOffset.UtcNow;
        var start = from ?? end.AddDays(-30);
        return Ok(await marketing.GetDashboardAsync(profile.Id, start, end, cancellationToken));
    }

    [HttpGet("courses")]
    public async Task<IActionResult> Courses([FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        try
        {
            var items = await marketing.GetCoursesAsync(profile.Id, search, page, pageSize, cancellationToken);
            return Ok(new { items, page, pageSize });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpGet("conversion")]
    public async Task<IActionResult> Conversion([FromQuery] Guid? courseId,
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        try
        {
            return Ok(await marketing.GetConversionAsync(profile.Id, courseId,
                from ?? DateTimeOffset.UtcNow.AddDays(-30), to ?? DateTimeOffset.UtcNow, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Forbid();
        }
    }

    [HttpGet("courses/{courseId:guid}/pricing")]
    public async Task<IActionResult> Pricing(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await marketing.CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var course = await dbContext.Courses.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        var history = await dbContext.CoursePricingHistories.AsNoTracking()
            .Where(h => h.CourseId == courseId).OrderByDescending(h => h.ChangedAtUtc)
            .Select(h => new CoursePricingHistoryItem(h.Id, h.PreviousPrice, h.NewPrice,
                h.PreviousDiscountPrice, h.NewDiscountPrice, h.Currency, h.Reason,
                h.ChangedByUserId, h.ChangedAtUtc, h.ApprovalStatus))
            .ToListAsync(cancellationToken);
        return Ok(new CoursePricingDto(course.Id, course.Title, course.Price, course.DiscountPrice,
            "USD", "One-time purchase", history));
    }

    [HttpPut("courses/{courseId:guid}/pricing")]
    public async Task<IActionResult> UpdatePricing(Guid courseId, [FromBody] UpdatePricingRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await marketing.CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        var course = await dbContext.Courses.SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (request.Price < 0m) return BadRequest(new ProblemDetails { Status = 400, Title = "Price cannot be negative." });
        if (request.DiscountPrice is decimal promotional && (promotional < 0m || promotional >= request.Price))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Promotional price must be positive and lower than the regular price." });
        if (course.Status != CourseStatus.Published && course.Status != CourseStatus.Draft)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Pricing can only be changed for draft or published courses." });

        var previousPrice = course.Price;
        var previousDiscount = course.DiscountPrice;
        course.Price = Math.Round(request.Price, 2);
        course.DiscountPrice = request.DiscountPrice is decimal discount
            ? Math.Round(discount, 2)
            : null;
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        dbContext.CoursePricingHistories.Add(new CoursePricingHistory
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            PreviousPrice = previousPrice,
            NewPrice = course.Price,
            PreviousDiscountPrice = previousDiscount,
            NewDiscountPrice = course.DiscountPrice,
            Currency = "USD",
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Instructor pricing update" : request.Reason.Trim(),
            ChangedByUserId = actorUserId,
            ApprovalStatus = "Applied"
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { course.Id, course.Price, course.DiscountPrice });
    }

    [HttpGet("coupons")]
    public async Task<IActionResult> Coupons([FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest();
        var query = dbContext.Coupons.AsNoTracking()
            .Include(c => c.Courses)
            .Where(c => c.InstructorProfileId == profile.Id && !c.IsArchived);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.Code.Contains(term) || c.Name.Contains(term) || c.Description.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new InstructorCouponItem(
                c.Id, c.Code, c.Name, c.Description, c.Type.ToString(), c.Value,
                c.Currency, c.Scope.ToString(), c.StartsAtUtc, c.ExpiresAtUtc,
                c.UsageLimit, c.PerUserLimit, c.Redemptions.Count, c.IsActive,
                c.Courses.Select(x => x.CourseId).ToList()))
            .ToListAsync(cancellationToken);
        return Ok(new InstructorCouponPage(items, page, pageSize, total));
    }

    [HttpPost("coupons")]
    public async Task<IActionResult> CreateCoupon([FromBody] CreateCouponRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var code = request.Code?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || code.Length > 40)
            return BadRequest(new ProblemDetails { Status = 400, Title = "A coupon code of 1 to 40 characters is required." });
        if (!Enum.TryParse<CouponType>(request.Type, true, out var type))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown discount type." });
        if (type == CouponType.Percentage && request.Value is < 0 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Percentage discount must be from 0 to 100." });
        if (request.Value < 0) return BadRequest(new ProblemDetails { Status = 400, Title = "Discount value cannot be negative." });
        if (await dbContext.Coupons.AnyAsync(c => c.Code == code, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "This coupon code already exists." });
        if (request.ExpiresAtUtc is DateTimeOffset expires && request.StartsAtUtc is DateTimeOffset starts && expires <= starts)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Expiry must be after the start date." });

        if (request.CourseIds is { Count: > 0 })
        {
            foreach (var courseId in request.CourseIds)
                if (!await marketing.CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        }

        var coupon = new Coupon
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Name = string.IsNullOrWhiteSpace(request.Name) ? code : request.Name.Trim(),
            Code = code,
            Description = request.Description?.Trim() ?? string.Empty,
            InternalNotes = request.InternalNotes?.Trim(),
            Type = type,
            Value = Math.Round(request.Value, 2),
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency.Trim(),
            Scope = request.CourseIds is { Count: > 0 } ? CouponScope.Course : CouponScope.All,
            MinPurchaseAmount = Math.Max(0m, request.MinPurchaseAmount),
            MaxDiscountAmount = request.MaxDiscountAmount,
            StartsAtUtc = request.StartsAtUtc,
            ExpiresAtUtc = request.ExpiresAtUtc,
            UsageLimit = request.UsageLimit,
            PerUserLimit = request.PerUserLimit < 1 ? 1 : request.PerUserLimit,
            FirstPurchaseOnly = request.FirstPurchaseOnly,
            IsActive = request.Publish
        };
        dbContext.Coupons.Add(coupon);
        foreach (var courseId in (request.CourseIds ?? Array.Empty<Guid>()).Distinct())
            dbContext.CouponCourses.Add(new CouponCourse { Id = Guid.NewGuid(), CouponId = coupon.Id, CourseId = courseId });
        await dbContext.SaveChangesAsync(cancellationToken);
        if (TryGetUserId(out var actorUserId))
            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = actorUserId,
                Type = "CouponCreated",
                Title = "Coupon created",
                Message = $"Coupon {coupon.Code} was created.",
                Link = "/instructor/marketing/coupons",
                CreatedAtUtc = DateTimeOffset.UtcNow
            });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { coupon.Id });
    }

    [HttpPost("coupons/{couponId:guid}/activate")]
    public async Task<IActionResult> ActivateCoupon(Guid couponId, CancellationToken cancellationToken)
        => await SetCouponActive(couponId, true, cancellationToken);

    [HttpPost("coupons/{couponId:guid}/deactivate")]
    public async Task<IActionResult> DeactivateCoupon(Guid couponId, CancellationToken cancellationToken)
        => await SetCouponActive(couponId, false, cancellationToken);

    [HttpGet("coupons/{couponId:guid}/redemptions")]
    public async Task<IActionResult> CouponRedemptions(Guid couponId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var coupon = await dbContext.Coupons.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == couponId && c.InstructorProfileId == profile.Id, cancellationToken);
        if (coupon is null) return NotFound();
        var items = await dbContext.CouponRedemptions.AsNoTracking()
            .Where(r => r.CouponId == couponId)
            .OrderByDescending(r => r.RedeemedAtUtc)
            .Select(r => new InstructorCouponRedemptionItem(r.Id, r.OrderId, r.Amount, r.Currency,
                r.RedeemedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("campaigns")]
    public async Task<IActionResult> Campaigns(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var items = await dbContext.Campaigns.AsNoTracking()
            .Include(c => c.Courses)
            .Where(c => c.InstructorProfileId == profile.Id)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new InstructorCampaignItem(
                c.Id, c.Name, c.Description, c.Status.ToString(), c.Type, c.Objective,
                c.StartsAtUtc, c.EndsAtUtc, c.CouponId,
                c.Courses.Select(x => x.CourseId).ToList(), c.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("campaigns")]
    public async Task<IActionResult> CreateCampaign([FromBody] CreateCampaignRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (string.IsNullOrWhiteSpace(request.Name) || request.EndsAtUtc <= request.StartsAtUtc)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Name is required and end time must follow start time." });
        foreach (var courseId in request.CourseIds)
            if (!await marketing.CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        if (!Enum.TryParse<CouponType>(request.DiscountType, true, out var discountType))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown discount type." });
        if (request.CouponId is Guid couponId)
        {
            var couponOwned = await dbContext.Coupons.AnyAsync(c => c.Id == couponId
                && c.InstructorProfileId == profile.Id, cancellationToken);
            if (!couponOwned) return Forbid();
        }
        var campaign = new Campaign
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Objective = request.Objective?.Trim() ?? string.Empty,
            Type = request.Type?.Trim() ?? "Direct",
            StartsAtUtc = request.StartsAtUtc,
            EndsAtUtc = request.EndsAtUtc,
            Status = request.Launch ? (request.StartsAtUtc <= DateTimeOffset.UtcNow ? CampaignStatus.Active : CampaignStatus.Scheduled) : CampaignStatus.Draft,
            DiscountType = discountType,
            DiscountValue = request.DiscountValue,
            Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency,
            MinPurchaseAmount = request.MinPurchaseAmount,
            CouponId = request.CouponId
        };
        dbContext.Campaigns.Add(campaign);
        foreach (var courseId in request.CourseIds.Distinct())
            dbContext.CampaignCourses.Add(new CampaignCourse { Id = Guid.NewGuid(), CampaignId = campaign.Id, CourseId = courseId });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { campaign.Id, status = campaign.Status.ToString() });
    }

    [HttpPost("campaigns/{campaignId:guid}/pause")]
    public async Task<IActionResult> PauseCampaign(Guid campaignId, CancellationToken cancellationToken)
        => await SetCampaignStatus(campaignId, CampaignStatus.Paused, cancellationToken);

    [HttpPost("campaigns/{campaignId:guid}/cancel")]
    public async Task<IActionResult> CancelCampaign(Guid campaignId, CancellationToken cancellationToken)
        => await SetCampaignStatus(campaignId, CampaignStatus.Cancelled, cancellationToken);

    [HttpGet("landing-pages/{courseId:guid}")]
    public async Task<IActionResult> GetLandingPage(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await marketing.CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var metadata = await dbContext.CourseLandingPageMetadata.AsNoTracking()
            .SingleOrDefaultAsync(m => m.CourseId == courseId, cancellationToken);
        if (metadata is null)
        {
            var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
            if (course is null) return NotFound();
            return Ok(new { courseId, course.Title, course.ShortDescription, course.FullDescription,
                course.MetaTitle, course.MetaDescription, course.Keywords, status = "Draft" });
        }
        return Ok(metadata);
    }

    [HttpPut("landing-pages/{courseId:guid}")]
    public async Task<IActionResult> UpdateLandingPage(Guid courseId, [FromBody] LandingPageRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await marketing.CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var course = await dbContext.Courses.SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(request.Slug) && course.Slug != request.Slug.Trim())
        {
            var slug = request.Slug.Trim();
            if (await dbContext.Courses.AnyAsync(c => c.Id != courseId && c.Slug == slug, cancellationToken))
                return Conflict(new ProblemDetails { Status = 409, Title = "This course slug is already in use." });
            course.Slug = slug;
        }
        course.Title = string.IsNullOrWhiteSpace(request.Title) ? course.Title : request.Title.Trim();
        course.ShortDescription = string.IsNullOrWhiteSpace(request.Subtitle) ? course.ShortDescription : request.Subtitle.Trim();
        course.FullDescription = string.IsNullOrWhiteSpace(request.Description) ? course.FullDescription : request.Description.Trim();
        course.MetaTitle = request.SeoTitle?.Trim();
        course.MetaDescription = request.MetaDescription?.Trim();
        course.Keywords = request.SearchKeywords?.Trim();
        course.UpdatedAtUtc = DateTimeOffset.UtcNow;
        var metadata = await dbContext.CourseLandingPageMetadata
            .SingleOrDefaultAsync(m => m.CourseId == courseId, cancellationToken);
        if (metadata is null)
        {
            metadata = new CourseLandingPageMetadata { Id = Guid.NewGuid(), CourseId = courseId };
            dbContext.CourseLandingPageMetadata.Add(metadata);
        }
        metadata.SeoTitle = request.SeoTitle?.Trim();
        metadata.MetaDescription = request.MetaDescription?.Trim();
        metadata.CanonicalUrl = request.CanonicalUrl?.Trim();
        metadata.SearchKeywords = request.SearchKeywords?.Trim();
        metadata.SocialTitle = request.SocialTitle?.Trim();
        metadata.SocialDescription = request.SocialDescription?.Trim();
        metadata.SocialPreviewImageUrl = request.SocialPreviewImageUrl?.Trim();
        metadata.Status = "Draft";
        metadata.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(metadata);
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var settings = await dbContext.InstructorMarketingPreferences.AsNoTracking()
            .SingleOrDefaultAsync(p => p.InstructorProfileId == profile.Id, cancellationToken);
        return Ok(settings ?? new InstructorMarketingPreference
        {
            Id = Guid.Empty,
            InstructorProfileId = profile.Id
        });
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] MarketingSettingsRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var settings = await dbContext.InstructorMarketingPreferences
            .SingleOrDefaultAsync(p => p.InstructorProfileId == profile.Id, cancellationToken);
        if (settings is null)
        {
            settings = new InstructorMarketingPreference
            {
                Id = Guid.NewGuid(),
                InstructorProfileId = profile.Id
            };
            dbContext.InstructorMarketingPreferences.Add(settings);
        }
        settings.DefaultTimezone = string.IsNullOrWhiteSpace(request.DefaultTimezone) ? "UTC" : request.DefaultTimezone.Trim();
        settings.DefaultCurrency = string.IsNullOrWhiteSpace(request.DefaultCurrency) ? "USD" : request.DefaultCurrency.Trim();
        settings.CouponNotificationsEnabled = request.CouponNotificationsEnabled;
        settings.CampaignNotificationsEnabled = request.CampaignNotificationsEnabled;
        settings.DefaultTrackingParameters = request.DefaultTrackingParameters?.Trim();
        settings.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(settings);
    }

    [HttpGet("reports/coupon-redemptions")]
    public async Task<IActionResult> CouponExport(CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var redemptions = await dbContext.CouponRedemptions.AsNoTracking()
            .Include(r => r.Coupon)
            .Where(r => r.Coupon.InstructorProfileId == profile.Id)
            .OrderByDescending(r => r.RedeemedAtUtc)
            .ToListAsync(cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("RedemptionId,CouponCode,RedemptionDate,DiscountAmount,Currency,OrderId");
        foreach (var redemption in redemptions)
        {
            builder.AppendLine(string.Join(',',
                Escape(redemption.Id.ToString()),
                Escape(redemption.Coupon.Code),
                Escape(redemption.RedeemedAtUtc.ToString("O")),
                Escape(redemption.Amount.ToString(CultureInfo.InvariantCulture)),
                Escape(redemption.Currency),
                Escape(redemption.OrderId?.ToString() ?? string.Empty)));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
        return File(bytes, "text/csv", $"coupon-redemptions-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    [HttpPost("events")]
    public async Task<IActionResult> RecordEvent([FromBody] RecordMarketingEventRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (request.CourseId is Guid courseId
            && !await marketing.CanManageCourseAsync(profile.Id, courseId, cancellationToken))
            return Forbid();
        if (!Enum.TryParse<MarketingEventType>(request.EventType, true, out var eventType))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown marketing event type." });
        if (!Enum.TryParse<MarketingAttributionSource>(request.Source, true, out var source))
            source = MarketingAttributionSource.Unknown;
        var studentId = TryGetUserId(out var id) ? id : (Guid?)null;
        await marketing.RecordEventAsync(eventType, request.CourseId, request.CampaignId, request.CouponId,
            studentId, source, request.SourceParameter, cancellationToken);
        return Ok();
    }

    private async Task<IActionResult> SetCouponActive(Guid couponId, bool active,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var coupon = await dbContext.Coupons
            .SingleOrDefaultAsync(c => c.Id == couponId && c.InstructorProfileId == profile.Id, cancellationToken);
        if (coupon is null) return NotFound();
        coupon.IsActive = active;
        coupon.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { coupon.Id, coupon.IsActive });
    }

    private async Task<IActionResult> SetCampaignStatus(Guid campaignId, CampaignStatus status,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var campaign = await dbContext.Campaigns
            .SingleOrDefaultAsync(c => c.Id == campaignId && c.InstructorProfileId == profile.Id, cancellationToken);
        if (campaign is null) return NotFound();
        if (campaign.Status == CampaignStatus.Completed || campaign.Status == CampaignStatus.Cancelled)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Terminal campaigns cannot be changed." });
        campaign.Status = status;
        campaign.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { campaign.Id, status = campaign.Status.ToString() });
    }

    private async Task<InstructorProfile?> GetProfileAsync(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId)
            ? await profiles.GetByUserIdAsync(userId, cancellationToken)
            : null;
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static string Escape(string value)
    {
        if (value.IndexOfAny([',', '"', '\r', '\n']) < 0) return value;
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    public sealed record UpdatePricingRequest(decimal Price, decimal? DiscountPrice, string? Reason);
    public sealed record CoursePricingHistoryItem(Guid Id, decimal PreviousPrice, decimal NewPrice,
        decimal? PreviousDiscountPrice, decimal? NewDiscountPrice, string Currency, string Reason,
        Guid ChangedByUserId, DateTimeOffset ChangedAtUtc, string ApprovalStatus);
    public sealed record CoursePricingDto(Guid Id, string Title, decimal Price, decimal? DiscountPrice,
        string Currency, string PricingModel, IReadOnlyList<CoursePricingHistoryItem> History);
    public sealed record CreateCouponRequest(string? Code, string? Name, string? Description,
        string? InternalNotes, string Type, decimal Value, string? Currency, decimal MinPurchaseAmount,
        decimal? MaxDiscountAmount, DateTimeOffset? StartsAtUtc, DateTimeOffset? ExpiresAtUtc,
        int? UsageLimit, int PerUserLimit, bool FirstPurchaseOnly, bool Publish,
        IReadOnlyList<Guid>? CourseIds);
    public sealed record InstructorCouponItem(Guid Id, string Code, string Name, string Description,
        string Type, decimal Value, string Currency, string Scope, DateTimeOffset? StartsAtUtc,
        DateTimeOffset? ExpiresAtUtc, int? UsageLimit, int PerUserLimit, int RedemptionCount,
        bool IsActive, IReadOnlyList<Guid> CourseIds);
    public sealed record InstructorCouponPage(IReadOnlyList<InstructorCouponItem> Items, int Page,
        int PageSize, int TotalCount);
    public sealed record InstructorCouponRedemptionItem(Guid Id, Guid? OrderId, decimal Amount,
        string Currency, DateTimeOffset RedeemedAtUtc);
    public sealed record CreateCampaignRequest(string Name, string? Description, string? Objective,
        string? Type, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, string DiscountType,
        decimal DiscountValue, string? Currency, decimal MinPurchaseAmount, Guid? CouponId,
        bool Launch, IReadOnlyList<Guid> CourseIds);
    public sealed record InstructorCampaignItem(Guid Id, string Name, string Description, string Status,
        string Type, string Objective, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc,
        Guid? CouponId, IReadOnlyList<Guid> CourseIds, DateTimeOffset CreatedAtUtc);
    public sealed record LandingPageRequest(string? Title, string? Subtitle, string? Description,
        string? Slug, string? SeoTitle, string? MetaDescription, string? CanonicalUrl,
        string? SearchKeywords, string? SocialTitle, string? SocialDescription,
        string? SocialPreviewImageUrl);
    public sealed record MarketingSettingsRequest(string? DefaultTimezone, string? DefaultCurrency,
        bool CouponNotificationsEnabled, bool CampaignNotificationsEnabled, string? DefaultTrackingParameters);
    public sealed record RecordMarketingEventRequest(string EventType, Guid? CourseId, Guid? CampaignId,
        Guid? CouponId, string? Source, string? SourceParameter);
}
