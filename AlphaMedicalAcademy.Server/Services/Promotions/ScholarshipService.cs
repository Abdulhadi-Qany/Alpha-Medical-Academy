using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Promotions;

public sealed record ScholarshipApplicationInput(string Statement, string? SupportingDocumentsJson, string? EligibilityAnswersJson);

public sealed class ScholarshipService(ApplicationDbContext dbContext)
{
    public async Task<IReadOnlyList<Scholarship>> ListOpenAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return await dbContext.Scholarships.AsNoTracking()
            .Include(s => s.Courses)
            .Where(s => s.Status == ScholarshipStatus.Active && s.ApplicationOpen
                && s.StartsAtUtc <= now && s.EndsAtUtc >= now)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScholarshipApplication>> GetForStudentAsync(Guid studentId, CancellationToken cancellationToken)
        => await dbContext.ScholarshipApplications.AsNoTracking()
            .Include(a => a.Scholarship)
            .Where(a => a.StudentUserId == studentId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<ScholarshipApplication> ApplyAsync(Guid studentId, Guid scholarshipId, ScholarshipApplicationInput input, CancellationToken cancellationToken)
    {
        var scholarship = await dbContext.Scholarships
            .FirstOrDefaultAsync(s => s.Id == scholarshipId, cancellationToken)
            ?? throw new InvalidOperationException("Scholarship not found.");

        var now = DateTimeOffset.UtcNow;
        if (scholarship.Status != ScholarshipStatus.Active || !scholarship.ApplicationOpen)
            throw new InvalidOperationException("Applications for this scholarship are closed.");
        if (now < scholarship.StartsAtUtc || now > scholarship.EndsAtUtc)
            throw new InvalidOperationException("This scholarship is not accepting applications at this time.");

        var existing = await dbContext.ScholarshipApplications.AnyAsync(
            a => a.ScholarshipId == scholarshipId && a.StudentUserId == studentId
                && (a.Status == ScholarshipApplicationStatus.Submitted || a.Status == ScholarshipApplicationStatus.UnderReview
                    || a.Status == ScholarshipApplicationStatus.Approved),
            cancellationToken);
        if (existing) throw new InvalidOperationException("You already have an application for this scholarship.");

        var application = new ScholarshipApplication
        {
            Id = Guid.NewGuid(),
            ScholarshipId = scholarshipId,
            StudentUserId = studentId,
            Status = ScholarshipApplicationStatus.Submitted,
            Statement = input.Statement?.Trim() ?? string.Empty,
            SupportingDocumentsJson = string.IsNullOrWhiteSpace(input.SupportingDocumentsJson) ? "[]" : input.SupportingDocumentsJson,
            EligibilityAnswersJson = string.IsNullOrWhiteSpace(input.EligibilityAnswersJson) ? "{}" : input.EligibilityAnswersJson,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        dbContext.ScholarshipApplications.Add(application);
        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    public async Task WithdrawAsync(Guid studentId, Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await dbContext.ScholarshipApplications
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.StudentUserId == studentId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found.");
        if (application.Status is ScholarshipApplicationStatus.Approved or ScholarshipApplicationStatus.Rejected or ScholarshipApplicationStatus.Withdrawn)
            throw new InvalidOperationException("This application can no longer be withdrawn.");

        application.Status = ScholarshipApplicationStatus.Withdrawn;
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScholarshipApplication>> ListApplicationsAsync(ScholarshipApplicationStatus? status, CancellationToken cancellationToken)
    {
        var query = dbContext.ScholarshipApplications.AsNoTracking()
            .Include(a => a.Scholarship)
            .Include(a => a.Student)
            .AsQueryable();
        if (status is { } value) query = query.Where(a => a.Status == value);
        return await query.OrderByDescending(a => a.CreatedAtUtc).ToListAsync(cancellationToken);
    }

    public async Task<ScholarshipApplication> ReviewAsync(
        Guid reviewerId, Guid applicationId, bool approve, string? notes, decimal? awardedPercent, CancellationToken cancellationToken)
    {
        var application = await dbContext.ScholarshipApplications
            .Include(a => a.Scholarship).ThenInclude(s => s.Courses)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found.");

        if (application.Status is not (ScholarshipApplicationStatus.Submitted or ScholarshipApplicationStatus.UnderReview))
            throw new InvalidOperationException("This application has already been reviewed.");

        var now = DateTimeOffset.UtcNow;
        application.ReviewedByUserId = reviewerId;
        application.ReviewedAtUtc = now;
        application.DecisionNotes = notes?.Trim();
        application.UpdatedAtUtc = now;

        if (!approve)
        {
            application.Status = ScholarshipApplicationStatus.Rejected;
            await dbContext.SaveChangesAsync(cancellationToken);
            return application;
        }

        var coverage = Math.Clamp(awardedPercent ?? application.Scholarship.CoveragePercent, 0m, 100m);
        application.Status = ScholarshipApplicationStatus.Approved;
        application.AwardedPercent = coverage;

        var expiresAt = now.AddMonths(Math.Max(1, application.Scholarship.DurationMonths));
        foreach (var scholarshipCourse in application.Scholarship.Courses)
        {
            var course = await dbContext.Courses.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == scholarshipCourse.CourseId, cancellationToken);
            if (course is null) continue;

            var alreadyEnrolled = await dbContext.Enrollments.AnyAsync(
                e => e.StudentUserId == application.StudentUserId && e.CourseId == course.Id, cancellationToken);
            if (alreadyEnrolled) continue;

            var payable = course.DiscountPrice ?? course.Price;
            var amountPaid = Math.Round(payable * (100m - coverage) / 100m, 2);
            dbContext.Enrollments.Add(new Enrollment
            {
                Id = Guid.NewGuid(),
                StudentUserId = application.StudentUserId,
                CourseId = course.Id,
                Status = EnrollmentStatus.Active,
                Method = EnrollmentMethod.Scholarship,
                EnrolledAtUtc = now,
                ActivatedAtUtc = now,
                AmountPaid = amountPaid,
                Currency = application.Scholarship.Currency,
                ScholarshipReference = application.Id.ToString(),
                ExpiresAtUtc = expiresAt,
                CourseVersion = course.Version ?? "1.0",
                TermsAccepted = true,
                TermsAcceptedAtUtc = now,
                TransactionReference = $"SCH-{application.Id}"
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }
}