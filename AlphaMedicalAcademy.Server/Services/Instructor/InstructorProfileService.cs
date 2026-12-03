using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorProfileService(ApplicationDbContext dbContext)
{
    public async Task<InstructorProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
        => await dbContext.InstructorProfiles
            .Include(p => p.User)
            .Include(p => p.CourseAssignments)
                .ThenInclude(a => a.Course)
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
            .FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);

    public async Task<InstructorProfile> UpdateProfileAsync(Guid instructorProfileId, InstructorProfileInput input, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles
            .FirstOrDefaultAsync(p => p.Id == instructorProfileId, cancellationToken)
            ?? throw new InvalidOperationException("Instructor profile not found.");

        if (profile.UserId != input.UserId)
            throw new InvalidOperationException("You can only update your own profile.");

        profile.Name = input.Name.Trim();
        profile.Headline = input.Headline?.Trim() ?? string.Empty;
        profile.Bio = input.Bio?.Trim() ?? string.Empty;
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
        profile.Status = input.Status;
        profile.IsPublished = input.IsPublished;
        profile.AcceptsStudents = input.AcceptsStudents;
        profile.RevenueShareType = input.RevenueShareType;
        profile.RevenueShareValue = input.RevenueShareValue;
        profile.RevenueShareCurrency = input.RevenueShareCurrency ?? "USD";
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
            IsPublished = input.IsPublished,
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
            .Replace(" ", "-")
            .Replace(".", "")
            .Replace("'", "")
            .Replace(",", "");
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
    string? AvatarUrl,
    string? Department,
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