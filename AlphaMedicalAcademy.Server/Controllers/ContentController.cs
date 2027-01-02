using System.Text.Json;
using System.Text;
using System.Security;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/content")]
public sealed class ContentController(
    ApplicationDbContext dbContext,
    IOptions<ApplicationFoundationOptions> foundationOptions) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet("home")]
    public async Task<IActionResult> GetHome(CancellationToken cancellationToken)
    {
        var page = await dbContext.ContentPages.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Slug == "home" && candidate.IsPublished, cancellationToken);
        return Ok(new HomeContentResponse(
            page is null ? null : new ContentPageResponse(page.Slug, page.Title, page.Subtitle, page.Body, page.HeroImageUrl, page.MetaTitle, page.MetaDescription)));
    }

    [HttpGet("pages")]
    public async Task<IActionResult> GetPages(CancellationToken cancellationToken)
    {
        var pages = await dbContext.ContentPages.AsNoTracking()
            .Where(page => page.IsPublished)
            .OrderBy(page => page.SortOrder)
            .Select(page => new ContentPageSummary(page.Slug, page.Title, page.Subtitle))
            .ToListAsync(cancellationToken);
        return Ok(pages);
    }

    [HttpGet("pages/{slug}")]
    public async Task<IActionResult> GetPage(string slug, CancellationToken cancellationToken)
    {
        var page = await dbContext.ContentPages.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Slug == slug && candidate.IsPublished, cancellationToken);
        if (page is null) return NotFound();
        return Ok(new ContentPageResponse(page.Slug, page.Title, page.Subtitle, page.Body, page.HeroImageUrl, page.MetaTitle, page.MetaDescription));
    }

    [HttpGet("blog")]
    public async Task<IActionResult> GetBlog(
        [FromQuery] string? category,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 9,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 50) return BadRequest(new ProblemDetails { Status = 400, Title = "Page must be positive and pageSize must be between 1 and 50." });
        var query = dbContext.BlogPosts.AsNoTracking().Where(post => post.IsPublished);
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(post => post.Category == category.Trim());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (term.Length > 120) return BadRequest(new ProblemDetails { Status = 400, Title = "Search text cannot exceed 120 characters." });
            query = query.Where(post => post.Title.Contains(term) || post.Excerpt.Contains(term));
        }
        var totalCount = await query.CountAsync(cancellationToken);
        var posts = await query
            .OrderByDescending(post => post.PublishedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(post => new BlogPostSummary(post.Slug, post.Title, post.Excerpt, post.CoverImageUrl, post.AuthorName, post.Category, post.ReadingMinutes, post.PublishedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(new PagedContentResponse<BlogPostSummary>(posts, page, pageSize, totalCount));
    }

    [HttpGet("blog/{slug}")]
    public async Task<IActionResult> GetBlogPost(string slug, CancellationToken cancellationToken)
    {
        var post = await dbContext.BlogPosts.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Slug == slug && candidate.IsPublished, cancellationToken);
        if (post is null) return NotFound();
        return Ok(new BlogPostResponse(post.Slug, post.Title, post.Excerpt, post.Body, post.CoverImageUrl, post.AuthorName, post.Category, post.ReadingMinutes, post.PublishedAtUtc, post.MetaTitle, post.MetaDescription));
    }

    [HttpGet("testimonials")]
    public async Task<IActionResult> GetTestimonials(CancellationToken cancellationToken)
    {
        var testimonials = await dbContext.Testimonials.AsNoTracking()
            .Where(testimonial => testimonial.IsPublished)
            .OrderBy(testimonial => testimonial.SortOrder)
            .Select(testimonial => new TestimonialResponse(testimonial.StudentName, testimonial.Role, testimonial.Quote, testimonial.Rating, testimonial.AvatarUrl))
            .ToListAsync(cancellationToken);
        return Ok(testimonials);
    }

    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans(CancellationToken cancellationToken)
    {
        var plans = await dbContext.MembershipPlans.AsNoTracking()
            .Where(plan => plan.IsActive)
            .OrderBy(plan => plan.SortOrder)
            .ToListAsync(cancellationToken);
        var responses = plans.Select(plan => new MembershipPlanResponse(
            plan.Name, plan.Slug, plan.Tagline, plan.MonthlyPrice, plan.YearlyPrice, plan.Currency,
            ParseList(plan.FeaturesJson), plan.IsFeatured, plan.CtaLabel)).ToList();
        return Ok(responses);
    }

    [HttpGet("instructors")]
    public async Task<IActionResult> GetInstructors([FromQuery] string? search,
        [FromQuery] string? specialization, [FromQuery] int page = 1, [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.InstructorProfiles.AsNoTracking()
            .Where(instructor => instructor.IsPublished &&
                instructor.Status == InstructorStatus.Active &&
                instructor.PublicationState == InstructorProfilePublicationState.Published);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(instructor => instructor.Name.Contains(term)
                || instructor.Headline.Contains(term)
                || instructor.Department.Contains(term)
                || (instructor.SpecialtiesJson != null && instructor.SpecialtiesJson.Contains(term)));
        }
        if (!string.IsNullOrWhiteSpace(specialization))
            query = query.Where(instructor => instructor.SpecialtiesJson != null
                && instructor.SpecialtiesJson.Contains(specialization));
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 12 : pageSize;
        var rows = await query
            .OrderBy(instructor => instructor.SortOrder)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(instructor => new
            {
                instructor.Slug,
                instructor.Name,
                instructor.Headline,
                instructor.Bio,
                instructor.AvatarUrl,
                instructor.Department,
                instructor.SpecialtiesJson,
                instructor.PublicVisibilityJson
            })
            .ToListAsync(cancellationToken);
        var instructors = rows.Select(instructor =>
        {
            var visibility = InstructorProfileVisibility.Parse(instructor.PublicVisibilityJson);
            return new InstructorSummary(
                instructor.Slug,
                instructor.Name,
                visibility.IsVisible("headline") ? instructor.Headline : string.Empty,
                visibility.IsVisible("bio") ? instructor.Bio : string.Empty,
                visibility.IsVisible("avatarUrl") ? instructor.AvatarUrl : null,
                visibility.IsVisible("department") ? instructor.Department : string.Empty,
                visibility.IsVisible("specialties") ? ParseSpecialties(instructor.SpecialtiesJson) : new List<string>());
        }).ToList();
        return Ok(instructors);
    }

    [HttpGet("instructors/{slug}")]
    public async Task<IActionResult> GetInstructor(string slug, CancellationToken cancellationToken)
    {
        var instructor = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(candidate => candidate.Slug == slug &&
                candidate.Status == InstructorStatus.Active &&
                candidate.IsPublished &&
                candidate.PublicationState == InstructorProfilePublicationState.Published, cancellationToken);
        if (instructor is null) return NotFound();
        var today = DateTime.UtcNow.Date;
        var analytics = await dbContext.InstructorProfileAnalytics
            .SingleOrDefaultAsync(a => a.InstructorProfileId == instructor.Id && a.DateUtc == today, cancellationToken);
        if (analytics is null)
        {
            analytics = new InstructorProfileAnalytics
            {
                Id = Guid.NewGuid(),
                InstructorProfileId = instructor.Id,
                DateUtc = today
            };
            dbContext.InstructorProfileAnalytics.Add(analytics);
        }
        analytics.ProfileViews += 1;
        await dbContext.SaveChangesAsync(cancellationToken);
        var visibility = InstructorProfileVisibility.Parse(instructor.PublicVisibilityJson);
        var courseIds = await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(assignment => assignment.InstructorProfileId == instructor.Id)
            .Select(assignment => assignment.CourseId)
            .ToListAsync(cancellationToken);
        var courses = visibility.IsVisible("courses")
            ? await dbContext.Courses.AsNoTracking()
                .Where(course => course.Status == CourseStatus.Published)
                .Where(course => courseIds.Contains(course.Id))
                .OrderByDescending(course => course.CreatedAtUtc)
                .Select(course => new CatalogController.CatalogCourseSummaryResponse(
                    course.Id, course.Title, course.Slug, course.ShortDescription, course.ThumbnailUrl,
                    course.DepartmentId, course.Department.Name, course.Department.Slug, course.Category.Name,
                    course.Difficulty.ToString(), course.Language, course.DurationMinutes, course.Price,
                    course.DiscountPrice, course.CertificateAvailable,
                    course.Instructor == null ? null : course.Instructor.FirstName + " " + course.Instructor.LastName,
                    dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id),
                    dbContext.CourseReviews.Where(r => r.CourseId == course.Id).Average(r => (double?)r.Rating) ?? 0,
                    dbContext.CourseReviews.Count(r => r.CourseId == course.Id)))
                .ToListAsync(cancellationToken)
            : new List<CatalogController.CatalogCourseSummaryResponse>();
        var publications = visibility.IsVisible("publications")
            ? await dbContext.InstructorPublications.AsNoTracking()
                .Where(publication => publication.InstructorProfileId == instructor.Id &&
                    publication.IsPublic && publication.Status == InstructorPortfolioModerationStatus.Approved)
                .Select(publication => new PublicPublicationResponse(publication.Id, publication.Title, publication.PublicationType,
                    publication.AuthorList, publication.PublicationDateUtc, publication.JournalOrPublisher, publication.Doi,
                    publication.Pmid, publication.ExternalUrl))
                .ToListAsync(cancellationToken)
            : new List<PublicPublicationResponse>();
        var achievements = visibility.IsVisible("achievements")
            ? await dbContext.InstructorAchievements.AsNoTracking()
                .Where(achievement => achievement.InstructorProfileId == instructor.Id &&
                    achievement.IsPublic && achievement.Status == InstructorPortfolioModerationStatus.Approved)
                .Select(achievement => new PublicAchievementResponse(achievement.Id, achievement.Title, achievement.Category,
                    achievement.IssuingOrganization, achievement.AchievementDateUtc, achievement.Description, achievement.IsAcademyIssued))
                .ToListAsync(cancellationToken)
            : new List<PublicAchievementResponse>();
        var languages = visibility.IsVisible("languages")
            ? await dbContext.InstructorLanguages.AsNoTracking()
                .Where(language => language.InstructorProfileId == instructor.Id && language.IsPublic)
                .Select(language => new PublicLanguageResponse(language.LanguageName, language.Proficiency,
                    language.IsTeachingLanguage, language.IsVerified))
                .ToListAsync(cancellationToken)
            : new List<PublicLanguageResponse>();
        return Ok(new InstructorProfileResponse(
            instructor.Slug,
            instructor.Name,
            visibility.IsVisible("headline") ? instructor.Headline : string.Empty,
            visibility.IsVisible("bio") ? instructor.Bio : string.Empty,
            visibility.IsVisible("avatarUrl") ? instructor.AvatarUrl : null,
            visibility.IsVisible("coverImageUrl") ? instructor.CoverImageUrl : null,
            visibility.IsVisible("department") ? instructor.Department : string.Empty,
            visibility.IsVisible("specialties") ? ParseSpecialties(instructor.SpecialtiesJson) : new List<string>(),
            courses,
            visibility.IsVisible("professionalTitle") ? instructor.ProfessionalDesignation : null,
            visibility.IsVisible("department") ? instructor.PrimarySpecialization : null,
            visibility.IsVisible("professionalMission") ? instructor.ProfessionalMission : null,
            visibility.IsVisible("careerOverview") ? instructor.CareerOverview : null,
            visibility.IsVisible("teachingPhilosophy") ? instructor.TeachingPhilosophy : null,
            instructor.IsVerified,
            instructor.VerifiedAtUtc,
            visibility.IsVisible("education") ? instructor.EducationJson : null,
            visibility.IsVisible("experience") ? instructor.ExperienceJson : null,
            languages, publications, achievements));
    }

    [HttpGet("faq")]
    public async Task<IActionResult> GetFaq(CancellationToken cancellationToken)
    {
        var items = await dbContext.FaqItems.AsNoTracking()
            .Where(faq => faq.IsPublished)
            .OrderBy(faq => faq.Category).ThenBy(faq => faq.SortOrder)
            .Select(faq => new FaqResponse(faq.Question, faq.Answer, faq.Category))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var stats = await dbContext.SiteStats.AsNoTracking()
            .OrderBy(stat => stat.SortOrder)
            .Select(stat => new StatResponse(stat.Label, stat.Value))
            .ToListAsync(cancellationToken);
        return Ok(stats);
    }

    [HttpGet("benefits")]
    public async Task<IActionResult> GetBenefits(CancellationToken cancellationToken)
    {
        var benefits = await dbContext.LearningBenefits.AsNoTracking()
            .OrderBy(benefit => benefit.SortOrder)
            .Select(benefit => new BenefitResponse(benefit.Title, benefit.Description, benefit.Icon))
            .ToListAsync(cancellationToken);
        return Ok(benefits);
    }

    [HttpGet("steps")]
    public async Task<IActionResult> GetSteps(CancellationToken cancellationToken)
    {
        var steps = await dbContext.HowItWorksSteps.AsNoTracking()
            .OrderBy(step => step.SortOrder)
            .Select(step => new StepResponse(step.Title, step.Description))
            .ToListAsync(cancellationToken);
        return Ok(steps);
    }

    [HttpPost("newsletter")]
    public async Task<IActionResult> Subscribe([FromBody] NewsletterRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "An email address is required." });
        }
        var email = request.Email.Trim().ToLowerInvariant();
        if (email.Length > 256 || !email.Contains('@'))
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "A valid email address is required." });
        }
        var exists = await dbContext.NewsletterSubscriptions.AnyAsync(subscription => subscription.Email == email, cancellationToken);
        if (!exists)
        {
            dbContext.NewsletterSubscriptions.Add(new NewsletterSubscription { Email = email });
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return Ok(new NewsletterResponse("Thank you — you are subscribed to the academy newsletter."));
    }

    [HttpPost("contact")]
    [EnableRateLimiting("contact")]
    public async Task<IActionResult> Contact([FromBody] ContactRequest request, CancellationToken cancellationToken)
    {
        if (request is null
            || string.IsNullOrWhiteSpace(request.Name)
            || string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "Name, email, and message are required." });
        }
        if (!string.IsNullOrWhiteSpace(request.Website))
        {
            return Ok(new NewsletterResponse("Thank you — your message has been sent to the academy team."));
        }
        var email = request.Email.Trim();
        if (email.Length > 256 || !email.Contains('@'))
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "A valid email address is required." });
        }
        if (request.Message.Length > 5000)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = "Message cannot exceed 5000 characters." });
        }
        dbContext.ContactMessages.Add(new ContactMessage
        {
            Name = request.Name.Trim(),
            Email = email.ToLowerInvariant(),
            Subject = string.IsNullOrWhiteSpace(request.Subject) ? "General enquiry" : request.Subject.Trim(),
            Message = request.Message.Trim()
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new NewsletterResponse("Thank you — your message has been sent to the academy team."));
    }

    [HttpGet("/robots.txt")]
    public IActionResult Robots()
    {
        var baseUrl = ResolveBaseUrl();
        var body = $"User-agent: *\nAllow: /\nDisallow: /student\nDisallow: /admin\nDisallow: /instructor\nSitemap: {baseUrl}/sitemap.xml\n";
        return Content(body, "text/plain");
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap(CancellationToken cancellationToken)
    {
        var baseUrl = ResolveBaseUrl();
        var urls = new List<string> { baseUrl + "/" };
        urls.AddRange(await dbContext.Courses.AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published)
            .Select(course => $"{baseUrl}/courses/{course.Slug}")
            .ToListAsync(cancellationToken));
        urls.AddRange(await dbContext.BlogPosts.AsNoTracking()
            .Where(post => post.IsPublished)
            .Select(post => $"{baseUrl}/blog/{post.Slug}")
            .ToListAsync(cancellationToken));
        var pageSlugs = await dbContext.ContentPages.AsNoTracking()
            .Where(page => page.IsPublished && page.Slug != "home")
            .Select(page => page.Slug)
            .ToListAsync(cancellationToken);
        foreach (var slug in pageSlugs)
        {
            urls.Add(slug switch
            {
                "about" => $"{baseUrl}/about",
                "privacy" or "terms" or "refund" => $"{baseUrl}/{slug}",
                _ => $"{baseUrl}/pages/{slug}"
            });
        }
        urls.AddRange(await dbContext.InstructorProfiles.AsNoTracking()
            .Where(instructor => instructor.IsPublished &&
                instructor.Status == InstructorStatus.Active &&
                instructor.PublicationState == InstructorProfilePublicationState.Published)
            .Select(instructor => $"{baseUrl}/instructors/{instructor.Slug}")
            .ToListAsync(cancellationToken));
        urls.AddRange(new[] { "/courses", "/categories", "/departments", "/instructors", "/pricing", "/membership", "/contact", "/faq", "/blog", "/news", "/testimonials" }
            .Select(path => baseUrl + path));

        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        builder.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");
        foreach (var url in urls.Distinct())
        {
            builder.Append("<url><loc>").Append(SecurityElement.Escape(url)).Append("</loc></url>\n");
        }
        builder.Append("</urlset>\n");
        return Content(builder.ToString(), "application/xml");
    }

    private string ResolveBaseUrl()
    {
        var configured = foundationOptions.Value.ApiPublicBaseUrl;
        if (!string.IsNullOrWhiteSpace(configured)) return configured.TrimEnd('/');
        return $"{Request.Scheme}://{Request.Host}";
    }

    private static List<string> ParseList(string? json) =>
        string.IsNullOrWhiteSpace(json) ? new List<string>() : ParseSpecialties(json);

    private static List<string> ParseSpecialties(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<string>();
        try { return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? new List<string>(); }
        catch (JsonException) { return new List<string>(); }
    }

    public sealed record ContentPageSummary(string Slug, string Title, string Subtitle);
    public sealed record ContentPageResponse(string Slug, string Title, string Subtitle, string Body, string? HeroImageUrl, string? MetaTitle, string? MetaDescription);
    public sealed record HomeContentResponse(ContentPageResponse? Page);
    public sealed record BlogPostSummary(string Slug, string Title, string Excerpt, string? CoverImageUrl, string AuthorName, string Category, int ReadingMinutes, DateTimeOffset PublishedAtUtc);
    public sealed record BlogPostResponse(string Slug, string Title, string Excerpt, string Body, string? CoverImageUrl, string AuthorName, string Category, int ReadingMinutes, DateTimeOffset PublishedAtUtc, string? MetaTitle, string? MetaDescription);
    public sealed record TestimonialResponse(string StudentName, string Role, string Quote, int Rating, string? AvatarUrl);
    public sealed record MembershipPlanResponse(string Name, string Slug, string Tagline, decimal MonthlyPrice, decimal? YearlyPrice, string Currency, IReadOnlyCollection<string> Features, bool IsFeatured, string CtaLabel);
    public sealed record InstructorSummary(string Slug, string Name, string Headline, string Bio, string? AvatarUrl, string Department, IReadOnlyCollection<string> Specialties);
    public sealed record InstructorProfileResponse(
        string Slug,
        string Name,
        string Headline,
        string Bio,
        string? AvatarUrl,
        string? CoverImageUrl,
        string Department,
        IReadOnlyCollection<string> Specialties,
        IReadOnlyCollection<CatalogController.CatalogCourseSummaryResponse> Courses,
        string? ProfessionalDesignation,
        string? PrimarySpecialization,
        string? ProfessionalMission,
        string? CareerOverview,
        string? TeachingPhilosophy,
        bool IsVerified,
        DateTimeOffset? VerifiedAtUtc,
        string? EducationJson,
        string? ExperienceJson,
        IReadOnlyCollection<PublicLanguageResponse> Languages,
        IReadOnlyCollection<PublicPublicationResponse> Publications,
        IReadOnlyCollection<PublicAchievementResponse> Achievements);
    public sealed record PublicLanguageResponse(string Name, string Proficiency, bool IsTeachingLanguage, bool IsVerified);
    public sealed record PublicPublicationResponse(Guid Id, string Title, string PublicationType, string? AuthorList,
        DateTimeOffset? PublicationDateUtc, string? JournalOrPublisher, string? Doi, string? Pmid, string? ExternalUrl);
    public sealed record PublicAchievementResponse(Guid Id, string Title, string? Category,
        string? IssuingOrganization, DateTimeOffset? AchievementDateUtc, string? Description, bool IsAcademyIssued);
    public sealed record FaqResponse(string Question, string Answer, string Category);
    public sealed record StatResponse(string Label, string Value);
    public sealed record BenefitResponse(string Title, string Description, string Icon);
    public sealed record StepResponse(string Title, string Description);
    public sealed record NewsletterRequest(string Email);
    public sealed record ContactRequest(string Name, string Email, string? Subject, string Message, string? Website);
    public sealed record NewsletterResponse(string Message);
    public sealed record PagedContentResponse<T>(IReadOnlyCollection<T> Items, int Page, int PageSize, int TotalCount);
}