using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/content-pages")]
[Authorize(Policy = PermissionCatalog.ContentManage)]
public sealed class AdminContentPagesController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics(CancellationToken cancellationToken)
    {
        var total = await dbContext.AdminContentPages.AsNoTracking().CountAsync(cancellationToken);
        var published = await dbContext.AdminContentPages.AsNoTracking().CountAsync(p => p.Status == AdminContentPageStatus.Published, cancellationToken);
        var drafts = await dbContext.AdminContentPages.AsNoTracking().CountAsync(p => p.Status == AdminContentPageStatus.Draft, cancellationToken);
        var archived = await dbContext.AdminContentPages.AsNoTracking().CountAsync(p => p.Status == AdminContentPageStatus.Archived, cancellationToken);
        return Ok(new { total, published, drafts, archived });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = dbContext.AdminContentPages.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<AdminContentPageStatus>(status, true, out var parsedStatus))
            query = query.Where(p => p.Status == parsedStatus);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Title.Contains(term) || p.Slug.Contains(term) || p.Summary!.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(p => p.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ContentPageListResponse(
                p.Id, p.Slug, p.Title, p.TitleFa, p.TitlePs,
                p.Summary, p.SummaryFa, p.SummaryPs,
                p.Type.ToString(), p.Status.ToString(), p.IsSystemPage,
                p.Version, p.CreatedAtUtc, p.UpdatedAtUtc, p.PublishedAtUtc
            ))
            .ToListAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new PagedResponse<ContentPageListResponse>(items, page, pageSize, total));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var page = await dbContext.AdminContentPages.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (page is null) return NotFound();

        return Ok(new ContentPageDetailResponse(
            page.Id, page.Slug, page.Title, page.TitleFa, page.TitlePs,
            page.Content, page.ContentFa, page.ContentPs,
            page.Summary, page.SummaryFa, page.SummaryPs,
            page.Type.ToString(), page.Status.ToString(), page.IsSystemPage,
            page.MetaDescription, page.MetaKeywords, page.CanonicalUrl,
            page.Version, page.CreatedAtUtc, page.UpdatedAtUtc, page.PublishedAtUtc,
            page.CreatedByUserId, page.UpdatedByUserId
        ));
    }

    [HttpGet("slug/{slug}")]
    public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var page = await dbContext.AdminContentPages.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);
        if (page is null) return NotFound();

        return Ok(new ContentPageDetailResponse(
            page.Id, page.Slug, page.Title, page.TitleFa, page.TitlePs,
            page.Content, page.ContentFa, page.ContentPs,
            page.Summary, page.SummaryFa, page.SummaryPs,
            page.Type.ToString(), page.Status.ToString(), page.IsSystemPage,
            page.MetaDescription, page.MetaKeywords, page.CanonicalUrl,
            page.Version, page.CreatedAtUtc, page.UpdatedAtUtc, page.PublishedAtUtc,
            page.CreatedByUserId, page.UpdatedByUserId
        ));
    }

    [HttpGet("{id:guid}/versions")]
    public async Task<IActionResult> GetVersions(Guid id, CancellationToken cancellationToken)
    {
        var page = await dbContext.AdminContentPages.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (page is null) return NotFound();

        var versions = await dbContext.AdminContentPageVersions.AsNoTracking()
            .Where(v => v.ContentPageId == id)
            .OrderByDescending(v => v.Version)
            .Select(v => new ContentPageVersionResponse(
                v.Id, v.Version, v.Title, v.TitleFa, v.TitlePs,
                v.Content, v.ContentFa, v.ContentPs,
                v.Summary, v.SummaryFa, v.SummaryPs,
                v.ChangedByUserId, v.ChangeReason, v.CreatedAtUtc
            ))
            .ToListAsync(cancellationToken);

        return Ok(versions);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ContentPageRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Slug))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Slug is required." });
        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Title is required." });

        var slug = request.Slug.Trim().ToLowerInvariant();
        var exists = await dbContext.AdminContentPages.AnyAsync(p => p.Slug == slug, cancellationToken);
        if (exists)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Slug already exists." });

        var userId = User.FindFirst("sub")?.Value;
        var page = new AdminContentPage
        {
            Slug = slug,
            Title = request.Title,
            TitleFa = request.TitleFa,
            TitlePs = request.TitlePs,
            Content = request.Content ?? string.Empty,
            ContentFa = request.ContentFa,
            ContentPs = request.ContentPs,
            Summary = request.Summary,
            SummaryFa = request.SummaryFa,
            SummaryPs = request.SummaryPs,
            Type = Enum.TryParse<AdminContentPageType>(request.Type, true, out var type) ? type : AdminContentPageType.Markdown,
            Status = Enum.TryParse<AdminContentPageStatus>(request.Status, true, out var status) ? status : AdminContentPageStatus.Draft,
            IsSystemPage = request.IsSystemPage,
            MetaDescription = request.MetaDescription,
            MetaKeywords = request.MetaKeywords,
            CanonicalUrl = request.CanonicalUrl,
            CreatedByUserId = userId,
            UpdatedByUserId = userId
        };

        if (page.Status == AdminContentPageStatus.Published)
            page.PublishedAtUtc = DateTimeOffset.UtcNow;

        dbContext.AdminContentPages.Add(page);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Create initial version
        var version = new AdminContentPageVersion
        {
            ContentPageId = page.Id,
            Version = 1,
            Title = page.Title,
            TitleFa = page.TitleFa,
            TitlePs = page.TitlePs,
            Content = page.Content,
            ContentFa = page.ContentFa,
            ContentPs = page.ContentPs,
            Summary = page.Summary,
            SummaryFa = page.SummaryFa,
            SummaryPs = page.SummaryPs,
            ChangedByUserId = userId,
            ChangeReason = "Initial creation"
        };
        dbContext.AdminContentPageVersions.Add(version);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = page.Id }, new ContentPageDetailResponse(
            page.Id, page.Slug, page.Title, page.TitleFa, page.TitlePs,
            page.Content, page.ContentFa, page.ContentPs,
            page.Summary, page.SummaryFa, page.SummaryPs,
            page.Type.ToString(), page.Status.ToString(), page.IsSystemPage,
            page.MetaDescription, page.MetaKeywords, page.CanonicalUrl,
            page.Version, page.CreatedAtUtc, page.UpdatedAtUtc, page.PublishedAtUtc,
            page.CreatedByUserId, page.UpdatedByUserId
        ));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ContentPageRequest request, CancellationToken cancellationToken)
    {
        var page = await dbContext.AdminContentPages
            .Include(p => p.Versions)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (page is null) return NotFound();

        if (page.IsSystemPage && !User.IsInRole("SuperAdministrator"))
            return Forbid();

        var slug = request.Slug?.Trim().ToLowerInvariant() ?? page.Slug;
        if (slug != page.Slug)
        {
            var exists = await dbContext.AdminContentPages.AnyAsync(p => p.Slug == slug && p.Id != id, cancellationToken);
            if (exists)
                return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Slug already exists." });
        }

        var userId = User.FindFirst("sub")?.Value;
        var nextVersion = page.Versions.Count > 0 ? page.Versions.Max(v => v.Version) + 1 : 1;

        // Create version from current state
        var version = new AdminContentPageVersion
        {
            ContentPageId = page.Id,
            Version = nextVersion,
            Title = page.Title,
            TitleFa = page.TitleFa,
            TitlePs = page.TitlePs,
            Content = page.Content,
            ContentFa = page.ContentFa,
            ContentPs = page.ContentPs,
            Summary = page.Summary,
            SummaryFa = page.SummaryFa,
            SummaryPs = page.SummaryPs,
            ChangedByUserId = userId,
            ChangeReason = request.ChangeReason ?? "Updated"
        };
        dbContext.AdminContentPageVersions.Add(version);

        // Update page
        page.Slug = slug;
        page.Title = request.Title ?? page.Title;
        page.TitleFa = request.TitleFa;
        page.TitlePs = request.TitlePs;
        page.Content = request.Content ?? page.Content;
        page.ContentFa = request.ContentFa;
        page.ContentPs = request.ContentPs;
        page.Summary = request.Summary;
        page.SummaryFa = request.SummaryFa;
        page.SummaryPs = request.SummaryPs;
        
        if (!string.IsNullOrWhiteSpace(request.Type) && Enum.TryParse<AdminContentPageType>(request.Type, true, out var type))
            page.Type = type;
        
        var previousStatus = page.Status;
        if (!string.IsNullOrWhiteSpace(request.Status) && Enum.TryParse<AdminContentPageStatus>(request.Status, true, out var status))
            page.Status = status;

        page.IsSystemPage = request.IsSystemPage;
        page.MetaDescription = request.MetaDescription;
        page.MetaKeywords = request.MetaKeywords;
        page.CanonicalUrl = request.CanonicalUrl;
        page.UpdatedByUserId = userId;
        page.UpdatedAtUtc = DateTimeOffset.UtcNow;
        page.Version = nextVersion;

        if (previousStatus != AdminContentPageStatus.Published && page.Status == AdminContentPageStatus.Published)
            page.PublishedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new ContentPageDetailResponse(
            page.Id, page.Slug, page.Title, page.TitleFa, page.TitlePs,
            page.Content, page.ContentFa, page.ContentPs,
            page.Summary, page.SummaryFa, page.SummaryPs,
            page.Type.ToString(), page.Status.ToString(), page.IsSystemPage,
            page.MetaDescription, page.MetaKeywords, page.CanonicalUrl,
            page.Version, page.CreatedAtUtc, page.UpdatedAtUtc, page.PublishedAtUtc,
            page.CreatedByUserId, page.UpdatedByUserId
        ));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var page = await dbContext.AdminContentPages.FindAsync([id], cancellationToken);
        if (page is null) return NotFound();

        if (page.IsSystemPage && !User.IsInRole("SuperAdministrator"))
            return Forbid();

        dbContext.AdminContentPages.Remove(page);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/restore-version/{version:int}")]
    public async Task<IActionResult> RestoreVersion(Guid id, int version, CancellationToken cancellationToken)
    {
        var page = await dbContext.AdminContentPages
            .Include(p => p.Versions)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (page is null) return NotFound();

        var versionToRestore = page.Versions.FirstOrDefault(v => v.Version == version);
        if (versionToRestore is null) return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Version not found." });

        var userId = User.FindFirst("sub")?.Value;
        var nextVersion = page.Versions.Max(v => v.Version) + 1;

        // Create version from current state before restore
        var currentVersion = new AdminContentPageVersion
        {
            ContentPageId = page.Id,
            Version = nextVersion,
            Title = page.Title,
            TitleFa = page.TitleFa,
            TitlePs = page.TitlePs,
            Content = page.Content,
            ContentFa = page.ContentFa,
            ContentPs = page.ContentPs,
            Summary = page.Summary,
            SummaryFa = page.SummaryFa,
            SummaryPs = page.SummaryPs,
            ChangedByUserId = userId,
            ChangeReason = $"Restored to version {version}"
        };
        dbContext.AdminContentPageVersions.Add(currentVersion);

        // Restore from selected version
        page.Title = versionToRestore.Title;
        page.TitleFa = versionToRestore.TitleFa;
        page.TitlePs = versionToRestore.TitlePs;
        page.Content = versionToRestore.Content;
        page.ContentFa = versionToRestore.ContentFa;
        page.ContentPs = versionToRestore.ContentPs;
        page.Summary = versionToRestore.Summary;
        page.SummaryFa = versionToRestore.SummaryFa;
        page.SummaryPs = versionToRestore.SummaryPs;
        page.UpdatedByUserId = userId;
        page.UpdatedAtUtc = DateTimeOffset.UtcNow;
        page.Version = nextVersion;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new ContentPageDetailResponse(
            page.Id, page.Slug, page.Title, page.TitleFa, page.TitlePs,
            page.Content, page.ContentFa, page.ContentPs,
            page.Summary, page.SummaryFa, page.SummaryPs,
            page.Type.ToString(), page.Status.ToString(), page.IsSystemPage,
            page.MetaDescription, page.MetaKeywords, page.CanonicalUrl,
            page.Version, page.CreatedAtUtc, page.UpdatedAtUtc, page.PublishedAtUtc,
            page.CreatedByUserId, page.UpdatedByUserId
        ));
    }

    public sealed record ContentPageListResponse(
        Guid Id, string Slug, string Title, string? TitleFa, string? TitlePs,
        string? Summary, string? SummaryFa, string? SummaryPs,
        string Type, string Status, bool IsSystemPage,
        int Version, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, DateTimeOffset? PublishedAtUtc);

    public sealed record ContentPageDetailResponse(
        Guid Id, string Slug, string Title, string? TitleFa, string? TitlePs,
        string Content, string? ContentFa, string? ContentPs,
        string? Summary, string? SummaryFa, string? SummaryPs,
        string Type, string Status, bool IsSystemPage,
        string? MetaDescription, string? MetaKeywords, string? CanonicalUrl,
        int Version, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, DateTimeOffset? PublishedAtUtc,
        string? CreatedByUserId, string? UpdatedByUserId);

    public sealed record ContentPageVersionResponse(
        Guid Id, int Version, string Title, string? TitleFa, string? TitlePs,
        string Content, string? ContentFa, string? ContentPs,
        string? Summary, string? SummaryFa, string? SummaryPs,
        string? ChangedByUserId, string? ChangeReason, DateTimeOffset CreatedAtUtc);

    public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

    public sealed record ContentPageRequest(
        string Slug, string Title, string? TitleFa, string? TitlePs,
        string? Content, string? ContentFa, string? ContentPs,
        string? Summary, string? SummaryFa, string? SummaryPs,
        string Type, string Status, bool IsSystemPage,
        string? MetaDescription, string? MetaKeywords, string? CanonicalUrl,
        string? ChangeReason);
}