using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class AnnouncementService(ApplicationDbContext dbContext)
{
    public async Task<Announcement> CreateAsync(Guid instructorProfileId, InstructorAnnouncementInput input, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageCourse(instructorProfileId, input.CourseId, cancellationToken);

        var announcement = new Announcement
        {
            Id = Guid.NewGuid(),
            CourseId = input.CourseId,
            SectionId = input.SectionId,
            InstructorProfileId = instructorProfileId,
            Title = input.Title.Trim(),
            Content = input.Content.Trim(),
            Type = input.Type,
            IsPinned = input.IsPinned,
            SendEmail = input.SendEmail,
            PublishedAtUtc = input.PublishAt ?? DateTimeOffset.UtcNow,
            ExpiresAtUtc = input.ExpiresAt,
            Status = input.PublishAt is DateTimeOffset publishAt && publishAt > DateTimeOffset.UtcNow
                ? AnnouncementStatus.Scheduled
                : AnnouncementStatus.Published,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Announcements.Add(announcement);
        await dbContext.SaveChangesAsync(cancellationToken);
        return announcement;
    }

    public async Task<Announcement> UpdateAsync(Guid instructorProfileId, Guid announcementId, InstructorAnnouncementInput input, CancellationToken cancellationToken)
    {
        var announcement = await dbContext.Announcements
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.Id == announcementId, cancellationToken)
            ?? throw new InvalidOperationException("Announcement not found.");

        await VerifyInstructorCanManageCourse(instructorProfileId, announcement.CourseId, cancellationToken);

        announcement.Title = input.Title.Trim();
        announcement.Content = input.Content.Trim();
        announcement.Type = input.Type;
        announcement.IsPinned = input.IsPinned;
        announcement.SendEmail = input.SendEmail;
        announcement.ExpiresAtUtc = input.ExpiresAt;
        announcement.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return announcement;
    }

    public async Task DeleteAsync(Guid instructorProfileId, Guid announcementId, CancellationToken cancellationToken)
    {
        var announcement = await dbContext.Announcements
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.Id == announcementId, cancellationToken)
            ?? throw new InvalidOperationException("Announcement not found.");

        await VerifyInstructorCanManageCourse(instructorProfileId, announcement.CourseId, cancellationToken);

        announcement.IsArchived = true;
        announcement.Status = AnnouncementStatus.Archived;
        announcement.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<Announcement>> GetByCourseAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageCourse(instructorProfileId, courseId, cancellationToken);

        return await dbContext.Announcements
            .Where(a => a.CourseId == courseId)
            .OrderByDescending(a => a.PublishedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<Announcement?> GetByIdAsync(Guid instructorProfileId, Guid announcementId, CancellationToken cancellationToken)
    {
        var announcement = await dbContext.Announcements
            .Include(a => a.Course)
            .Include(a => a.Section)
            .Include(a => a.InstructorProfile)
            .FirstOrDefaultAsync(a => a.Id == announcementId, cancellationToken);

        if (announcement is null) return null;
        await VerifyInstructorCanManageCourse(instructorProfileId, announcement.CourseId, cancellationToken);
        return announcement;
    }

    private async Task VerifyInstructorCanManageCourse(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.InstructorCourseAssignments
            .FirstOrDefaultAsync(a => a.InstructorProfileId == instructorProfileId && a.CourseId == courseId, cancellationToken);
        if (assignment is null)
            throw new InvalidOperationException("You are not authorized to manage announcements for this course.");
        if (!assignment.CanManageContent)
            throw new InvalidOperationException("You do not have permission to manage course content.");
    }
}

public sealed record InstructorAnnouncementInput(
    Guid CourseId,
    Guid? SectionId,
    string Title,
    string Content,
    AnnouncementType Type,
    bool IsPinned,
    bool SendEmail,
    DateTimeOffset? PublishAt,
    DateTimeOffset? ExpiresAt);