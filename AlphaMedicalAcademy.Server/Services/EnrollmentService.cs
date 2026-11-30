using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

/// <summary>
/// Owns enrollment lifecycle transitions. Every status change is validated against the permitted
/// transition graph and appended to the enrollment history so the full audit trail is preserved.
/// </summary>
public interface IEnrollmentService
{
    Task TransitionAsync(
        Enrollment enrollment,
        EnrollmentStatus target,
        Guid? actorUserId,
        string? note,
        CancellationToken cancellationToken = default);

    Task<EnrollmentStatusHistory> RecordHistoryAsync(
        Enrollment enrollment,
        EnrollmentStatus? from,
        EnrollmentStatus to,
        Guid? actorUserId,
        string? note,
        CancellationToken cancellationToken = default);
}

public sealed class EnrollmentService(ApplicationDbContext dbContext) : IEnrollmentService
{
    private static readonly IReadOnlyDictionary<EnrollmentStatus, EnrollmentStatus[]> Allowed = new Dictionary<EnrollmentStatus, EnrollmentStatus[]>
    {
        [EnrollmentStatus.Pending] = [EnrollmentStatus.Active, EnrollmentStatus.Cancelled, EnrollmentStatus.Expired],
        [EnrollmentStatus.Active] = [EnrollmentStatus.Completed, EnrollmentStatus.Suspended, EnrollmentStatus.Cancelled, EnrollmentStatus.Expired],
        [EnrollmentStatus.Suspended] = [EnrollmentStatus.Active, EnrollmentStatus.Cancelled, EnrollmentStatus.Expired],
        [EnrollmentStatus.Cancelled] = [EnrollmentStatus.Active],
        [EnrollmentStatus.Expired] = [EnrollmentStatus.Active],
        [EnrollmentStatus.Completed] = [],
        [EnrollmentStatus.Refunded] = [],
    };

    public static bool CanTransition(EnrollmentStatus from, EnrollmentStatus to) =>
        from == to || (Allowed.TryGetValue(from, out var targets) && targets.Contains(to));

    public async Task TransitionAsync(
        Enrollment enrollment,
        EnrollmentStatus target,
        Guid? actorUserId,
        string? note,
        CancellationToken cancellationToken = default)
    {
        if (enrollment.Status == target)
        {
            return;
        }

        if (!CanTransition(enrollment.Status, target))
        {
            throw new InvalidOperationException(
                $"Cannot transition enrollment from {enrollment.Status} to {target}.");
        }

        var from = enrollment.Status;
        var now = DateTimeOffset.UtcNow;

        enrollment.Status = target;
        enrollment.LastModifiedAtUtc = now;
        ApplyTimestamps(enrollment, target, now);

        await RecordHistoryAsync(enrollment, from, target, actorUserId, note, cancellationToken);
    }

    public async Task<EnrollmentStatusHistory> RecordHistoryAsync(
        Enrollment enrollment,
        EnrollmentStatus? from,
        EnrollmentStatus to,
        Guid? actorUserId,
        string? note,
        CancellationToken cancellationToken = default)
    {
        var history = new EnrollmentStatusHistory
        {
            Id = Guid.NewGuid(),
            EnrollmentId = enrollment.Id,
            FromStatus = from,
            ToStatus = to,
            ChangedByUserId = actorUserId,
            ChangedAtUtc = DateTimeOffset.UtcNow,
            Note = note
        };
        dbContext.EnrollmentStatusHistories.Add(history);
        await dbContext.SaveChangesAsync(cancellationToken);
        return history;
    }

    private static void ApplyTimestamps(Enrollment enrollment, EnrollmentStatus target, DateTimeOffset now)
    {
        switch (target)
        {
            case EnrollmentStatus.Active:
                enrollment.ActivatedAtUtc ??= now;
                enrollment.SuspendedAtUtc = null;
                break;
            case EnrollmentStatus.Completed:
                enrollment.CompletedAtUtc = now;
                break;
            case EnrollmentStatus.Suspended:
                enrollment.SuspendedAtUtc = now;
                break;
            case EnrollmentStatus.Cancelled:
                enrollment.CancelledAtUtc = now;
                break;
            case EnrollmentStatus.Expired:
                enrollment.ExpiredAtUtc = now;
                break;
            case EnrollmentStatus.Refunded:
                enrollment.RefundedAtUtc = now;
                break;
        }
    }
}