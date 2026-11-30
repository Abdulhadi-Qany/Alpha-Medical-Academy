using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Community;

public sealed class ForumAccessService(ApplicationDbContext dbContext)
{
    public async Task<bool> IsCourseInstructorAsync(Guid courseId, Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return false;
        return await dbContext.InstructorCourseAssignments.AsNoTracking().AnyAsync(
            a => a.InstructorProfileId == profile.Id && a.CourseId == courseId, cancellationToken);
    }

    public async Task<bool> CanAccessCourseAsync(Guid courseId, Guid userId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return false;
        if (await IsCourseInstructorAsync(courseId, userId, cancellationToken)) return true;
        return course.Status == CourseStatus.Published
            && await dbContext.Enrollments.AsNoTracking().AnyAsync(
                e => e.CourseId == courseId && e.StudentUserId == userId
                    && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed)
                    && (e.ExpiresAtUtc == null || e.ExpiresAtUtc > DateTimeOffset.UtcNow), cancellationToken);
    }

    public async Task<bool> IsAuthorInstructorAsync(Guid authorUserId, Guid? courseId, CancellationToken cancellationToken)
    {
        if (courseId is Guid courseGuid
            && await dbContext.Courses.AsNoTracking().AnyAsync(c => c.Id == courseGuid && c.InstructorUserId == authorUserId, cancellationToken))
        {
            return true;
        }

        return await dbContext.InstructorProfiles.AsNoTracking().AnyAsync(p => p.UserId == authorUserId, cancellationToken);
    }

    public async Task EnsureNotSuspendedAsync(Guid userId, CancellationToken cancellationToken)
    {
        var suspended = await dbContext.ForumPostingSuspensions.AsNoTracking().AnyAsync(
            s => s.UserId == userId && s.IsActive && s.SuspendedUntilUtc > DateTimeOffset.UtcNow, cancellationToken);
        if (suspended)
        {
            throw new ForumException("Your posting privileges are suspended. Contact support if you believe this is a mistake.", StatusCodes.Status403Forbidden);
        }
    }
}