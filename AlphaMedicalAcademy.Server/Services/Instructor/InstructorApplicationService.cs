using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorApplicationService(ApplicationDbContext dbContext)
{
    public async Task<InstructorApplication> SubmitAsync(Guid userId, InstructorApplicationInput input, CancellationToken cancellationToken)
    {
        var existing = await dbContext.InstructorApplications
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException("You have already submitted an instructor application.");

        var application = new InstructorApplication
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = input.FirstName.Trim(),
            LastName = input.LastName.Trim(),
            Email = input.Email.Trim(),
            PhoneNumber = input.PhoneNumber?.Trim() ?? string.Empty,
            CredentialsSummary = input.CredentialsSummary.Trim(),
            EducationJson = input.EducationJson,
            ExperienceJson = input.ExperienceJson,
            CertificationsJson = input.CertificationsJson,
            SpecializationsJson = input.SpecializationsJson,
            TeachingPhilosophy = input.TeachingPhilosophy?.Trim(),
            PortfolioUrl = input.PortfolioUrl?.Trim(),
            LinkedInUrl = input.LinkedInUrl?.Trim(),
            ResearchGateUrl = input.ResearchGateUrl?.Trim(),
            GoogleScholarUrl = input.GoogleScholarUrl?.Trim(),
            Status = InstructorApplicationStatus.Pending,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.InstructorApplications.Add(application);
        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    public async Task<InstructorApplication?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
        => await dbContext.InstructorApplications
            .Include(a => a.User)
            .Include(a => a.ReviewedBy)
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);

    public async Task<InstructorApplication?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => await dbContext.InstructorApplications
            .Include(a => a.User)
            .Include(a => a.ReviewedBy)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<List<InstructorApplication>> ListAsync(InstructorApplicationListFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorApplications
            .Include(a => a.User)
            .Include(a => a.ReviewedBy)
            .AsQueryable();

        if (filter.Status.HasValue) query = query.Where(a => a.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(a => a.FirstName.Contains(filter.Search!) || a.LastName.Contains(filter.Search!) || a.Email.Contains(filter.Search!));

        return await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(InstructorApplicationListFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorApplications.AsQueryable();

        if (filter.Status.HasValue) query = query.Where(a => a.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(a => a.FirstName.Contains(filter.Search!) || a.LastName.Contains(filter.Search!) || a.Email.Contains(filter.Search!));

        return await query.CountAsync(cancellationToken);
    }

    public async Task<InstructorApplication> ReviewAsync(Guid applicationId, Guid reviewerId, InstructorApplicationReviewInput input, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found.");

        if (application.Status is InstructorApplicationStatus.Approved or InstructorApplicationStatus.Rejected)
            throw new InvalidOperationException("This application has already been reviewed.");

        application.Status = input.Approve ? InstructorApplicationStatus.Approved : InstructorApplicationStatus.Rejected;
        application.ReviewNotes = input.Notes?.Trim();
        application.ReviewedByUserId = reviewerId;
        application.ReviewedAtUtc = DateTimeOffset.UtcNow;
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;

        if (input.Approve)
        {
            var profile = await dbContext.InstructorProfiles
                .FirstOrDefaultAsync(p => p.UserId == application.UserId, cancellationToken);
            if (profile is null)
            {
                profile = new InstructorProfile
                {
                    Id = Guid.NewGuid(),
                    UserId = application.UserId!.Value,
                    Name = $"{application.FirstName} {application.LastName}",
                    Slug = GenerateSlug($"{application.FirstName} {application.LastName}", dbContext),
                    Headline = input.Headline?.Trim() ?? "Instructor",
                    Bio = input.Bio?.Trim() ?? string.Empty,
                    Department = input.Department?.Trim() ?? string.Empty,
                    SpecialtiesJson = input.SpecialtiesJson,
                    Status = InstructorStatus.Active,
                    IsPublished = true,
                    AcceptsStudents = true,
                    RevenueShareType = RevenueShareType.Percentage,
                    RevenueShareValue = 30m,
                    RevenueShareCurrency = "USD",
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                };
                dbContext.InstructorProfiles.Add(profile);
            }
            else
            {
                profile.Status = InstructorStatus.Active;
                profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    private static string GenerateSlug(string name, ApplicationDbContext dbContext)
    {
        var baseSlug = name.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace(".", "")
            .Replace("'", "")
            .Replace(",", "");
        var slug = baseSlug;
        var counter = 1;
        while (dbContext.InstructorProfiles.Any(p => p.Slug == slug))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }
        return slug;
    }
}

public sealed record InstructorApplicationInput(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string CredentialsSummary,
    string? EducationJson,
    string? ExperienceJson,
    string? CertificationsJson,
    string? SpecializationsJson,
    string? TeachingPhilosophy,
    string? PortfolioUrl,
    string? LinkedInUrl,
    string? ResearchGateUrl,
    string? GoogleScholarUrl);

public sealed record InstructorApplicationReviewInput(
    bool Approve,
    string? Notes,
    string? Headline,
    string? Bio,
    string? Department,
    string? SpecialtiesJson);

public sealed record InstructorApplicationListFilter(
    InstructorApplicationStatus? Status = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20);