using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.RegularExpressions;
using AlphaMedicalAcademy.Server.Services.Storage;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorProfileService(ApplicationDbContext dbContext)
{
    public async Task<InstructorProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
        => await dbContext.InstructorProfiles
            .Include(p => p.User)
            .Include(p => p.CourseAssignments)
                .ThenInclude(a => a.Course)
            .Include(p => p.ResearchInterests)
            .Include(p => p.Publications)
            .Include(p => p.Achievements)
            .Include(p => p.TeachingExperiences)
            .Include(p => p.Languages)
            .Include(p => p.ExternalLinks)
            .Include(p => p.Revisions)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public async Task<InstructorProfile?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => await dbContext.InstructorProfiles
            .Include(p => p.User)
            .Include(p => p.CourseAssignments)
                .ThenInclude(a => a.Course)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<InstructorProfile?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        => await dbContext.InstructorProfiles
            .Include(p => p.User)
            .Include(p => p.CourseAssignments)
                .ThenInclude(a => a.Course)
            .Include(p => p.ResearchInterests)
            .Include(p => p.Publications)
            .Include(p => p.Achievements)
            .Include(p => p.TeachingExperiences)
            .Include(p => p.Languages)
            .Include(p => p.ExternalLinks)
            .FirstOrDefaultAsync(p => p.Slug == slug &&
                p.Status == InstructorStatus.Active &&
                p.PublicationState == InstructorProfilePublicationState.Published &&
                p.IsPublished, cancellationToken);

    public async Task<InstructorProfile> UpdateProfileAsync(Guid instructorProfileId, InstructorProfileInput input, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(p => p.UserId == instructorProfileId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");
        if (profile.Status == InstructorStatus.Suspended)
            throw new InvalidOperationException("A suspended instructor profile cannot be edited.");

        profile.Name = input.Name.Trim();
        profile.Headline = input.Headline?.Trim() ?? string.Empty;
        profile.Bio = HtmlSanitizerService.SanitizeForPreview(input.Bio?.Trim() ?? string.Empty);
        profile.BioFa = HtmlSanitizerService.SanitizeForPreview(input.BioFa?.Trim() ?? string.Empty);
        profile.BioPs = HtmlSanitizerService.SanitizeForPreview(input.BioPs?.Trim() ?? string.Empty);
        profile.ShortIntroduction = input.ShortIntroduction?.Trim();
        profile.ShortIntroductionFa = input.ShortIntroductionFa?.Trim();
        profile.ShortIntroductionPs = input.ShortIntroductionPs?.Trim();
        profile.ProfessionalTitle = input.ProfessionalTitle?.Trim();
        profile.CurrentAcademicPosition = input.CurrentAcademicPosition?.Trim();
        profile.ProfessionalDesignation = input.ProfessionalDesignation?.Trim();
        profile.PrimarySpecialization = input.PrimarySpecialization?.Trim();
        profile.SecondarySpecializationsJson = input.SecondarySpecializationsJson;
        profile.CurrentInstitution = input.CurrentInstitution?.Trim();
        profile.ProfessionalMission = HtmlSanitizerService.SanitizeForPreview(input.ProfessionalMission?.Trim() ?? string.Empty);
        profile.CareerOverview = HtmlSanitizerService.SanitizeForPreview(input.CareerOverview?.Trim() ?? string.Empty);
        profile.ClinicalInterestsJson = input.ClinicalInterestsJson;
        profile.AcademicInterestsJson = input.AcademicInterestsJson;
        profile.ResearchInterestsJson = input.ResearchInterestsJson;
        profile.YearsOfExperience = input.YearsOfExperience;
        profile.CountryOfPractice = input.CountryOfPractice?.Trim();
        profile.AvatarUrl = input.AvatarUrl?.Trim();
        profile.Department = input.Department?.Trim() ?? string.Empty;
        profile.SpecialtiesJson = input.SpecialtiesJson;
        profile.EducationJson = input.EducationJson;
        profile.ExperienceJson = input.ExperienceJson;
        profile.CertificationsJson = input.CertificationsJson;
        profile.TeachingPhilosophy = input.TeachingPhilosophy?.Trim();
        profile.PortfolioUrl = input.PortfolioUrl?.Trim();
        profile.LinkedInUrl = input.LinkedInUrl?.Trim();
        profile.ResearchGateUrl = input.ResearchGateUrl?.Trim();
        profile.GoogleScholarUrl = input.GoogleScholarUrl?.Trim();
        profile.WebsiteUrl = input.WebsiteUrl?.Trim();
        profile.LanguagesJson = input.LanguagesJson;
        profile.OfficeHoursJson = input.OfficeHoursJson;
        profile.AcceptsStudents = input.AcceptsStudents;
        profile.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var revisionNumber = await dbContext.InstructorProfileRevisions
            .Where(revision => revision.InstructorProfileId == profile.Id)
            .Select(revision => (int?)revision.RevisionNumber)
            .MaxAsync(cancellationToken) ?? 0;
        dbContext.InstructorProfileRevisions.Add(new InstructorProfileRevision
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            RevisionNumber = revisionNumber + 1,
            SnapshotJson = JsonSerializer.Serialize(new
            {
                profile.Name,
                profile.Headline,
                profile.Bio,
                profile.BioFa,
                profile.BioPs,
                profile.ShortIntroduction,
                profile.ShortIntroductionFa,
                profile.ShortIntroductionPs,
                profile.ProfessionalTitle,
                profile.CurrentAcademicPosition,
                profile.ProfessionalDesignation,
                profile.PrimarySpecialization,
                profile.SecondarySpecializationsJson,
                profile.CurrentInstitution,
                profile.ProfessionalMission,
                profile.CareerOverview,
                profile.ClinicalInterestsJson,
                profile.AcademicInterestsJson,
                profile.ResearchInterestsJson,
                profile.YearsOfExperience,
                profile.CountryOfPractice,
                profile.AvatarUrl,
                profile.Department,
                profile.SpecialtiesJson,
                profile.EducationJson,
                profile.ExperienceJson,
                profile.CertificationsJson,
                profile.TeachingPhilosophy,
                profile.PortfolioUrl,
                profile.LinkedInUrl,
                profile.ResearchGateUrl,
                profile.GoogleScholarUrl,
                profile.WebsiteUrl,
                profile.LanguagesJson,
                profile.OfficeHoursJson,
                profile.AcceptsStudents,
                profile.UpdatedAtUtc
            }),
            ChangeSummary = "Instructor updated professional profile.",
            CreatedByUserId = profile.UserId,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    public async Task<IReadOnlyList<InstructorProfileRevision>> GetRevisionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return Array.Empty<InstructorProfileRevision>();
        return await dbContext.InstructorProfileRevisions.AsNoTracking()
            .Where(r => r.InstructorProfileId == profile.Id)
            .OrderByDescending(r => r.RevisionNumber)
            .ToListAsync(cancellationToken);
    }

    public async Task<InstructorProfile> RestoreRevisionAsync(Guid userId, Guid revisionId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");
        var revision = await dbContext.InstructorProfileRevisions.FirstOrDefaultAsync(r => r.Id == revisionId && r.InstructorProfileId == profile.Id, cancellationToken)
            ?? throw new InvalidOperationException("Revision not found.");

        using var document = JsonDocument.Parse(revision.SnapshotJson);
        var root = document.RootElement;
        void SetString(string propertyName, Action<string?> setter)
        {
            if (root.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String)
                setter(value.GetString());
        }
        void SetBool(string propertyName, Action<bool> setter)
        {
            if (root.TryGetProperty(propertyName, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                setter(value.GetBoolean());
        }

        SetString("Name", v => { if (v is not null) profile.Name = v; });
        SetString("Headline", v => profile.Headline = v ?? string.Empty);
        SetString("Bio", v => profile.Bio = v ?? string.Empty);
        SetString("BioFa", v => profile.BioFa = v ?? string.Empty);
        SetString("BioPs", v => profile.BioPs = v ?? string.Empty);
        SetString("ShortIntroduction", v => profile.ShortIntroduction = v);
        SetString("ShortIntroductionFa", v => profile.ShortIntroductionFa = v);
        SetString("ShortIntroductionPs", v => profile.ShortIntroductionPs = v);
        SetString("ProfessionalTitle", v => profile.ProfessionalTitle = v);
        SetString("CurrentAcademicPosition", v => profile.CurrentAcademicPosition = v);
        SetString("ProfessionalDesignation", v => profile.ProfessionalDesignation = v);
        SetString("PrimarySpecialization", v => profile.PrimarySpecialization = v);
        SetString("SecondarySpecializationsJson", v => profile.SecondarySpecializationsJson = v);
        SetString("CurrentInstitution", v => profile.CurrentInstitution = v);
        SetString("ProfessionalMission", v => profile.ProfessionalMission = v ?? string.Empty);
        SetString("CareerOverview", v => profile.CareerOverview = v ?? string.Empty);
        SetString("ClinicalInterestsJson", v => profile.ClinicalInterestsJson = v);
        SetString("AcademicInterestsJson", v => profile.AcademicInterestsJson = v);
        SetString("ResearchInterestsJson", v => profile.ResearchInterestsJson = v);
        if (root.TryGetProperty("YearsOfExperience", out var years) && years.ValueKind == JsonValueKind.Number)
            profile.YearsOfExperience = years.GetInt32();
        SetString("CountryOfPractice", v => profile.CountryOfPractice = v);
        SetString("AvatarUrl", v => profile.AvatarUrl = v);
        SetString("Department", v => profile.Department = v ?? string.Empty);
        SetString("SpecialtiesJson", v => profile.SpecialtiesJson = v);
        SetString("EducationJson", v => profile.EducationJson = v);
        SetString("ExperienceJson", v => profile.ExperienceJson = v);
        SetString("CertificationsJson", v => profile.CertificationsJson = v);
        SetString("TeachingPhilosophy", v => profile.TeachingPhilosophy = v);
        SetString("PortfolioUrl", v => profile.PortfolioUrl = v);
        SetString("LinkedInUrl", v => profile.LinkedInUrl = v);
        SetString("ResearchGateUrl", v => profile.ResearchGateUrl = v);
        SetString("GoogleScholarUrl", v => profile.GoogleScholarUrl = v);
        SetString("WebsiteUrl", v => profile.WebsiteUrl = v);
        SetString("LanguagesJson", v => profile.LanguagesJson = v);
        SetString("OfficeHoursJson", v => profile.OfficeHoursJson = v);
        SetBool("AcceptsStudents", v => profile.AcceptsStudents = v);

        profile.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;

        var revisionNumber = await dbContext.InstructorProfileRevisions
            .Where(r => r.InstructorProfileId == profile.Id)
            .Select(r => (int?)r.RevisionNumber)
            .MaxAsync(cancellationToken) ?? 0;
        dbContext.InstructorProfileRevisions.Add(new InstructorProfileRevision
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = profile.Id,
            RevisionNumber = revisionNumber + 1,
            SnapshotJson = revision.SnapshotJson,
            ChangeSummary = $"Restored revision {revision.RevisionNumber}.",
            CreatedByUserId = profile.UserId,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    private static bool HasJsonContent(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in root.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString())) return true;
                    if (item.ValueKind == JsonValueKind.Object && item.EnumerateObject().Any(property =>
                        property.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(property.Value.GetString()))) return true;
                    if (item.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False) return true;
                }
                return false;
            }
            if (root.ValueKind == JsonValueKind.String) return !string.IsNullOrWhiteSpace(root.GetString());
            if (root.ValueKind == JsonValueKind.Object)
                return root.EnumerateObject().Any(property =>
                    property.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(property.Value.GetString()));
            return true;
        }
        catch (JsonException)
        {
            return true;
        }
    }

    public async Task<InstructorProfileCompletion> GetCompletionAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles
            .Include(p => p.ResearchInterests)
            .Include(p => p.Publications)
            .Include(p => p.Achievements)
            .Include(p => p.TeachingExperiences)
            .Include(p => p.Languages)
            .Include(p => p.ExternalLinks)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");

        var hasLinks = !string.IsNullOrWhiteSpace(profile.PortfolioUrl) ||
            !string.IsNullOrWhiteSpace(profile.LinkedInUrl) ||
            !string.IsNullOrWhiteSpace(profile.ResearchGateUrl) ||
            !string.IsNullOrWhiteSpace(profile.GoogleScholarUrl) ||
            !string.IsNullOrWhiteSpace(profile.WebsiteUrl);
        var checks = new[]
        {
            new CompletionCheck("Profile image", !string.IsNullOrWhiteSpace(profile.AvatarUrl)),
            new CompletionCheck("Professional identity", !string.IsNullOrWhiteSpace(profile.Name) && !string.IsNullOrWhiteSpace(profile.Headline)),
            new CompletionCheck("Biography", !string.IsNullOrWhiteSpace(profile.Bio)),
            new CompletionCheck("Academic qualifications", HasJsonContent(profile.EducationJson)),
            new CompletionCheck("Professional experience", HasJsonContent(profile.ExperienceJson)),
            new CompletionCheck("Specializations", HasJsonContent(profile.SpecialtiesJson) || HasJsonContent(profile.SecondarySpecializationsJson) || !string.IsNullOrWhiteSpace(profile.PrimarySpecialization)),
            new CompletionCheck("Teaching experience", profile.TeachingExperiences.Count > 0),
            new CompletionCheck("Research interests", HasJsonContent(profile.ResearchInterestsJson) || profile.ResearchInterests.Count > 0),
            new CompletionCheck("Publications", profile.Publications.Count > 0),
            new CompletionCheck("Languages", HasJsonContent(profile.LanguagesJson) || profile.Languages.Count > 0),
            new CompletionCheck("Professional links", hasLinks || profile.ExternalLinks.Count > 0)
        };
        var percentage = checks.Length == 0 ? 0 : (int)Math.Round(checks.Count(check => check.Complete) * 100d / checks.Length);
        var missing = checks.Where(check => !check.Complete).Select(check => check.Name).ToArray();
        return new InstructorProfileCompletion(
            percentage,
            profile.PublicationState.ToString(),
            profile.IsVerified,
            profile.VerificationNotes,
            missing,
            checks);
    }

    public async Task<InstructorProfile> SubmitForPublicationAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");
        if (profile.Status == InstructorStatus.Suspended)
            throw new InvalidOperationException("A suspended instructor profile cannot be published.");
        if (string.IsNullOrWhiteSpace(profile.Name) || string.IsNullOrWhiteSpace(profile.Bio) ||
            string.IsNullOrWhiteSpace(profile.Department) || string.IsNullOrWhiteSpace(profile.Headline))
            throw new InvalidOperationException("Name, headline, department and biography are required before publication review.");

        profile.PublicationState = InstructorProfilePublicationState.PendingReview;
        profile.IsPublished = false;
        profile.SubmittedForReviewAtUtc = DateTimeOffset.UtcNow;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        profile.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    public async Task<InstructorProfile> ApprovePublicationAsync(Guid profileId, Guid reviewerId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");
        if (profile.Status == InstructorStatus.Suspended)
            throw new InvalidOperationException("A suspended instructor profile cannot be approved.");

        profile.PublicationState = InstructorProfilePublicationState.Published;
        profile.IsPublished = true;
        profile.IsVerified = true;
        profile.VerifiedByUserId = reviewerId;
        profile.VerifiedAtUtc = DateTimeOffset.UtcNow;
        profile.VerificationNotes = null;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        profile.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    public async Task<InstructorProfile> RequestPublicationCorrectionAsync(Guid profileId, Guid reviewerId, string message, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");
        if (string.IsNullOrWhiteSpace(message))
            throw new InvalidOperationException("A correction request is required.");
        profile.PublicationState = InstructorProfilePublicationState.PendingReview;
        profile.IsPublished = false;
        profile.VerificationNotes = message.Trim();
        profile.VerifiedByUserId = reviewerId;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    public async Task<InstructorProfile> HidePublicationAsync(Guid profileId, Guid reviewerId, string reason, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.Id == profileId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("A hide reason is required.");
        profile.PublicationState = InstructorProfilePublicationState.Hidden;
        profile.IsPublished = false;
        profile.VerificationNotes = reason.Trim();
        profile.VerifiedByUserId = reviewerId;
        profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    public async Task<InstructorProfile> CreateProfileAsync(Guid userId, InstructorProfileInput input, CancellationToken cancellationToken)
    {
        var existing = await dbContext.InstructorProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException("An instructor profile already exists for this user.");

        var profile = new InstructorProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = input.Name.Trim(),
            Slug = await GenerateUniqueSlug(input.Name, cancellationToken),
            Headline = input.Headline?.Trim() ?? string.Empty,
            Bio = input.Bio?.Trim() ?? string.Empty,
            AvatarUrl = input.AvatarUrl?.Trim(),
            Department = input.Department?.Trim() ?? string.Empty,
            SpecialtiesJson = input.SpecialtiesJson,
            EducationJson = input.EducationJson,
            ExperienceJson = input.ExperienceJson,
            CertificationsJson = input.CertificationsJson,
            TeachingPhilosophy = input.TeachingPhilosophy?.Trim(),
            PortfolioUrl = input.PortfolioUrl?.Trim(),
            LinkedInUrl = input.LinkedInUrl?.Trim(),
            ResearchGateUrl = input.ResearchGateUrl?.Trim(),
            GoogleScholarUrl = input.GoogleScholarUrl?.Trim(),
            WebsiteUrl = input.WebsiteUrl?.Trim(),
            LanguagesJson = input.LanguagesJson,
            OfficeHoursJson = input.OfficeHoursJson,
            Status = input.Status,
            IsPublished = false,
            PublicationState = InstructorProfilePublicationState.Draft,
            AcceptsStudents = input.AcceptsStudents,
            RevenueShareType = input.RevenueShareType,
            RevenueShareValue = input.RevenueShareValue,
            RevenueShareCurrency = input.RevenueShareCurrency ?? "USD",
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.InstructorProfiles.Add(profile);
        await dbContext.SaveChangesAsync(cancellationToken);
        return profile;
    }

    public async Task<List<InstructorProfile>> ListAsync(InstructorProfileFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorProfiles
            .Include(p => p.User)
            .AsQueryable();

        if (filter.Status.HasValue) query = query.Where(p => p.Status == filter.Status.Value);
        if (filter.Department is not null) query = query.Where(p => p.Department == filter.Department);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(p => p.Name.Contains(filter.Search!) || p.Headline.Contains(filter.Search!) || p.Department.Contains(filter.Search!));

        return await query
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Name)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(InstructorProfileFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorProfiles.AsQueryable();

        if (filter.Status.HasValue) query = query.Where(p => p.Status == filter.Status.Value);
        if (filter.Department is not null) query = query.Where(p => p.Department == filter.Department);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(p => p.Name.Contains(filter.Search!) || p.Headline.Contains(filter.Search!) || p.Department.Contains(filter.Search!));

        return await query.CountAsync(cancellationToken);
    }

    public async Task<List<InstructorCourseAssignmentDto>> GetCourseAssignmentsAsync(Guid courseId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments
            .Include(a => a.InstructorProfile)
                .ThenInclude(p => p.User)
            .Where(a => a.CourseId == courseId)
            .Select(a => new InstructorCourseAssignmentDto(
                a.Id,
                a.InstructorProfileId,
                a.InstructorProfile!.Name,
                a.InstructorProfile.User != null ? a.InstructorProfile.User.Email : string.Empty,
                a.CourseId,
                a.Role,
                a.CanManageContent,
                a.CanManageStudents,
                a.CanGrade,
                a.CanViewAnalytics,
                a.AssignedAtUtc,
                a.AssignedByUserId))
            .ToListAsync(cancellationToken);
    }

    public async Task AssignCourseAsync(Guid adminUserId, InstructorCourseAssignmentInput input, CancellationToken cancellationToken)
    {
        var instructorProfile = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(p => p.Id == input.InstructorProfileId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");

        var course = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == input.CourseId, cancellationToken)
            ?? throw new InvalidOperationException("Course not found.");

        var existing = await dbContext.InstructorCourseAssignments
            .FirstOrDefaultAsync(a => a.InstructorProfileId == input.InstructorProfileId && a.CourseId == input.CourseId, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException("This instructor is already assigned to this course.");

        var assignment = new InstructorCourseAssignment
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = input.InstructorProfileId,
            CourseId = input.CourseId,
            Role = input.Role,
            CanManageContent = input.CanManageContent,
            CanManageStudents = input.CanManageStudents,
            CanGrade = input.CanGrade,
            CanViewAnalytics = input.CanViewAnalytics,
            AssignedAtUtc = DateTimeOffset.UtcNow,
            AssignedByUserId = adminUserId
        };

        dbContext.InstructorCourseAssignments.Add(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveCourseAssignmentAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.InstructorCourseAssignments
            .FirstOrDefaultAsync(a => a.InstructorProfileId == instructorProfileId && a.CourseId == courseId, cancellationToken);
        if (assignment is not null)
        {
            dbContext.InstructorCourseAssignments.Remove(assignment);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<string> GenerateUniqueSlug(string name, CancellationToken cancellationToken)
    {
        var baseSlug = name.ToLowerInvariant()
            .Normalize(System.Text.NormalizationForm.FormD);
        baseSlug = Regex.Replace(baseSlug, @"[^a-z0-9\s-]", "");
        baseSlug = Regex.Replace(baseSlug, @"[\s-]+", "-").Trim('-');
        if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "instructor";
        if (baseSlug is "admin" or "login" or "register" or "courses" or "instructors" or "student")
            baseSlug = $"instructor-{baseSlug}";
        var slug = baseSlug;
        var counter = 1;
        while (await dbContext.InstructorProfiles.AnyAsync(p => p.Slug == slug, cancellationToken))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }
        return slug;
    }
}

public sealed record InstructorProfileInput(
    Guid UserId,
    string Name,
    string? Headline,
    string? Bio,
    string? ShortIntroduction,
    string? ShortIntroductionFa,
    string? ShortIntroductionPs,
    string? BioFa,
    string? BioPs,
    string? AvatarUrl,
    string? Department,
    string? ProfessionalTitle,
    string? CurrentAcademicPosition,
    string? ProfessionalDesignation,
    string? PrimarySpecialization,
    string? SecondarySpecializationsJson,
    string? CurrentInstitution,
    string? ProfessionalMission,
    string? CareerOverview,
    string? ClinicalInterestsJson,
    string? AcademicInterestsJson,
    string? ResearchInterestsJson,
    int? YearsOfExperience,
    string? CountryOfPractice,
    string? SpecialtiesJson,
    string? EducationJson,
    string? ExperienceJson,
    string? CertificationsJson,
    string? TeachingPhilosophy,
    string? PortfolioUrl,
    string? LinkedInUrl,
    string? ResearchGateUrl,
    string? GoogleScholarUrl,
    string? WebsiteUrl,
    string? LanguagesJson,
    string? OfficeHoursJson,
    InstructorStatus Status,
    bool IsPublished,
    bool AcceptsStudents,
    RevenueShareType RevenueShareType,
    decimal RevenueShareValue,
    string? RevenueShareCurrency);

public sealed record InstructorProfileFilter(
    InstructorStatus? Status = null,
    string? Department = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20);

public sealed record InstructorCourseAssignmentInput(
    Guid InstructorProfileId,
    Guid CourseId,
    string Role,
    bool CanManageContent,
    bool CanManageStudents,
    bool CanGrade,
    bool CanViewAnalytics);

public sealed record InstructorCourseAssignmentDto(
    Guid Id,
    Guid InstructorProfileId,
    string InstructorName,
    string InstructorEmail,
    Guid CourseId,
    string Role,
    bool CanManageContent,
    bool CanManageStudents,
    bool CanGrade,
    bool CanViewAnalytics,
    DateTimeOffset AssignedAtUtc,
    Guid? AssignedByUserId);

public sealed record CompletionCheck(string Name, bool Complete);

public sealed record InstructorProfileCompletion(
    int Percentage,
    string PublicationState,
    bool IsVerified,
    string? VerificationNotes,
    IReadOnlyCollection<string> Missing,
    IReadOnlyCollection<CompletionCheck> Checks);