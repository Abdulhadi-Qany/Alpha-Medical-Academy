using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

/// <summary>
/// Central entitlement check used by every protected learning operation. A student is entitled only
/// when an enrollment exists in an access-granting status (Active or Completed) and has not expired.
/// This guarantees that knowing a lesson URL is not enough to gain access.
/// </summary>
public interface IEnrollmentAccessService
{
    Task<bool> IsEntitledAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default);

    Task<Enrollment?> GetEntitlementAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default);
}

public sealed class EnrollmentAccessService(ApplicationDbContext dbContext) : IEnrollmentAccessService
{
    public async Task<bool> IsEntitledAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default) =>
        await GetEntitlementAsync(studentId, courseId, cancellationToken) is not null;

    public async Task<Enrollment?> GetEntitlementAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        return await dbContext.Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(
                enrollment => enrollment.StudentUserId == studentId
                    && enrollment.CourseId == courseId
                    && (enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Completed)
                    && (enrollment.ExpiresAtUtc == null || enrollment.ExpiresAtUtc > now),
                cancellationToken);
    }
}