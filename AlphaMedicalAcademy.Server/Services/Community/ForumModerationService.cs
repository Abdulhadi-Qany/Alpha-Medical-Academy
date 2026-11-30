using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Community;

public enum ReportReviewDecision
{
    Dismiss = 0,
    HideContent = 1,
    RemoveContent = 2
}

public sealed class ForumModerationService(
    ApplicationDbContext dbContext,
    ForumAccessService access,
    ForumNotificationService notifications)
{
    public async Task<ForumReportPage> ListReportsAsync(ReportStatus? status, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.ForumReports.AsNoTracking().AsQueryable();
        if (status is ReportStatus value) query = query.Where(r => r.Status == value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(r => r.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new ForumReportItem(
                r.Id, r.ReporterUserId, r.Reporter.FirstName + " " + r.Reporter.LastName,
                r.DiscussionId, r.ReplyId, r.Reason, r.Details, r.Status,
                r.ResolutionNotes, r.ReviewedAtUtc, r.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return new ForumReportPage(items, page, pageSize, totalCount);
    }

    public async Task<ForumReportItem> ReviewReportAsync(ForumActor actor, Guid reportId, ReportReviewDecision decision,
        string? notes, CancellationToken cancellationToken)
    {
        var report = await dbContext.ForumReports
            .Include(r => r.Reporter)
            .SingleOrDefaultAsync(r => r.Id == reportId, cancellationToken)
            ?? throw new ForumException("Report not found.", StatusCodes.Status404NotFound);

        var trimmedNotes = (notes ?? string.Empty).Trim();
        if (trimmedNotes.Length > 2000) throw new ForumException("Resolution notes must be 2000 characters or fewer.", StatusCodes.Status400BadRequest);

        report.Status = decision == ReportReviewDecision.Dismiss ? ReportStatus.Dismissed : ReportStatus.Actioned;
        report.ReviewedByUserId = actor.UserId;
        report.ReviewedAtUtc = DateTimeOffset.UtcNow;
        report.ResolutionNotes = trimmedNotes;

        if (decision is ReportReviewDecision.HideContent or ReportReviewDecision.RemoveContent)
        {
            var newStatus = decision == ReportReviewDecision.HideContent ? ContentStatus.Hidden : ContentStatus.Removed;
            await ApplyContentStatusAsync(actor, report, newStatus, trimmedNotes, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new ForumReportItem(
            report.Id, report.ReporterUserId, $"{report.Reporter.FirstName} {report.Reporter.LastName}".Trim(),
            report.DiscussionId, report.ReplyId, report.Reason, report.Details, report.Status,
            report.ResolutionNotes, report.ReviewedAtUtc, report.CreatedAtUtc);
    }

    public async Task SetDiscussionStatusAsync(ForumActor actor, Guid discussionId, ContentStatus status, string reason, CancellationToken cancellationToken)
    {
        if (status is not (ContentStatus.Visible or ContentStatus.Hidden or ContentStatus.Removed))
            throw new ForumException("Invalid content status.", StatusCodes.Status400BadRequest);

        var discussion = await dbContext.ForumDiscussions
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == discussionId, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);

        if (!actor.IsGlobalModerator)
        {
            if (discussion.CourseId is not Guid courseId || !await access.IsCourseInstructorAsync(courseId, actor.UserId, cancellationToken))
                throw new ForumException("You do not have permission to moderate this discussion.", StatusCodes.Status403Forbidden);
        }

        var trimmedReason = (reason ?? string.Empty).Trim();
        if (trimmedReason.Length > 2000) throw new ForumException("Reason must be 2000 characters or fewer.", StatusCodes.Status400BadRequest);

        discussion.Status = status;
        discussion.UpdatedAtUtc = DateTimeOffset.UtcNow;
        RecordAction(actor.UserId, targetUserId: discussion.AuthorUserId, discussionId: discussionId, replyId: null,
            status == ContentStatus.Removed ? ModerationActionType.Remove : status == ContentStatus.Hidden ? ModerationActionType.Hide : ModerationActionType.Reinstate,
            trimmedReason);

        if (status is ContentStatus.Hidden or ContentStatus.Removed)
        {
            notifications.NotifyModeration(discussion.AuthorUserId,
                "Your discussion was moderated",
                $"A moderator set your discussion “{discussion.Title}” to {status.ToString().ToLowerInvariant()}. {(string.IsNullOrWhiteSpace(trimmedReason) ? "" : "Reason: " + trimmedReason)}",
                "/community");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task WarnUserAsync(ForumActor actor, Guid userId, string reason, CancellationToken cancellationToken)
    {
        if (userId == actor.UserId) throw new ForumException("You cannot warn yourself.", StatusCodes.Status400BadRequest);
        var trimmedReason = (reason ?? string.Empty).Trim();
        if (trimmedReason.Length < 3 || trimmedReason.Length > 2000)
            throw new ForumException("A warning reason between 3 and 2000 characters is required.", StatusCodes.Status400BadRequest);

        RecordAction(actor.UserId, targetUserId: userId, discussionId: null, replyId: null, ModerationActionType.Warn, trimmedReason);
        notifications.NotifyModeration(userId, "You received a community warning",
            $"A moderator issued you a warning. Reason: {trimmedReason}", "/community");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SuspendPostingAsync(ForumActor actor, Guid userId, string reason, DateTimeOffset? until, CancellationToken cancellationToken)
    {
        if (userId == actor.UserId) throw new ForumException("You cannot suspend yourself.", StatusCodes.Status400BadRequest);
        var trimmedReason = (reason ?? string.Empty).Trim();
        if (trimmedReason.Length < 3 || trimmedReason.Length > 2000)
            throw new ForumException("A suspension reason between 3 and 2000 characters is required.", StatusCodes.Status400BadRequest);

        var suspendUntil = until ?? DateTimeOffset.UtcNow.AddDays(7);
        if (suspendUntil <= DateTimeOffset.UtcNow)
            throw new ForumException("The suspension must end in the future.", StatusCodes.Status400BadRequest);

        dbContext.ForumPostingSuspensions.Add(new ForumPostingSuspension
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            IssuedByUserId = actor.UserId,
            Reason = trimmedReason,
            SuspendedUntilUtc = suspendUntil,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        RecordAction(actor.UserId, targetUserId: userId, discussionId: null, replyId: null, ModerationActionType.SuspendPosting, trimmedReason);
        notifications.NotifyModeration(userId, "Your posting privileges were suspended",
            $"You can no longer post until {suspendUntil:u}. Reason: {trimmedReason}", "/community");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ReinstatePostingAsync(ForumActor actor, Guid userId, CancellationToken cancellationToken)
    {
        var active = await dbContext.ForumPostingSuspensions
            .Where(s => s.UserId == userId && s.IsActive)
            .ToListAsync(cancellationToken);
        if (active.Count == 0)
            throw new ForumException("This user has no active posting suspension.", StatusCodes.Status404NotFound);

        var now = DateTimeOffset.UtcNow;
        foreach (var suspension in active)
        {
            suspension.IsActive = false;
            suspension.LiftedAtUtc = now;
        }
        RecordAction(actor.UserId, targetUserId: userId, discussionId: null, replyId: null, ModerationActionType.Reinstate, "Posting privileges reinstated.");
        notifications.NotifyModeration(userId, "Your posting privileges were restored",
            "A moderator reinstated your ability to post in the community.", "/community");
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ForumHistoryPage> GetHistoryAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.ForumModerationActions.AsNoTracking().AsQueryable();
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(a => a.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(a => new ForumHistoryItem(
                a.Id, a.TargetUserId, a.TargetUser != null ? a.TargetUser.FirstName + " " + a.TargetUser.LastName : null,
                a.DiscussionId, a.ReplyId, a.ModeratorUserId,
                a.Moderator.FirstName + " " + a.Moderator.LastName, a.Action, a.Reason, a.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return new ForumHistoryPage(items, page, pageSize, totalCount);
    }

    public async Task<ForumSuspensionView?> GetMySuspensionAsync(Guid userId, CancellationToken cancellationToken)
    {
        var active = await dbContext.ForumPostingSuspensions.AsNoTracking()
            .Where(s => s.UserId == userId && s.IsActive && s.SuspendedUntilUtc > DateTimeOffset.UtcNow)
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => new ForumSuspensionView(s.Id, s.Reason, s.SuspendedUntilUtc, s.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);
        return active;
    }

    private async Task ApplyContentStatusAsync(ForumActor actor, ForumReport report, ContentStatus status, string reason, CancellationToken cancellationToken)
    {
        if (report.DiscussionId is Guid discussionId)
        {
            var discussion = await dbContext.ForumDiscussions
                .SingleOrDefaultAsync(d => d.Id == discussionId, cancellationToken);
            if (discussion is not null)
            {
                discussion.Status = status;
                discussion.UpdatedAtUtc = DateTimeOffset.UtcNow;
                RecordAction(actor.UserId, discussion.AuthorUserId, discussionId, report.ReplyId,
                    status == ContentStatus.Removed ? ModerationActionType.Remove : ModerationActionType.Hide, reason);
                if (!string.IsNullOrWhiteSpace(reason))
                {
                    notifications.NotifyModeration(discussion.AuthorUserId, "Your content was moderated",
                        $"A moderator updated your content. Reason: {reason}", "/community");
                }
            }
        }
    }

    private void RecordAction(Guid moderatorId, Guid? targetUserId, Guid? discussionId, Guid? replyId, ModerationActionType action, string reason)
    {
        dbContext.ForumModerationActions.Add(new ForumModerationAction
        {
            Id = Guid.NewGuid(),
            ModeratorUserId = moderatorId,
            TargetUserId = targetUserId,
            DiscussionId = discussionId,
            ReplyId = replyId,
            Action = action,
            Reason = string.IsNullOrWhiteSpace(reason) ? "(no reason provided)" : reason,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
    }
}

public sealed record ForumReportItem(
    Guid Id,
    Guid ReporterUserId,
    string ReporterName,
    Guid? DiscussionId,
    Guid? ReplyId,
    ReportReason Reason,
    string Details,
    ReportStatus Status,
    string? ResolutionNotes,
    DateTimeOffset? ReviewedAtUtc,
    DateTimeOffset CreatedAtUtc);

public sealed record ForumReportPage(IReadOnlyList<ForumReportItem> Items, int Page, int PageSize, int TotalCount);

public sealed record ForumHistoryItem(
    Guid Id,
    Guid? TargetUserId,
    string? TargetUserName,
    Guid? DiscussionId,
    Guid? ReplyId,
    Guid ModeratorUserId,
    string ModeratorName,
    ModerationActionType Action,
    string Reason,
    DateTimeOffset CreatedAtUtc);

public sealed record ForumHistoryPage(IReadOnlyList<ForumHistoryItem> Items, int Page, int PageSize, int TotalCount);

public sealed record ForumSuspensionView(Guid Id, string Reason, DateTimeOffset SuspendedUntilUtc, DateTimeOffset CreatedAtUtc);