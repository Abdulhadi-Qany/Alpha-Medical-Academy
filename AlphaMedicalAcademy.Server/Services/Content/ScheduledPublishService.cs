using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Content;

// Publishes content whose scheduled publish time has elapsed.
// Drafts with a null PublishAtUtc are never auto-published; drafts with a past
// PublishAtUtc are flipped to published exactly once.
public sealed class ScheduledPublishService(ApplicationDbContext dbContext, ILogger<ScheduledPublishService> logger)
{
    public async Task<int> PublishDueAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var published = 0;

        var pages = await dbContext.ContentPages
            .Where(p => !p.IsPublished && p.PublishAtUtc != null && p.PublishAtUtc <= now)
            .ToListAsync(cancellationToken);
        foreach (var page in pages)
        {
            page.IsPublished = true;
            page.PublishedAtUtc = now;
            page.PublishAtUtc = null;
            page.UpdatedAtUtc = now;
            published++;
        }

        var posts = await dbContext.BlogPosts
            .Where(b => !b.IsPublished && b.PublishAtUtc != null && b.PublishAtUtc <= now)
            .ToListAsync(cancellationToken);
        foreach (var post in posts)
        {
            post.IsPublished = true;
            post.PublishedAtUtc = now;
            post.PublishAtUtc = null;
            post.UpdatedAtUtc = now;
            published++;
        }

        var announcements = await dbContext.SiteAnnouncements
            .Where(a => !a.IsPublished && a.PublishAtUtc != null && a.PublishAtUtc <= now)
            .ToListAsync(cancellationToken);
        foreach (var announcement in announcements)
        {
            announcement.IsPublished = true;
            announcement.PublishAtUtc = null;
            announcement.UpdatedAtUtc = now;
            published++;
        }

        if (published > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Scheduled publication published {Count} item(s).", published);
        }

        return published;
    }
}