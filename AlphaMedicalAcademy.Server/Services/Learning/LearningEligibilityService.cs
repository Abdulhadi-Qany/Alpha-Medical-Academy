using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Learning;

public sealed record LearningEligibilityResult(
    bool IsEligible,
    IReadOnlyCollection<string> Reasons,
    EnrollmentStatus? EnrollmentStatus,
    DateTimeOffset? EnrollmentExpiresAt,
    DateTimeOffset? CourseStartUtc,
    DateTimeOffset? CourseEndUtc,
    bool CanAccessContent,
    bool CanAccessProgress,
    bool CanAccessCertificates);

public interface ILearningEligibilityService
{
    Task<LearningEligibilityResult> CheckEligibilityAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default);
    Task<LearningEligibilityResult> CheckContentAccessAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default);
    Task<LearningEligibilityResult> CheckProgressAccessAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default);
}

public sealed class LearningEligibilityService(ApplicationDbContext dbContext) : ILearningEligibilityService
{
    public async Task<LearningEligibilityResult> CheckEligibilityAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default)
    {
        return await CheckContentAccessAsync(courseId, studentId, cancellationToken);
    }

    public async Task<LearningEligibilityResult> CheckContentAccessAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default)
    {
        var reasons = new List<string>();
        var now = DateTimeOffset.UtcNow;

        var course = await dbContext.Courses.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);

        if (course is null)
        {
            return new LearningEligibilityResult(false, ["Course not found"], null, null, null, null, false, false, false);
        }

        if (course.Status != CourseStatus.Published)
        {
            reasons.Add("Course is not published");
        }

        var enrollment = await dbContext.Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(e => e.StudentUserId == studentId && e.CourseId == courseId, cancellationToken);

        if (enrollment is null)
        {
            reasons.Add("Not enrolled in this course");
            return new LearningEligibilityResult(false, reasons, null, null, course.CourseStartUtc, course.CourseEndUtc, false, false, false);
        }

        if (enrollment.Status is not (EnrollmentStatus.Active or EnrollmentStatus.Completed))
        {
            reasons.Add($"Enrollment status is {enrollment.Status}; must be Active or Completed");
        }

        if (enrollment.ExpiresAtUtc.HasValue && enrollment.ExpiresAtUtc.Value <= now)
        {
            reasons.Add("Enrollment has expired");
        }

        if (course.CourseStartUtc.HasValue && now < course.CourseStartUtc.Value)
        {
            reasons.Add($"Course has not started yet (starts {course.CourseStartUtc.Value:yyyy-MM-dd HH:mm} UTC)");
        }

        if (course.CourseEndUtc.HasValue && now > course.CourseEndUtc.Value)
        {
            reasons.Add($"Course has ended (ended {course.CourseEndUtc.Value:yyyy-MM-dd HH:mm} UTC)");
        }

        var canAccessContent = reasons.Count == 0;
        // Progress and certificates remain accessible even after enrollment expires or course ends
        var canAccessProgress = enrollment.Status is EnrollmentStatus.Active or EnrollmentStatus.Completed;
        var canAccessCertificates = enrollment.Status is EnrollmentStatus.Active or EnrollmentStatus.Completed;

        return new LearningEligibilityResult(
            canAccessContent,
            reasons,
            enrollment.Status,
            enrollment.ExpiresAtUtc,
            course.CourseStartUtc,
            course.CourseEndUtc,
            canAccessContent,
            canAccessProgress,
            canAccessCertificates);
    }

    public async Task<LearningEligibilityResult> CheckProgressAccessAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken = default)
    {
        var result = await CheckContentAccessAsync(courseId, studentId, cancellationToken);
        // Progress access is allowed if enrolled (Active or Completed), regardless of expiry
        return result with
        {
            IsEligible = result.CanAccessProgress,
            Reasons = result.CanAccessProgress ? [] : result.Reasons,
            CanAccessContent = result.CanAccessProgress,
            CanAccessProgress = result.CanAccessProgress,
            CanAccessCertificates = result.CanAccessCertificates
        };
    }
}