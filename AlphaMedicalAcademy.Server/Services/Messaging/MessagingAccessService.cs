using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Messaging;

public sealed class MessagingAccessService(ApplicationDbContext dbContext)
{
    public async Task<HashSet<Guid>> InstructorCourseIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => p.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (profile == Guid.Empty)
        {
            var owned = await dbContext.Courses.AsNoTracking()
                .Where(c => c.InstructorUserId == userId)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);
            return owned.ToHashSet();
        }

        var assigned = await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == profile)
            .Select(a => a.CourseId)
            .ToListAsync(cancellationToken);
        return assigned.ToHashSet();
    }

    public async Task<HashSet<Guid>> EnrollmentCourseIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var courses = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.StudentUserId == userId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed)
                && (e.ExpiresAtUtc == null || e.ExpiresAtUtc > now))
            .Select(e => e.CourseId)
            .ToListAsync(cancellationToken);
        return courses.ToHashSet();
    }

    public async Task<bool> IsBlockedAsync(Guid first, Guid second, CancellationToken cancellationToken)
    {
        if (first == second) return false;
        return await dbContext.MessageBlocks.AsNoTracking().AnyAsync(
            b => (b.BlockerUserId == first && b.BlockedUserId == second)
                || (b.BlockerUserId == second && b.BlockedUserId == first), cancellationToken);
    }

    public async Task<bool> CanMessageAsync(Guid sender, Guid recipient, CancellationToken cancellationToken)
    {
        if (sender == recipient) return false;
        if (await IsBlockedAsync(sender, recipient, cancellationToken)) return false;

        var senderInstructor = await InstructorCourseIdsAsync(sender, cancellationToken);
        var recipientEnrolled = await EnrollmentCourseIdsAsync(recipient, cancellationToken);
        if (senderInstructor.Count > 0 && recipientEnrolled.Count > 0 && senderInstructor.Any(recipientEnrolled.Contains))
            return true;

        var recipientInstructor = await InstructorCourseIdsAsync(recipient, cancellationToken);
        var senderEnrolled = await EnrollmentCourseIdsAsync(sender, cancellationToken);
        if (recipientInstructor.Count > 0 && senderEnrolled.Count > 0 && recipientInstructor.Any(senderEnrolled.Contains))
            return true;

        return false;
    }

    public Task<bool> IsParticipantAsync(Guid conversationId, Guid userId, CancellationToken cancellationToken) =>
        dbContext.MessageParticipants.AsNoTracking().AnyAsync(
            p => p.ConversationId == conversationId && p.UserId == userId, cancellationToken);
}