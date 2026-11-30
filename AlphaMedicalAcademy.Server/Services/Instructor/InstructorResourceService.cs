using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorResourceService(ApplicationDbContext dbContext)
{
    public async Task<InstructorResource> CreateAsync(Guid instructorProfileId, InstructorResourceInput input, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageCourse(instructorProfileId, input.CourseId, cancellationToken);

        var resource = new InstructorResource
        {
            Id = Guid.NewGuid(),
            InstructorProfileId = instructorProfileId,
            CourseId = input.CourseId,
            SectionId = input.SectionId,
            LessonId = input.LessonId,
            Title = input.Title.Trim(),
            Description = input.Description?.Trim(),
            FileUrl = input.FileUrl.Trim(),
            ContentType = input.ContentType.Trim(),
            FileSizeBytes = input.FileSizeBytes,
            IsPublic = input.IsPublic,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.InstructorResources.Add(resource);
        await dbContext.SaveChangesAsync(cancellationToken);
        return resource;
    }

    public async Task<InstructorResource> UpdateAsync(Guid instructorProfileId, Guid resourceId, InstructorResourceInput input, CancellationToken cancellationToken)
    {
        var resource = await dbContext.InstructorResources
            .Include(r => r.Course)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken)
            ?? throw new InvalidOperationException("Resource not found.");

        await VerifyInstructorCanManageCourse(instructorProfileId, resource.CourseId, cancellationToken);

        resource.Title = input.Title.Trim();
        resource.Description = input.Description?.Trim();
        resource.FileUrl = input.FileUrl.Trim();
        resource.ContentType = input.ContentType.Trim();
        resource.FileSizeBytes = input.FileSizeBytes;
        resource.IsPublic = input.IsPublic;
        resource.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return resource;
    }

    public async Task DeleteAsync(Guid instructorProfileId, Guid resourceId, CancellationToken cancellationToken)
    {
        var resource = await dbContext.InstructorResources
            .Include(r => r.Course)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken)
            ?? throw new InvalidOperationException("Resource not found.");

        await VerifyInstructorCanManageCourse(instructorProfileId, resource.CourseId, cancellationToken);

        dbContext.InstructorResources.Remove(resource);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<InstructorResource>> GetByCourseAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageCourse(instructorProfileId, courseId, cancellationToken);

        return await dbContext.InstructorResources
            .Where(r => r.CourseId == courseId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<InstructorResource?> GetByIdAsync(Guid instructorProfileId, Guid resourceId, CancellationToken cancellationToken)
    {
        var resource = await dbContext.InstructorResources
            .Include(r => r.Course)
            .Include(r => r.Section)
            .Include(r => r.Lesson)
            .Include(r => r.InstructorProfile)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);

        if (resource is null) return null;
        await VerifyInstructorCanManageCourse(instructorProfileId, resource.CourseId, cancellationToken);
        return resource;
    }

    public async Task IncrementDownloadCountAsync(Guid resourceId, CancellationToken cancellationToken)
    {
        var resource = await dbContext.InstructorResources.FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);
        if (resource is not null)
        {
            resource.DownloadCount++;
            resource.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task VerifyInstructorCanManageCourse(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.InstructorCourseAssignments
            .FirstOrDefaultAsync(a => a.InstructorProfileId == instructorProfileId && a.CourseId == courseId, cancellationToken);
        if (assignment is null)
            throw new InvalidOperationException("You are not authorized to manage resources for this course.");
        if (!assignment.CanManageContent)
            throw new InvalidOperationException("You do not have permission to manage course content.");
    }
}