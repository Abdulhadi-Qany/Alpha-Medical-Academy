using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Services.Storage;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/profile")]
[Authorize(Policy = "instructors.view")]
public sealed class InstructorProfileController(
    InstructorProfileService profiles,
    ApplicationDbContext dbContext,
    IStorageProvider storageProvider) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
if (!TryGetUserId(out var userId)) return Unauthorized();
var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
if (profile is null)
{
    var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    if (user is null) return Unauthorized();
    var name = string.IsNullOrWhiteSpace(user.PreferredDisplayName) ? $"{user.FirstName} {user.LastName}".Trim() : user.PreferredDisplayName;
    if (string.IsNullOrWhiteSpace(name)) name = user.Email ?? "Instructor";
    var newProfile = new Data.InstructorProfile
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Name = name,
        Slug = name.ToLowerInvariant().Replace(" ", "-"),
        Department = user.Department ?? string.Empty,
        Status = InstructorStatus.Active,
        IsPublished = false,
        PublicationState = InstructorProfilePublicationState.Draft,
        AcceptsStudents = true,
        RevenueShareType = RevenueShareType.Percentage,
        RevenueShareValue = 0,
        RevenueShareCurrency = "USD",
        CreatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedAtUtc = DateTimeOffset.UtcNow
    };
    dbContext.InstructorProfiles.Add(newProfile);
    await dbContext.SaveChangesAsync(cancellationToken);
    profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
}
return Ok(profile);
    }

    [HttpGet("completion")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> Completion(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var completion = await profiles.GetCompletionAsync(userId, cancellationToken);
            return Ok(completion);
        }
        catch (InvalidOperationException exception)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = exception.Message });
        }
    }

    [HttpGet("public/{slug}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPublic(string slug, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetBySlugAsync(slug, cancellationToken);
        if (profile is null) return NotFound();
        var today = DateTime.UtcNow.Date;
        var analytics = await dbContext.InstructorProfileAnalytics
            .SingleOrDefaultAsync(a => a.InstructorProfileId == profile.Id && a.DateUtc == today, cancellationToken);
        if (analytics is null)
        {
            analytics = new InstructorProfileAnalytics
            {
                Id = Guid.NewGuid(),
                InstructorProfileId = profile.Id,
                DateUtc = today
            };
            dbContext.InstructorProfileAnalytics.Add(analytics);
        }
        analytics.ProfileViews += 1;
        await dbContext.SaveChangesAsync(cancellationToken);

        var visibility = InstructorProfileVisibility.Parse(profile.PublicVisibilityJson);

        var courseIds = await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == profile.Id)
            .Select(a => a.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var courses = visibility.IsVisible("courses")
            ? await dbContext.Courses.AsNoTracking()
                .Where(course => courseIds.Contains(course.Id) && course.Status == CourseStatus.Published)
                .OrderByDescending(course => course.CreatedAtUtc)
                .Select(course => new PublicInstructorCourse(
                    course.Id,
                    course.Title,
                    course.Slug,
                    course.ShortDescription,
                    course.ThumbnailUrl,
                    course.Department.Name,
                    course.Difficulty.ToString(),
                    course.Language,
                    course.DurationMinutes,
                    course.Price,
                    course.DiscountPrice,
                    dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id),
                    dbContext.CourseReviews.Count(review => review.CourseId == course.Id) >= 3
                        ? dbContext.CourseReviews.Where(review => review.CourseId == course.Id).Average(review => (double?)review.Rating)
                        : null))
                .ToListAsync(cancellationToken)
            : new List<PublicInstructorCourse>();

        var languages = visibility.IsVisible("languages")
            ? profile.Languages
                .Where(language => language.IsPublic)
                .Select(language => new PublicInstructorLanguage(language.LanguageName, language.Proficiency, language.IsTeachingLanguage, language.IsVerified))
                .ToList()
            : new List<PublicInstructorLanguage>();
        var publications = visibility.IsVisible("publications")
            ? profile.Publications
                .Where(publication => publication.IsPublic && publication.Status == InstructorPortfolioModerationStatus.Approved)
                .Select(publication => new PublicInstructorPublication(publication.Id, publication.Title, publication.PublicationType,
                    publication.AuthorList, publication.PublicationDateUtc, publication.JournalOrPublisher, publication.Volume,
                    publication.Issue, publication.PageRange, publication.Doi, publication.Pmid, publication.Abstract, publication.ExternalUrl))
                .ToList()
            : new List<PublicInstructorPublication>();
        var achievements = visibility.IsVisible("achievements")
            ? profile.Achievements
                .Where(achievement => achievement.IsPublic && achievement.Status == InstructorPortfolioModerationStatus.Approved)
                .Select(achievement => new PublicInstructorAchievement(achievement.Id, achievement.Title, achievement.Category,
                    achievement.IssuingOrganization, achievement.AchievementDateUtc, achievement.Description, achievement.IsAcademyIssued))
                .ToList()
            : new List<PublicInstructorAchievement>();
        var teachingExperiences = visibility.IsVisible("teachingExperience")
            ? profile.TeachingExperiences
                .Where(item => item.IsPublic && item.Status == InstructorPortfolioModerationStatus.Approved)
                .OrderByDescending(item => item.StartDateUtc)
                .Select(item => new PublicInstructorTeachingExperience(item.Id, item.Institution, item.Subject, item.Position,
                    item.TeachingLevel, item.Format, item.StartDateUtc, item.EndDateUtc, item.CourseOrProgram, item.Description))
                .ToList()
            : new List<PublicInstructorTeachingExperience>();

        return Ok(new PublicInstructorProfile(
            profile.Slug,
            profile.Name,
            visibility.IsVisible("professionalTitle") ? (profile.ProfessionalDesignation ?? profile.ProfessionalTitle) : null,
            visibility.IsVisible("headline") ? profile.Headline : string.Empty,
            visibility.IsVisible("shortIntroduction") ? profile.ShortIntroduction : null,
            visibility.IsVisible("bio") ? profile.Bio : string.Empty,
            visibility.IsVisible("avatarUrl") ? profile.AvatarUrl : null,
            visibility.IsVisible("coverImageUrl") ? profile.CoverImageUrl : null,
            visibility.IsVisible("department") ? profile.Department : string.Empty,
            visibility.IsVisible("department") ? profile.PrimarySpecialization : null,
            visibility.IsVisible("professionalMission") ? profile.ProfessionalMission : null,
            visibility.IsVisible("careerOverview") ? profile.CareerOverview : null,
            visibility.IsVisible("teachingPhilosophy") ? profile.TeachingPhilosophy : null,
            profile.IsVerified,
            profile.VerifiedAtUtc,
            visibility.IsVisible("specialties") ? profile.SpecialtiesJson : null,
            visibility.IsVisible("education") ? profile.EducationJson : null,
            visibility.IsVisible("experience") ? profile.ExperienceJson : null,
            languages,
            publications.Count,
            publications,
            achievements,
            teachingExperiences,
            courses));
    }

    [HttpPut]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> Update([FromBody] InstructorProfileInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        input = input with { UserId = userId };

        try
        {
            var profile = await profiles.UpdateProfileAsync(userId, input, cancellationToken);
            return Ok(await profiles.GetByUserIdAsync(userId, cancellationToken) ?? profile);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("image")]
    [Authorize(Policy = "instructors.manage")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(IFormFile file, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (file is null || file.Length == 0) return BadRequest(new ProblemDetails { Status = 400, Title = "A profile image is required." });
        if (file.Length > 10 * 1024 * 1024) return BadRequest(new ProblemDetails { Status = 400, Title = "The profile image exceeds 10 MB." });

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };
        if (!allowed.TryGetValue(extension, out var expectedMime) ||
            !string.Equals(file.ContentType, expectedMime, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Only JPEG, PNG and WebP profile images are allowed." });

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;
        Span<byte> header = stackalloc byte[12];
        buffer.Read(header);
        var validSignature =
            (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) ||
            (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47) ||
            (header.Length >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 &&
             header[3] == 0x46 && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50);
        if (!validSignature) return BadRequest(new ProblemDetails { Status = 400, Title = "The uploaded file content is not a valid image." });

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null) return NotFound();
        var storageKey = $"public/instructor-profiles/{profile.Id:N}/{Guid.NewGuid():N}{extension}";
        buffer.Position = 0;
        var upload = await storageProvider.UploadAsync(buffer, storageKey, expectedMime, file.FileName, cancellationToken);
        profile.AvatarUrl = upload.PublicUrl;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        profile.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { profile.AvatarUrl });
    }

    [HttpDelete("image")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RemoveImage(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(profile.AvatarUrl))
        {
            var prefix = "/resources/";
            if (profile.AvatarUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                await storageProvider.DeleteAsync(profile.AvatarUrl[prefix.Length..], cancellationToken);
            }
        }
        profile.AvatarUrl = null;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("cover")]
    [Authorize(Policy = "instructors.manage")]
    [RequestSizeLimit(15 * 1024 * 1024)]
    public async Task<IActionResult> UploadCover(IFormFile file, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (file is null || file.Length == 0) return BadRequest(new ProblemDetails { Status = 400, Title = "A cover image is required." });
        if (file.Length > 15 * 1024 * 1024) return BadRequest(new ProblemDetails { Status = 400, Title = "The cover image exceeds 15 MB." });

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };
        if (!allowed.TryGetValue(extension, out var expectedMime) ||
            !string.Equals(file.ContentType, expectedMime, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Only JPEG, PNG and WebP cover images are allowed." });

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;
        Span<byte> header = stackalloc byte[12];
        buffer.Read(header);
        var validSignature =
            (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) ||
            (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47) ||
            (header.Length >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 &&
             header[3] == 0x46 && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50);
        if (!validSignature) return BadRequest(new ProblemDetails { Status = 400, Title = "The uploaded file content is not a valid image." });

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null) return NotFound();
        var storageKey = $"public/instructor-profiles/{profile.Id:N}/cover/{Guid.NewGuid():N}{extension}";
        buffer.Position = 0;
        var upload = await storageProvider.UploadAsync(buffer, storageKey, expectedMime, file.FileName, cancellationToken);
        profile.CoverImageUrl = upload.PublicUrl;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        profile.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { profile.CoverImageUrl });
    }

    [HttpDelete("cover")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RemoveCover(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(profile.CoverImageUrl))
        {
            var prefix = "/resources/";
            if (profile.CoverImageUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                await storageProvider.DeleteAsync(profile.CoverImageUrl[prefix.Length..], cancellationToken);
        }
        profile.CoverImageUrl = null;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("visibility")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> GetVisibility(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null) return NotFound();
        return Ok(new { profile.PublicVisibilityJson, profile.PublicationState, profile.IsPublished });
    }

    [HttpPut("visibility")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateVisibility([FromBody] ProfileVisibilityRequest input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var visibility = InstructorProfileVisibility.Parse(input.VisibilityJson);
        if (!visibility.IsValid)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Visibility must be a JSON object." });
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        profile.PublicVisibilityJson = input.VisibilityJson;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        profile.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { profile.PublicVisibilityJson });
    }

    [HttpPut("seo")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateSeo([FromBody] ProfileSeoRequest input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(input.CanonicalUrl) &&
            (!Uri.TryCreate(input.CanonicalUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Canonical URL must be an absolute HTTP or HTTPS URL." });
        profile.MetaTitle = input.MetaTitle?.Trim();
        profile.MetaDescription = input.MetaDescription?.Trim();
        profile.CanonicalUrl = input.CanonicalUrl?.Trim();
        profile.OpenGraphImageUrl = input.OpenGraphImageUrl?.Trim();
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { profile.MetaTitle, profile.MetaDescription, profile.CanonicalUrl, profile.OpenGraphImageUrl });
    }

    [HttpGet("analytics")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> Analytics([FromQuery] DateTime? from,
        [FromQuery] DateTime? to, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var fromDate = from ?? DateTime.UtcNow.Date.AddDays(-29);
        var toDate = to ?? DateTime.UtcNow.Date;
        var items = await dbContext.InstructorProfileAnalytics.AsNoTracking()
            .Where(a => a.InstructorProfileId == profile.Id && a.DateUtc >= fromDate && a.DateUtc <= toDate)
            .OrderBy(a => a.DateUtc).ToListAsync(cancellationToken);
        return Ok(new
        {
            profileViews = items.Sum(a => a.ProfileViews),
            courseClicks = items.Sum(a => a.CourseClicks),
            enrollmentConversions = items.Sum(a => a.EnrollmentConversions),
            daily = items.Select(a => new
            {
                date = a.DateUtc,
                a.ProfileViews,
                a.CourseClicks,
                a.EnrollmentConversions
            })
        });
    }

    [HttpPost("research")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddResearch([FromBody] InstructorResearchInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var item = new InstructorResearchInterest
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Topic = input.Topic.Trim(),
            Description = input.Description?.Trim(),
            Department = input.Department?.Trim(),
            KeywordsJson = input.KeywordsJson,
            ResearchFocus = input.ResearchFocus?.Trim(),
            CollaborationInterest = input.CollaborationInterest,
            Status = InstructorPortfolioModerationStatus.Draft,
            IsPublic = false
        };
        dbContext.InstructorResearchInterests.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPost("publications")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddPublication([FromBody] InstructorPublicationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var validationError = ValidatePublication(input);
        if (validationError is not null) return BadRequest(new ProblemDetails { Status = 400, Title = validationError });
        var item = new InstructorPublication
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id
        };
        ApplyPublication(item, input);
        dbContext.InstructorPublications.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPut("publications/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdatePublication(Guid id, [FromBody] InstructorPublicationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var item = await dbContext.InstructorPublications.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        var validationError = ValidatePublication(input);
        if (validationError is not null) return BadRequest(new ProblemDetails { Status = 400, Title = validationError });
        ApplyPublication(item, input);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    private static string? ValidatePublication(InstructorPublicationInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title)) return "Publication title is required.";
        if (string.IsNullOrWhiteSpace(input.PublicationType)) return "Publication type is required.";
        if (!string.IsNullOrWhiteSpace(input.ExternalUrl) &&
            (!Uri.TryCreate(input.ExternalUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")))
            return "A valid HTTP or HTTPS publication URL is required.";
        return null;
    }

    private static void ApplyPublication(InstructorPublication item, InstructorPublicationInput input)
    {
        item.Title = input.Title.Trim();
        item.PublicationType = input.PublicationType.Trim();
        item.AuthorList = input.AuthorList?.Trim();
        item.PublicationDateUtc = input.PublicationDateUtc;
        item.JournalOrPublisher = input.JournalOrPublisher?.Trim();
        item.Volume = input.Volume?.Trim();
        item.Issue = input.Issue?.Trim();
        item.PageRange = input.PageRange?.Trim();
        item.Doi = input.Doi?.Trim();
        item.Pmid = input.Pmid?.Trim();
        item.Abstract = input.Abstract?.Trim();
        item.ExternalUrl = input.ExternalUrl?.Trim();
        item.Status = InstructorPortfolioModerationStatus.Approved;
        item.IsPublic = true;
        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    [HttpPost("achievements")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddAchievement([FromBody] InstructorAchievementInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        if (input.IsAcademyIssued)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Academy-issued achievements can only be created by authorized administrators." });
        var item = new InstructorAchievement
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Title = input.Title.Trim(),
            Category = input.Category?.Trim(),
            IssuingOrganization = input.IssuingOrganization?.Trim(),
            AchievementDateUtc = input.AchievementDateUtc,
            Description = input.Description?.Trim(),
            SupportingDocumentUrl = null,
            IsAcademyIssued = false,
            Status = InstructorPortfolioModerationStatus.Submitted,
            IsPublic = false
        };
        dbContext.InstructorAchievements.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPost("teaching-experience")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddTeachingExperience([FromBody] InstructorTeachingExperienceInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var validationError = ValidateTeachingExperience(input);
        if (validationError is not null) return BadRequest(new ProblemDetails { Status = 400, Title = validationError });
        var item = new InstructorTeachingExperience
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id
        };
        ApplyTeachingExperience(item, input);
        dbContext.InstructorTeachingExperiences.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPut("teaching-experience/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateTeachingExperience(Guid id, [FromBody] InstructorTeachingExperienceInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var item = await dbContext.InstructorTeachingExperiences.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        var validationError = ValidateTeachingExperience(input);
        if (validationError is not null) return BadRequest(new ProblemDetails { Status = 400, Title = validationError });
        ApplyTeachingExperience(item, input);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    private static string? ValidateTeachingExperience(InstructorTeachingExperienceInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Institution)) return "Institution is required.";
        if (input.StartDateUtc.HasValue && input.EndDateUtc.HasValue && input.EndDateUtc < input.StartDateUtc)
            return "End date must be on or after the start date.";
        return null;
    }

    private static void ApplyTeachingExperience(InstructorTeachingExperience item, InstructorTeachingExperienceInput input)
    {
        item.Institution = input.Institution.Trim();
        item.Subject = input.Subject?.Trim();
        item.Position = input.Position?.Trim();
        item.TeachingLevel = input.TeachingLevel?.Trim();
        item.Format = input.Format?.Trim();
        item.StartDateUtc = input.StartDateUtc;
        item.EndDateUtc = input.EndDateUtc;
        item.CourseOrProgram = input.CourseOrProgram?.Trim();
        item.Description = input.Description?.Trim();
        item.Status = InstructorPortfolioModerationStatus.Approved;
        item.IsPublic = true;
        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    [HttpPost("languages")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddLanguage([FromBody] InstructorLanguageInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        if (await dbContext.InstructorLanguages.AnyAsync(language => language.InstructorProfileId == profile.Id &&
            language.LanguageCode == input.LanguageCode, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "This language already exists." });
        var item = new InstructorLanguage
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            LanguageCode = input.LanguageCode.Trim().ToLowerInvariant(),
            LanguageName = input.LanguageName.Trim(),
            Proficiency = input.Proficiency.Trim(),
            IsTeachingLanguage = input.IsTeachingLanguage,
            IsVerified = false,
            IsPublic = input.IsPublic
        };
        dbContext.InstructorLanguages.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPost("external-links")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddExternalLink([FromBody] InstructorExternalLinkInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        if (!Uri.TryCreate(input.Url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
            return BadRequest(new ProblemDetails { Status = 400, Title = "A valid HTTP or HTTPS URL is required." });
        var item = new InstructorExternalLink
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Category = input.Category.Trim(),
            Label = input.Label.Trim(),
            Url = uri.AbsoluteUri,
            IsPublic = input.IsPublic,
            IsEnabled = true
        };
        dbContext.InstructorExternalLinks.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpDelete("research/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteResearch(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorResearchInterests.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorResearchInterests.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("publications/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeletePublication(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorPublications.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorPublications.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("achievements/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteAchievement(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorAchievements.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id && !i.IsAcademyIssued, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorAchievements.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("teaching-experience/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteTeachingExperience(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorTeachingExperiences.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorTeachingExperiences.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("languages/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteLanguage(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorLanguages.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id && !i.IsVerified, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorLanguages.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("external-links/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteExternalLink(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorExternalLinks.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorExternalLinks.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // Education CRUD
    [HttpGet("education")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> GetEducation(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var items = await dbContext.InstructorEducations
            .Where(e => e.InstructorProfileId == profile.Id)
            .OrderBy(e => e.SortOrder)
            .ThenBy(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("education")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddEducation([FromBody] InstructorEducationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var maxSort = await dbContext.InstructorEducations.Where(e => e.InstructorProfileId == profile.Id).MaxAsync(e => (int?)e.SortOrder, cancellationToken) ?? 0;
        var item = new InstructorEducation
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Institution = input.Institution.Trim(),
            Degree = input.Degree.Trim(),
            FieldOfStudy = input.FieldOfStudy.Trim(),
            Department = input.Department?.Trim(),
            Country = input.Country?.Trim(),
            City = input.City?.Trim(),
            StartYear = input.StartYear,
            GraduationYear = input.GraduationYear,
            Description = input.Description?.Trim(),
            SupportingDocumentUrl = input.SupportingDocumentUrl?.Trim(),
            IsPublic = input.IsPublic,
            SortOrder = maxSort + 1
        };
        dbContext.InstructorEducations.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPut("education/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateEducation(Guid id, [FromBody] InstructorEducationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorEducations.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        item.Institution = input.Institution.Trim();
        item.Degree = input.Degree.Trim();
        item.FieldOfStudy = input.FieldOfStudy.Trim();
        item.Department = input.Department?.Trim();
        item.Country = input.Country?.Trim();
        item.City = input.City?.Trim();
        item.StartYear = input.StartYear;
        item.GraduationYear = input.GraduationYear;
        item.Description = input.Description?.Trim();
        item.SupportingDocumentUrl = input.SupportingDocumentUrl?.Trim();
        item.IsPublic = input.IsPublic;
        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpDelete("education/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteEducation(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorEducations.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorEducations.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // Experience CRUD
    [HttpGet("experience")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> GetExperience(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var items = await dbContext.InstructorExperiences
            .Where(e => e.InstructorProfileId == profile.Id)
            .OrderBy(e => e.SortOrder)
            .ThenByDescending(e => e.StartDate)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("experience")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddExperience([FromBody] InstructorExperienceInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var maxSort = await dbContext.InstructorExperiences.Where(e => e.InstructorProfileId == profile.Id).MaxAsync(e => (int?)e.SortOrder, cancellationToken) ?? 0;
        var item = new InstructorExperience
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Organization = input.Organization.Trim(),
            JobTitle = input.JobTitle.Trim(),
            EmploymentType = input.EmploymentType?.Trim(),
            Department = input.Department?.Trim(),
            Location = input.Location?.Trim(),
            StartDate = input.StartDate,
            EndDate = input.EndDate,
            CurrentlyWorking = input.CurrentlyWorking,
            Description = input.Description?.Trim(),
            KeyResponsibilities = input.KeyResponsibilities?.Trim(),
            Achievements = input.Achievements?.Trim(),
            SupportingDocumentUrl = input.SupportingDocumentUrl?.Trim(),
            IsPublic = input.IsPublic,
            SortOrder = maxSort + 1
        };
        dbContext.InstructorExperiences.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPut("experience/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateExperience(Guid id, [FromBody] InstructorExperienceInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorExperiences.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        item.Organization = input.Organization.Trim();
        item.JobTitle = input.JobTitle.Trim();
        item.EmploymentType = input.EmploymentType?.Trim();
        item.Department = input.Department?.Trim();
        item.Location = input.Location?.Trim();
        item.StartDate = input.StartDate;
        item.EndDate = input.EndDate;
        item.CurrentlyWorking = input.CurrentlyWorking;
        item.Description = input.Description?.Trim();
        item.KeyResponsibilities = input.KeyResponsibilities?.Trim();
        item.Achievements = input.Achievements?.Trim();
        item.SupportingDocumentUrl = input.SupportingDocumentUrl?.Trim();
        item.IsPublic = input.IsPublic;
        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpDelete("experience/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteExperience(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorExperiences.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorExperiences.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // Certification CRUD
    [HttpGet("certifications")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> GetCertifications(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var items = await dbContext.InstructorCertifications
            .Where(c => c.InstructorProfileId == profile.Id)
            .OrderBy(c => c.SortOrder)
            .ThenByDescending(c => c.IssueDate)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("certifications")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddCertification([FromBody] InstructorCertificationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(input.CredentialUrl))
        {
            if (!Uri.TryCreate(input.CredentialUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
                return BadRequest(new ProblemDetails { Status = 400, Title = "A valid HTTP or HTTPS credential URL is required." });
        }
        var maxSort = await dbContext.InstructorCertifications.Where(c => c.InstructorProfileId == profile.Id).MaxAsync(c => (int?)c.SortOrder, cancellationToken) ?? 0;
        var item = new InstructorCertification
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            Name = input.Name.Trim(),
            IssuingOrganization = input.IssuingOrganization.Trim(),
            CredentialId = input.CredentialId?.Trim(),
            IssueDate = input.IssueDate,
            ExpirationDate = input.ExpirationDate,
            CredentialUrl = input.CredentialUrl?.Trim(),
            SupportingDocumentUrl = input.SupportingDocumentUrl?.Trim(),
            Description = input.Description?.Trim(),
            IsPublic = input.IsPublic,
            SortOrder = maxSort + 1
        };
        dbContext.InstructorCertifications.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPut("certifications/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateCertification(Guid id, [FromBody] InstructorCertificationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorCertifications.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(input.CredentialUrl))
        {
            if (!Uri.TryCreate(input.CredentialUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
                return BadRequest(new ProblemDetails { Status = 400, Title = "A valid HTTP or HTTPS credential URL is required." });
        }
        item.Name = input.Name.Trim();
        item.IssuingOrganization = input.IssuingOrganization.Trim();
        item.CredentialId = input.CredentialId?.Trim();
        item.IssueDate = input.IssueDate;
        item.ExpirationDate = input.ExpirationDate;
        item.CredentialUrl = input.CredentialUrl?.Trim();
        item.SupportingDocumentUrl = input.SupportingDocumentUrl?.Trim();
        item.Description = input.Description?.Trim();
        item.IsPublic = input.IsPublic;
        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpDelete("certifications/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteCertification(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorCertifications.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorCertifications.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // Specialization CRUD
    [HttpGet("specializations")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> GetSpecializations(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var items = await dbContext.InstructorSpecializations
            .Where(s => s.InstructorProfileId == profile.Id)
            .Include(s => s.Specialization)
            .OrderByDescending(s => s.IsPrimary)
            .ThenBy(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("specializations")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AddSpecialization([FromBody] InstructorSpecializationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var spec = await dbContext.Specializations.FindAsync([input.SpecializationId], cancellationToken);
        if (spec is null || !spec.IsActive) return NotFound(new ProblemDetails { Status = 404, Title = "Specialization not found." });
        if (await dbContext.InstructorSpecializations.AnyAsync(s => s.InstructorProfileId == profile.Id && s.SpecializationId == input.SpecializationId, cancellationToken))
            return Conflict(new ProblemDetails { Status = 409, Title = "This specialization is already added." });
        if (input.IsPrimary)
        {
            var existingPrimary = await dbContext.InstructorSpecializations.FirstOrDefaultAsync(s => s.InstructorProfileId == profile.Id && s.IsPrimary, cancellationToken);
            if (existingPrimary is not null) existingPrimary.IsPrimary = false;
        }
        var item = new InstructorSpecialization
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            SpecializationId = input.SpecializationId,
            IsPrimary = input.IsPrimary,
            YearsOfExperience = input.YearsOfExperience,
            Description = input.Description?.Trim(),
            EvidenceReference = input.EvidenceReference?.Trim(),
            IsPublic = input.IsPublic
        };
        dbContext.InstructorSpecializations.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPut("specializations/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateSpecialization(Guid id, [FromBody] InstructorSpecializationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorSpecializations.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        if (input.IsPrimary && !item.IsPrimary)
        {
            var existingPrimary = await dbContext.InstructorSpecializations.FirstOrDefaultAsync(s => s.InstructorProfileId == profile.Id && s.IsPrimary && s.Id != id, cancellationToken);
            if (existingPrimary is not null) existingPrimary.IsPrimary = false;
        }
        item.IsPrimary = input.IsPrimary;
        item.YearsOfExperience = input.YearsOfExperience;
        item.Description = input.Description?.Trim();
        item.EvidenceReference = input.EvidenceReference?.Trim();
        item.IsPublic = input.IsPublic;
        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpDelete("specializations/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteSpecialization(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorSpecializations.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorSpecializations.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // Available specializations (taxonomy)
    [HttpGet("specializations/available")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> GetAvailableSpecializations([FromQuery] string? category, CancellationToken cancellationToken)
    {
        var query = dbContext.Specializations.Where(s => s.IsActive).AsQueryable();
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(s => s.Category == category);
        var items = await query.OrderBy(s => s.Category).ThenBy(s => s.SortOrder).ThenBy(s => s.Name).ToListAsync(cancellationToken);
        return Ok(items);
    }

    // Verification submissions
    [HttpGet("verification")]
    [Authorize(Policy = "instructors.view")]
    public async Task<IActionResult> GetVerifications(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var items = await dbContext.InstructorProfileVerifications
            .Where(v => v.InstructorProfileId == profile.Id)
            .OrderByDescending(v => v.SubmittedAtUtc)
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("verification")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> SubmitVerification([FromBody] InstructorProfileVerificationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return NotFound();
        var item = new InstructorProfileVerification
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            VerificationCategory = input.VerificationCategory.Trim(),
            ClaimedValue = input.ClaimedValue.Trim(),
            SupportingDocumentUrl = input.SupportingDocumentUrl?.Trim(),
            Notes = input.Notes?.Trim()
        };
        dbContext.InstructorProfileVerifications.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpPut("verification/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> UpdateVerification(Guid id, [FromBody] InstructorProfileVerificationInput input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorProfileVerifications.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        if (item.Status != InstructorPortfolioModerationStatus.Draft && item.Status != InstructorPortfolioModerationStatus.Submitted)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Cannot update verification after review has started." });
        item.VerificationCategory = input.VerificationCategory.Trim();
        item.ClaimedValue = input.ClaimedValue.Trim();
        item.SupportingDocumentUrl = input.SupportingDocumentUrl?.Trim();
        item.Notes = input.Notes?.Trim();
        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    [HttpDelete("verification/{id:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> DeleteVerification(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        var item = profile is null ? null : await dbContext.InstructorProfileVerifications.FirstOrDefaultAsync(i => i.Id == id && i.InstructorProfileId == profile.Id, cancellationToken);
        if (item is null) return NotFound();
        dbContext.InstructorProfileVerifications.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("revisions")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> GetRevisions(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var revisions = await profiles.GetRevisionsAsync(userId, cancellationToken);
        var creatorIds = revisions
            .Where(r => r.CreatedByUserId.HasValue)
            .Select(r => r.CreatedByUserId!.Value)
            .Distinct()
            .ToList();
        var creators = await dbContext.Users.AsNoTracking()
            .Where(u => creatorIds.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.PreferredDisplayName })
            .ToListAsync(cancellationToken);
        var creatorNames = creators.ToDictionary(
            u => u.Id,
            u => string.IsNullOrWhiteSpace(u.PreferredDisplayName)
                ? $"{u.FirstName} {u.LastName}".Trim()
                : u.PreferredDisplayName);
        return Ok(revisions.Select(r => new
        {
            r.Id,
            r.RevisionNumber,
            r.CreatedAtUtc,
            r.ChangeSummary,
            r.CreatedByUserId,
            CreatedByName = r.CreatedByUserId.HasValue && creatorNames.TryGetValue(r.CreatedByUserId.Value, out var creatorName)
                ? creatorName
                : null
        }));
    }

    [HttpPost("revisions/{revisionId:guid}/restore")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RestoreRevision(Guid revisionId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var profile = await profiles.RestoreRevisionAsync(userId, revisionId, cancellationToken);
            return Ok(await profiles.GetByUserIdAsync(userId, cancellationToken) ?? profile);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("submit-for-review")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> SubmitForReview(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        try
        {
            var profile = await profiles.SubmitForPublicationAsync(userId, cancellationToken);
            return Ok(await profiles.GetByUserIdAsync(userId, cancellationToken) ?? profile);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}

[ApiController]
[Route("api/v1/admin/instructors")]
[Authorize(Policy = "instructors.view")]
public sealed class AdminInstructorProfileController(InstructorProfileService profiles) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] InstructorStatus? status,
        [FromQuery] string? department,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var filter = new InstructorProfileFilter(status, department, search, page, pageSize);
        var items = await profiles.ListAsync(filter, cancellationToken);
        var total = await profiles.CountAsync(filter, cancellationToken);
        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetByIdAsync(id, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPost("{instructorProfileId:guid}/courses")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> AssignCourse(Guid instructorProfileId, [FromBody] InstructorCourseAssignmentInput input, CancellationToken cancellationToken)
    {
        var adminUserId = Guid.Parse(User.FindFirstValue("sub") ?? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier));

        try
        {
            await profiles.AssignCourseAsync(adminUserId, input, cancellationToken);
            return Ok(new { instructorProfileId, input.CourseId });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpDelete("{instructorProfileId:guid}/courses/{courseId:guid}")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RemoveCourse(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await profiles.RemoveCourseAssignmentAsync(instructorProfileId, courseId, cancellationToken);
        return Ok(new { instructorProfileId, courseId });
    }

    [HttpGet("courses/{courseId:guid}/assignments")]
    public async Task<IActionResult> GetCourseAssignments(Guid courseId, CancellationToken cancellationToken)
    {
        var assignments = await profiles.GetCourseAssignmentsAsync(courseId, cancellationToken);
        return Ok(assignments);
    }

    [HttpPost("{id:guid}/profile/approve")]
    [Authorize(Policy = "instructors.approve")]
    public async Task<IActionResult> ApproveProfile(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var reviewerId)) return Unauthorized();
        try
        {
            var profile = await profiles.ApprovePublicationAsync(id, reviewerId, cancellationToken);
            return Ok(profile);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/profile/request-correction")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> RequestProfileCorrection(Guid id, [FromBody] ProfileModerationRequest input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var reviewerId)) return Unauthorized();
        try
        {
            var profile = await profiles.RequestPublicationCorrectionAsync(id, reviewerId, input.Message, cancellationToken);
            return Ok(profile);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    [HttpPost("{id:guid}/profile/hide")]
    [Authorize(Policy = "instructors.manage")]
    public async Task<IActionResult> HideProfile(Guid id, [FromBody] ProfileModerationRequest input, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var reviewerId)) return Unauthorized();
        try
        {
            var profile = await profiles.HidePublicationAsync(id, reviewerId, input.Message, cancellationToken);
            return Ok(profile);
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new ProblemDetails { Status = 400, Title = exception.Message });
        }
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}

public sealed record ProfileModerationRequest(string Message);
public sealed record ProfileVisibilityRequest(string? VisibilityJson);
public sealed record ProfileSeoRequest(string? MetaTitle, string? MetaDescription, string? CanonicalUrl, string? OpenGraphImageUrl);
public sealed record InstructorResearchInput(string Topic, string? Description, string? Department, string? KeywordsJson, string? ResearchFocus, bool CollaborationInterest);
public sealed record InstructorPublicationInput(string Title, string PublicationType, string? AuthorList, DateTimeOffset? PublicationDateUtc,
    string? JournalOrPublisher, string? Volume, string? Issue, string? PageRange, string? Doi, string? Pmid,
    string? Abstract, string? ExternalUrl);
public sealed record InstructorAchievementInput(string Title, string? Category, string? IssuingOrganization,
    DateTimeOffset? AchievementDateUtc, string? Description, bool IsAcademyIssued);
public sealed record InstructorTeachingExperienceInput(string Institution, string? Subject, string? Position,
    string? TeachingLevel, string? Format, DateTimeOffset? StartDateUtc, DateTimeOffset? EndDateUtc,
    string? CourseOrProgram, string? Description);
public sealed record InstructorLanguageInput(string LanguageCode, string LanguageName, string Proficiency,
    bool IsTeachingLanguage, bool IsPublic);
public sealed record InstructorExternalLinkInput(string Category, string Label, string Url, bool IsPublic);
public sealed record PublicInstructorLanguage(string Name, string Proficiency, bool IsTeachingLanguage, bool IsVerified);
public sealed record PublicInstructorPublication(Guid Id, string Title, string PublicationType, string? AuthorList,
    DateTimeOffset? PublicationDateUtc, string? JournalOrPublisher, string? Volume, string? Issue, string? PageRange,
    string? Doi, string? Pmid, string? Abstract, string? ExternalUrl);
public sealed record PublicInstructorAchievement(Guid Id, string Title, string? Category, string? IssuingOrganization,
    DateTimeOffset? AchievementDateUtc, string? Description, bool IsAcademyIssued);
public sealed record PublicInstructorTeachingExperience(Guid Id, string Institution, string? Subject, string? Position,
    string? TeachingLevel, string? Format, DateTimeOffset? StartDateUtc, DateTimeOffset? EndDateUtc,
    string? CourseOrProgram, string? Description);
public sealed record PublicInstructorCourse(Guid Id, string Title, string Slug, string? ShortDescription,
    string? ThumbnailUrl, string Department, string Difficulty, string Language, int DurationMinutes, decimal Price,
    decimal? DiscountPrice, int EnrollmentCount, double? AverageRating);
public sealed record PublicInstructorProfile(
    string Slug,
    string Name,
    string? ProfessionalDesignation,
    string Headline,
    string? ShortIntroduction,
    string Bio,
    string? AvatarUrl,
    string? CoverImageUrl,
    string Department,
    string? PrimarySpecialization,
    string? ProfessionalMission,
    string? CareerOverview,
    string? TeachingPhilosophy,
    bool IsVerified,
    DateTimeOffset? VerifiedAtUtc,
    string? SpecialtiesJson,
    string? EducationJson,
    string? ExperienceJson,
    IReadOnlyCollection<PublicInstructorLanguage> Languages,
    int PublicationCount,
    IReadOnlyCollection<PublicInstructorPublication> Publications,
    IReadOnlyCollection<PublicInstructorAchievement> Achievements,
    IReadOnlyCollection<PublicInstructorTeachingExperience> TeachingExperiences,
    IReadOnlyCollection<PublicInstructorCourse> Courses);

public sealed record InstructorEducationInput(
    string Institution,
    string Degree,
    string FieldOfStudy,
    string? Department,
    string? Country,
    string? City,
    int? StartYear,
    int? GraduationYear,
    string? Description,
    string? SupportingDocumentUrl,
    bool IsPublic);

public sealed record InstructorExperienceInput(
    string Organization,
    string JobTitle,
    string? EmploymentType,
    string? Department,
    string? Location,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    bool CurrentlyWorking,
    string? Description,
    string? KeyResponsibilities,
    string? Achievements,
    string? SupportingDocumentUrl,
    bool IsPublic);

public sealed record InstructorCertificationInput(
    string Name,
    string IssuingOrganization,
    string? CredentialId,
    DateTimeOffset? IssueDate,
    DateTimeOffset? ExpirationDate,
    string? CredentialUrl,
    string? SupportingDocumentUrl,
    string? Description,
    bool IsPublic);

public sealed record InstructorSpecializationInput(
    Guid SpecializationId,
    bool IsPrimary,
    int? YearsOfExperience,
    string? Description,
    string? EvidenceReference,
    bool IsPublic);

public sealed record InstructorProfileVerificationInput(
    string VerificationCategory,
    string ClaimedValue,
    string? SupportingDocumentUrl,
    string? Notes);