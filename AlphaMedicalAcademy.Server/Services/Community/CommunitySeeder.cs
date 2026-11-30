using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Community;

public static class CommunitySeeder
{
    public static async Task SeedAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken)
    {
        var hasGuidelines = await dbContext.ForumDiscussions.AsNoTracking()
            .AnyAsync(d => d.Category == DiscussionCategory.Announcement && d.IsPinned, cancellationToken);
        if (hasGuidelines) return;

        var admin = await dbContext.Users.AsNoTracking()
            .Where(u => u.Email != null)
            .OrderBy(u => u.CreatedAtUtc)
            .Select(u => new { u.Id, u.FirstName, u.LastName })
            .FirstOrDefaultAsync(cancellationToken);
        if (admin is null) return;

        var now = DateTimeOffset.UtcNow;
        dbContext.ForumDiscussions.Add(new ForumDiscussion
        {
            Id = Guid.NewGuid(),
            AuthorUserId = admin.Id,
            Category = DiscussionCategory.Announcement,
            Title = "Community guidelines and medical safety",
            Body = "Welcome to the Alpha Medical Academy learning community. Be respectful, stay on topic, and help each other learn. " +
                   "Clinical cases shared here must be fully de-identified: never include names, dates of birth, record numbers, contact details, or any other identifiable patient information. " +
                   "Educational discussion only — this community does not provide medical advice. Report unsafe or misleading content so moderators can review it.",
            Tags = "guidelines,safety,announcement",
            IsPinned = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            LastActivityAtUtc = now
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}