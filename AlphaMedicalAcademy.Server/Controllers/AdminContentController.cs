using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/content")]
[Authorize]
public sealed class AdminContentController(
    ApplicationDbContext dbContext,
    IAuditService audit) : ControllerBase
{
    private const string FooterKey = "footer.content";

    // ---- Pages ----
    [HttpGet("pages")]
    public async Task<IActionResult> ListPages([FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (!CanManage()) return Forbid();
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });
        var query = dbContext.ContentPages.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Title.Contains(term) || p.Slug.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(p => p.SortOrder).ThenByDescending(p => p.UpdatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return Ok(new PagedResult<ContentPage>(items, page, pageSize, total));
    }

    [HttpPost("pages")]
    public async Task<IActionResult> CreatePage([FromBody] PageRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var pageEntity = new ContentPage
        {
            Slug = request.Slug.Trim(), Title = request.Title.Trim(), Subtitle = request.Subtitle?.Trim() ?? string.Empty,
            Body = request.Body ?? string.Empty, HeroImageUrl = request.HeroImageUrl, MetaTitle = request.MetaTitle,
            MetaDescription = request.MetaDescription, IsPublished = request.IsPublished, PublishAtUtc = request.PublishAtUtc, SortOrder = request.SortOrder
        };
        dbContext.ContentPages.Add(pageEntity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.page.create", nameof(ContentPage), pageEntity.Id.ToString(), pageEntity.Slug, cancellationToken);
        return CreatedAtAction(nameof(ListPages), new { }, pageEntity);
    }

    [HttpPut("pages/{id:guid}")]
    public async Task<IActionResult> UpdatePage(Guid id, [FromBody] PageRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var pageEntity = await dbContext.ContentPages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pageEntity is null) return NotFound();
        pageEntity.Slug = request.Slug.Trim(); pageEntity.Title = request.Title.Trim();
        pageEntity.Subtitle = request.Subtitle?.Trim() ?? string.Empty; pageEntity.Body = request.Body ?? string.Empty;
        pageEntity.HeroImageUrl = request.HeroImageUrl; pageEntity.MetaTitle = request.MetaTitle;
        pageEntity.MetaDescription = request.MetaDescription; pageEntity.IsPublished = request.IsPublished;
        pageEntity.PublishAtUtc = request.PublishAtUtc;
        pageEntity.SortOrder = request.SortOrder; pageEntity.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.page.update", nameof(ContentPage), id.ToString(), pageEntity.Slug, cancellationToken);
        return Ok(pageEntity);
    }

    [HttpDelete("pages/{id:guid}")]
    public async Task<IActionResult> DeletePage(Guid id, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var pageEntity = await dbContext.ContentPages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pageEntity is null) return NotFound();
        dbContext.ContentPages.Remove(pageEntity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.page.delete", nameof(ContentPage), id.ToString(), null, cancellationToken);
        return NoContent();
    }

    // ---- Blog ----
    [HttpGet("blog")]
    public async Task<IActionResult> ListBlog([FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (!CanManage()) return Forbid();
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });
        var query = dbContext.BlogPosts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b => b.Title.Contains(term) || b.Slug.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(b => b.PublishedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return Ok(new PagedResult<BlogPost>(items, page, pageSize, total));
    }

    [HttpPost("blog")]
    public async Task<IActionResult> CreateBlog([FromBody] BlogRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var post = new BlogPost
        {
            Slug = request.Slug.Trim(), Title = request.Title.Trim(), Excerpt = request.Excerpt ?? string.Empty,
            Body = request.Body ?? string.Empty, CoverImageUrl = request.CoverImageUrl, AuthorName = request.AuthorName?.Trim() ?? "Academy",
            Category = request.Category?.Trim() ?? "Academy", MetaTitle = request.MetaTitle, MetaDescription = request.MetaDescription,
            ReadingMinutes = request.ReadingMinutes <= 0 ? 5 : request.ReadingMinutes, IsPublished = request.IsPublished, PublishAtUtc = request.PublishAtUtc
        };
        dbContext.BlogPosts.Add(post);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.blog.create", nameof(BlogPost), post.Id.ToString(), post.Slug, cancellationToken);
        return CreatedAtAction(nameof(ListBlog), new { }, post);
    }

    [HttpPut("blog/{id:guid}")]
    public async Task<IActionResult> UpdateBlog(Guid id, [FromBody] BlogRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var post = await dbContext.BlogPosts.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (post is null) return NotFound();
        post.Slug = request.Slug.Trim(); post.Title = request.Title.Trim(); post.Excerpt = request.Excerpt ?? string.Empty;
        post.Body = request.Body ?? string.Empty; post.CoverImageUrl = request.CoverImageUrl;
        post.AuthorName = request.AuthorName?.Trim() ?? "Academy"; post.Category = request.Category?.Trim() ?? "Academy";
        post.MetaTitle = request.MetaTitle; post.MetaDescription = request.MetaDescription;
        post.ReadingMinutes = request.ReadingMinutes <= 0 ? 5 : request.ReadingMinutes;
        post.IsPublished = request.IsPublished; post.PublishAtUtc = request.PublishAtUtc; post.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.blog.update", nameof(BlogPost), id.ToString(), post.Slug, cancellationToken);
        return Ok(post);
    }

    [HttpDelete("blog/{id:guid}")]
    public async Task<IActionResult> DeleteBlog(Guid id, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var post = await dbContext.BlogPosts.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (post is null) return NotFound();
        dbContext.BlogPosts.Remove(post);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.blog.delete", nameof(BlogPost), id.ToString(), null, cancellationToken);
        return NoContent();
    }

    // ---- FAQs ----
    [HttpGet("faqs")]
    public async Task<IActionResult> ListFaqs([FromQuery] string? search, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var query = dbContext.FaqItems.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(f => f.Question.Contains(term));
        }
        return Ok(await query.OrderBy(f => f.SortOrder).ToListAsync(cancellationToken));
    }

    [HttpPost("faqs")]
    public async Task<IActionResult> CreateFaq([FromBody] FaqRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = new FaqItem { Question = request.Question.Trim(), Answer = request.Answer.Trim(), Category = request.Category?.Trim() ?? "General", IsPublished = request.IsPublished, SortOrder = request.SortOrder };
        dbContext.FaqItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.faq.create", nameof(FaqItem), item.Id.ToString(), null, cancellationToken);
        return Ok(item);
    }

    [HttpPut("faqs/{id:guid}")]
    public async Task<IActionResult> UpdateFaq(Guid id, [FromBody] FaqRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = await dbContext.FaqItems.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (item is null) return NotFound();
        item.Question = request.Question.Trim(); item.Answer = request.Answer.Trim();
        item.Category = request.Category?.Trim() ?? "General"; item.IsPublished = request.IsPublished; item.SortOrder = request.SortOrder;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.faq.update", nameof(FaqItem), id.ToString(), null, cancellationToken);
        return Ok(item);
    }

    [HttpDelete("faqs/{id:guid}")]
    public async Task<IActionResult> DeleteFaq(Guid id, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = await dbContext.FaqItems.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.FaqItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.faq.delete", nameof(FaqItem), id.ToString(), null, cancellationToken);
        return NoContent();
    }

    // ---- Testimonials ----
    [HttpGet("testimonials")]
    public async Task<IActionResult> ListTestimonials(CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        return Ok(await dbContext.Testimonials.AsNoTracking().OrderBy(t => t.SortOrder).ToListAsync(cancellationToken));
    }

    [HttpPost("testimonials")]
    public async Task<IActionResult> CreateTestimonial([FromBody] TestimonialRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = new Testimonial { StudentName = request.StudentName.Trim(), Role = request.Role?.Trim() ?? string.Empty, Quote = request.Quote.Trim(), Rating = Math.Clamp(request.Rating, 1, 5), AvatarUrl = request.AvatarUrl, IsPublished = request.IsPublished, SortOrder = request.SortOrder };
        dbContext.Testimonials.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.testimonial.create", nameof(Testimonial), item.Id.ToString(), null, cancellationToken);
        return Ok(item);
    }

    [HttpPut("testimonials/{id:guid}")]
    public async Task<IActionResult> UpdateTestimonial(Guid id, [FromBody] TestimonialRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = await dbContext.Testimonials.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (item is null) return NotFound();
        item.StudentName = request.StudentName.Trim(); item.Role = request.Role?.Trim() ?? string.Empty;
        item.Quote = request.Quote.Trim(); item.Rating = Math.Clamp(request.Rating, 1, 5);
        item.AvatarUrl = request.AvatarUrl; item.IsPublished = request.IsPublished; item.SortOrder = request.SortOrder;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.testimonial.update", nameof(Testimonial), id.ToString(), null, cancellationToken);
        return Ok(item);
    }

    [HttpDelete("testimonials/{id:guid}")]
    public async Task<IActionResult> DeleteTestimonial(Guid id, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = await dbContext.Testimonials.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.Testimonials.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.testimonial.delete", nameof(Testimonial), id.ToString(), null, cancellationToken);
        return NoContent();
    }

    // ---- Navigation ----
    [HttpGet("navigation")]
    public async Task<IActionResult> ListNavigation(CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        return Ok(await dbContext.NavigationItems.AsNoTracking().OrderBy(n => n.Location).ThenBy(n => n.SortOrder).ToListAsync(cancellationToken));
    }

    [HttpPost("navigation")]
    public async Task<IActionResult> CreateNavigation([FromBody] NavigationRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = new NavigationItem { Label = request.Label.Trim(), Url = request.Url.Trim(), Location = request.Location?.Trim() ?? "Header", SortOrder = request.SortOrder, IsPublished = request.IsPublished };
        dbContext.NavigationItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.navigation.create", nameof(NavigationItem), item.Id.ToString(), item.Label, cancellationToken);
        return Ok(item);
    }

    [HttpPut("navigation/{id:guid}")]
    public async Task<IActionResult> UpdateNavigation(Guid id, [FromBody] NavigationRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = await dbContext.NavigationItems.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
        if (item is null) return NotFound();
        item.Label = request.Label.Trim(); item.Url = request.Url.Trim();
        item.Location = request.Location?.Trim() ?? "Header"; item.SortOrder = request.SortOrder;
        item.IsPublished = request.IsPublished; item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.navigation.update", nameof(NavigationItem), id.ToString(), item.Label, cancellationToken);
        return Ok(item);
    }

    [HttpDelete("navigation/{id:guid}")]
    public async Task<IActionResult> DeleteNavigation(Guid id, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = await dbContext.NavigationItems.FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.NavigationItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.navigation.delete", nameof(NavigationItem), id.ToString(), null, cancellationToken);
        return NoContent();
    }

    // ---- Site announcements ----
    [HttpGet("announcements")]
    public async Task<IActionResult> ListAnnouncements(CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        return Ok(await dbContext.SiteAnnouncements.AsNoTracking().OrderByDescending(a => a.CreatedAtUtc).ToListAsync(cancellationToken));
    }

    [HttpPost("announcements")]
    public async Task<IActionResult> CreateAnnouncement([FromBody] AnnouncementRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = new SiteAnnouncement { Title = request.Title.Trim(), Body = request.Body.Trim(), Link = request.Link, IsPublished = request.IsPublished, PublishAtUtc = request.PublishAtUtc };
        dbContext.SiteAnnouncements.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.announcement.create", nameof(SiteAnnouncement), item.Id.ToString(), item.Title, cancellationToken);
        return Ok(item);
    }

    [HttpPut("announcements/{id:guid}")]
    public async Task<IActionResult> UpdateAnnouncement(Guid id, [FromBody] AnnouncementRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = await dbContext.SiteAnnouncements.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (item is null) return NotFound();
        item.Title = request.Title.Trim(); item.Body = request.Body.Trim(); item.Link = request.Link;
        item.IsPublished = request.IsPublished; item.PublishAtUtc = request.PublishAtUtc; item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.announcement.update", nameof(SiteAnnouncement), id.ToString(), item.Title, cancellationToken);
        return Ok(item);
    }

    [HttpDelete("announcements/{id:guid}")]
    public async Task<IActionResult> DeleteAnnouncement(Guid id, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var item = await dbContext.SiteAnnouncements.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.SiteAnnouncements.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.announcement.delete", nameof(SiteAnnouncement), id.ToString(), null, cancellationToken);
        return NoContent();
    }

    // ---- Homepage blocks ----
    [HttpGet("homepage")]
    public async Task<IActionResult> GetHomepage(CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var stats = await dbContext.SiteStats.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync(cancellationToken);
        var benefits = await dbContext.LearningBenefits.AsNoTracking().OrderBy(b => b.SortOrder).ToListAsync(cancellationToken);
        var steps = await dbContext.HowItWorksSteps.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync(cancellationToken);
        return Ok(new HomepageResponse(stats, benefits, steps));
    }

    [HttpPut("homepage")]
    public async Task<IActionResult> UpdateHomepage([FromBody] HomepageRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        dbContext.SiteStats.RemoveRange(dbContext.SiteStats);
        dbContext.LearningBenefits.RemoveRange(dbContext.LearningBenefits);
        dbContext.HowItWorksSteps.RemoveRange(dbContext.HowItWorksSteps);
        foreach (var stat in request.Stats ?? Array.Empty<StatRequest>())
            dbContext.SiteStats.Add(new SiteStat { Label = stat.Label.Trim(), Value = stat.Value.Trim(), SortOrder = stat.SortOrder });
        foreach (var benefit in request.Benefits ?? Array.Empty<BenefitRequest>())
            dbContext.LearningBenefits.Add(new LearningBenefit { Title = benefit.Title.Trim(), Description = benefit.Description.Trim(), Icon = benefit.Icon ?? "✦", SortOrder = benefit.SortOrder });
        foreach (var step in request.Steps ?? Array.Empty<StepRequest>())
            dbContext.HowItWorksSteps.Add(new HowItWorksStep { Title = step.Title.Trim(), Description = step.Description.Trim(), SortOrder = step.SortOrder });
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.homepage.update", "Homepage", null, null, cancellationToken);
        return NoContent();
    }

    // ---- Footer ----
    [HttpGet("footer")]
    public async Task<IActionResult> GetFooter(CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var setting = await dbContext.SiteSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == FooterKey, cancellationToken);
        return Ok(new FooterResponse(setting?.Value ?? string.Empty));
    }

    [HttpPut("footer")]
    public async Task<IActionResult> UpdateFooter([FromBody] FooterRequest request, CancellationToken cancellationToken)
    {
        if (!CanManage()) return Forbid();
        var setting = await dbContext.SiteSettings.FirstOrDefaultAsync(s => s.Key == FooterKey, cancellationToken);
        if (setting is null)
        {
            setting = new SiteSetting { Key = FooterKey };
            dbContext.SiteSettings.Add(setting);
        }
        setting.Value = request.Content ?? string.Empty;
        setting.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await audit.RecordAsync("content.footer.update", nameof(SiteSetting), FooterKey, null, cancellationToken);
        return NoContent();
    }

    private bool CanManage() =>
        User.IsInRole("SuperAdministrator") || User.IsInRole("Administrator")
        || User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesManage);

    public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);
    public sealed record PageRequest(string Slug, string Title, string? Subtitle, string? Body, string? HeroImageUrl, string? MetaTitle, string? MetaDescription, bool IsPublished, DateTimeOffset? PublishAtUtc, int SortOrder);
    public sealed record BlogRequest(string Slug, string Title, string? Excerpt, string? Body, string? CoverImageUrl, string? AuthorName, string? Category, string? MetaTitle, string? MetaDescription, int ReadingMinutes, bool IsPublished, DateTimeOffset? PublishAtUtc);
    public sealed record FaqRequest(string Question, string Answer, string? Category, bool IsPublished, int SortOrder);
    public sealed record TestimonialRequest(string StudentName, string? Role, string Quote, int Rating, string? AvatarUrl, bool IsPublished, int SortOrder);
    public sealed record NavigationRequest(string Label, string Url, string? Location, int SortOrder, bool IsPublished);
    public sealed record AnnouncementRequest(string Title, string Body, string? Link, bool IsPublished, DateTimeOffset? PublishAtUtc);
    public sealed record StatRequest(string Label, string Value, int SortOrder);
    public sealed record BenefitRequest(string Title, string Description, string? Icon, int SortOrder);
    public sealed record StepRequest(string Title, string Description, int SortOrder);
    public sealed record HomepageRequest(IReadOnlyList<StatRequest>? Stats, IReadOnlyList<BenefitRequest>? Benefits, IReadOnlyList<StepRequest>? Steps);
    public sealed record HomepageResponse(IReadOnlyList<SiteStat> Stats, IReadOnlyList<LearningBenefit> Benefits, IReadOnlyList<HowItWorksStep> Steps);
    public sealed record FooterRequest(string? Content);
    public sealed record FooterResponse(string Content);
}