using System.Text.RegularExpressions;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Community;

public sealed partial class ForumNotificationService(ApplicationDbContext dbContext)
{
    public void NotifyReply(ForumDiscussion discussion, ForumReply reply, Guid actorUserId, string actorName)
    {
        var now = DateTimeOffset.UtcNow;
        if (discussion.AuthorUserId != actorUserId)
        {
            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = discussion.AuthorUserId,
                Type = "ForumReply",
                Title = "New reply to your discussion",
                Message = $"{actorName} replied to “{discussion.Title}”.",
                Link = $"/community/{discussion.Id}",
                CreatedAtUtc = now
            });
        }

        if (reply.ParentReplyId is Guid parentId)
        {
            var parentAuthor = dbContext.ForumReplies.AsNoTracking()
                .Where(r => r.Id == parentId)
                .Select(r => r.AuthorUserId)
                .FirstOrDefault();
            if (parentAuthor != Guid.Empty && parentAuthor != actorUserId && parentAuthor != discussion.AuthorUserId)
            {
                dbContext.InAppNotifications.Add(new InAppNotification
                {
                    Id = Guid.NewGuid(),
                    RecipientUserId = parentAuthor,
                    Type = "ForumReply",
                    Title = "New reply in a thread you follow",
                    Message = $"{actorName} replied to a comment in “{discussion.Title}”.",
                    Link = $"/community/{discussion.Id}",
                    CreatedAtUtc = now
                });
            }
        }
    }

    public async Task NotifyMentionsAsync(string body, Guid discussionId, Guid actorUserId, string actorName, CancellationToken cancellationToken)
    {
        var handles = MentionRegex().Matches(body)
            .Select(m => m.Groups[1].Value.ToLowerInvariant())
            .Where(h => h.Length >= 2)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (handles.Length == 0) return;

        var candidates = await dbContext.Users.AsNoTracking()
            .Where(u => u.Id != actorUserId)
            .Select(u => new { u.Id, u.UserName, u.Email })
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var handle in handles)
        {
            var matched = candidates.FirstOrDefault(u =>
                (u.UserName != null && u.UserName.Equals(handle, StringComparison.OrdinalIgnoreCase))
                || (u.Email != null && u.Email.StartsWith(handle + "@", StringComparison.OrdinalIgnoreCase)));
            if (matched is null) continue;

            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = matched.Id,
                Type = "ForumMention",
                Title = "You were mentioned in a discussion",
                Message = $"{actorName} mentioned you in a community post.",
                Link = $"/community/{discussionId}",
                CreatedAtUtc = now
            });
        }
    }

    public void NotifyAnswer(ForumDiscussion discussion, ForumReply answer, string actorName)
    {
        var now = DateTimeOffset.UtcNow;
        if (answer.AuthorUserId != discussion.AuthorUserId)
        {
            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = answer.AuthorUserId,
                Type = "ForumAnswer",
                Title = "Your reply was marked as the answer",
                Message = $"{actorName} marked your reply as the correct answer on “{discussion.Title}”.",
                Link = $"/community/{discussion.Id}",
                CreatedAtUtc = now
            });
        }

        if (discussion.AuthorUserId != answer.AuthorUserId)
        {
            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = discussion.AuthorUserId,
                Type = "ForumAnswer",
                Title = "Your question has an answer",
                Message = $"An answer was marked on “{discussion.Title}”.",
                Link = $"/community/{discussion.Id}",
                CreatedAtUtc = now
            });
        }
    }

    public void NotifyModeration(Guid targetUserId, string title, string message, string link)
    {
        if (targetUserId == Guid.Empty) return;
        dbContext.InAppNotifications.Add(new InAppNotification
        {
            Id = Guid.NewGuid(),
            RecipientUserId = targetUserId,
            Type = "ForumModeration",
            Title = title,
            Message = message,
            Link = link,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
    }

    [GeneratedRegex("@([A-Za-z0-9._-]{2,40})")]
    private static partial Regex MentionRegex();
}