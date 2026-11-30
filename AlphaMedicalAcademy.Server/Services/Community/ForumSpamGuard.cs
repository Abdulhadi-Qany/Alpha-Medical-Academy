using System.Text.RegularExpressions;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Community;

public sealed partial class ForumSpamGuard(ApplicationDbContext dbContext)
{
    private static readonly TimeSpan DiscussionWindow = TimeSpan.FromMinutes(10);
    private const int DiscussionLimit = 5;
    private static readonly TimeSpan ReplyWindow = TimeSpan.FromMinutes(10);
    private const int ReplyLimit = 20;

    public async Task EnsureCanCreateDiscussionAsync(Guid userId, string title, string body, CancellationToken cancellationToken)
    {
        var since = DateTimeOffset.UtcNow - DiscussionWindow;
        var recent = await dbContext.ForumDiscussions.AsNoTracking()
            .CountAsync(d => d.AuthorUserId == userId && d.CreatedAtUtc >= since, cancellationToken);
        if (recent >= DiscussionLimit)
        {
            throw new ForumException("You are posting too quickly. Please wait a few minutes before creating another discussion.", StatusCodes.Status429TooManyRequests);
        }

        var duplicate = await dbContext.ForumDiscussions.AsNoTracking().AnyAsync(
            d => d.AuthorUserId == userId && d.CreatedAtUtc >= since
                && d.Title == title && d.Body == body, cancellationToken);
        if (duplicate)
        {
            throw new ForumException("You already posted this exact discussion moments ago.", StatusCodes.Status409Conflict);
        }
    }

    public async Task EnsureCanReplyAsync(Guid userId, Guid discussionId, string body, CancellationToken cancellationToken)
    {
        var since = DateTimeOffset.UtcNow - ReplyWindow;
        var recent = await dbContext.ForumReplies.AsNoTracking()
            .CountAsync(r => r.AuthorUserId == userId && r.CreatedAtUtc >= since, cancellationToken);
        if (recent >= ReplyLimit)
        {
            throw new ForumException("You are replying too quickly. Please slow down and try again shortly.", StatusCodes.Status429TooManyRequests);
        }

        var duplicate = await dbContext.ForumReplies.AsNoTracking().AnyAsync(
            r => r.AuthorUserId == userId && r.DiscussionId == discussionId && r.CreatedAtUtc >= since
                && r.Body == body, cancellationToken);
        if (duplicate)
        {
            throw new ForumException("You already posted this exact reply in this discussion.", StatusCodes.Status409Conflict);
        }
    }

    public static bool ContainsLinkSpam(string body) =>
        LinkRegex().Count(body) > 3;

    public static string? FindIdentifiablePatientInfo(string body)
    {
        if (EmailRegex().IsMatch(body)) return "an email address";
        if (LongDigitRegex().IsMatch(body)) return "a long numeric identifier (possible record or phone number)";
        if (PhoneRegex().IsMatch(body)) return "a phone-like number";
        if (DobRegex().IsMatch(body)) return "a date of birth";
        return null;
    }

    [GeneratedRegex("https?://", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"\d{9,}")]
    private static partial Regex LongDigitRegex();

    [GeneratedRegex(@"(?<!\d)(?:\+?\d[\d\-\s().]{7,}\d)(?!\d)")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"\b(dob|date of birth|birthdate)\b\s*[:=]?\s*\d", RegexOptions.IgnoreCase)]
    private static partial Regex DobRegex();
}