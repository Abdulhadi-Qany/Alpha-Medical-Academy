using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Community;

public sealed class ForumService(
    ApplicationDbContext dbContext,
    ForumAccessService access,
    ForumSpamGuard spamGuard,
    ForumNotificationService notifications)
{
    private const int MaxReplyDepth = 4;
    private const int MaxAttachments = 3;
    private const int MaxAttachmentChars = 2_000_000;

    public async Task<ForumDiscussionPage> ListAsync(ForumActor actor, string? search, DiscussionCategory? category,
        Guid? courseId, string? tag, string? sort, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.ForumDiscussions.AsNoTracking()
            .Where(d => d.Status == ContentStatus.Visible);

        if (category is DiscussionCategory value) query = query.Where(d => d.Category == value);
        if (courseId is Guid course) query = query.Where(d => d.CourseId == course);
        if (!string.IsNullOrWhiteSpace(tag))
        {
            var tagTerm = tag.Trim();
            query = query.Where(d => d.Tags.Contains(tagTerm));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(d => d.Title.Contains(term) || d.Body.Contains(term));
        }

        if (!actor.IsGlobalModerator)
        {
            var accessibleCourses = await GetAccessibleCourseIdsAsync(actor.UserId, cancellationToken);
            query = query.Where(d => d.CourseId == null || accessibleCourses.Contains(d.CourseId.Value));
        }

        query = sort switch
        {
            "unanswered" => query.Where(d => !d.IsAnswered).OrderByDescending(d => d.IsPinned).ThenByDescending(d => d.LastActivityAtUtc),
            "votes" => query.OrderByDescending(d => d.IsPinned).ThenByDescending(d => d.Votes.Sum(v => (int?)v.Value) ?? 0).ThenByDescending(d => d.LastActivityAtUtc),
            "newest" => query.OrderByDescending(d => d.IsPinned).ThenByDescending(d => d.CreatedAtUtc),
            _ => query.OrderByDescending(d => d.IsPinned).ThenByDescending(d => d.LastActivityAtUtc),
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var moderatorCourseIds = await GetModeratedCourseIdsAsync(actor, cancellationToken);

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new
            {
                d.Id,
                d.Title,
                d.Body,
                d.AuthorUserId,
                AuthorName = d.Author.FirstName + " " + d.Author.LastName,
                d.Category,
                d.CourseId,
                CourseTitle = d.Course != null ? d.Course.Title : null,
                d.LessonId,
                d.Tags,
                d.IsPinned,
                d.IsLocked,
                d.IsAnswered,
                ReplyCount = d.Replies.Count(r => r.Status == ContentStatus.Visible),
                Score = d.Votes.Sum(v => (int?)v.Value) ?? 0,
                d.ViewCount,
                d.CreatedAtUtc,
                d.LastActivityAtUtc
            })
            .ToListAsync(cancellationToken);

        var results = items.Select(d => new ForumDiscussionListItem(
            d.Id, d.Title, d.Body, d.AuthorUserId, d.AuthorName, d.Category, d.CourseId, d.CourseTitle, d.LessonId,
            d.Tags, d.IsPinned, d.IsLocked, d.IsAnswered, d.ReplyCount, d.Score, d.ViewCount, d.CreatedAtUtc,
            d.LastActivityAtUtc, d.AuthorUserId == actor.UserId,
            actor.IsGlobalModerator || (d.CourseId is Guid cid && moderatorCourseIds.Contains(cid))))
            .ToList();

        return new ForumDiscussionPage(results, page, pageSize, totalCount);
    }

    public async Task<ForumDiscussionDetail> GetAsync(ForumActor actor, Guid id, CancellationToken cancellationToken)
    {
        var discussion = await dbContext.ForumDiscussions
            .Include(d => d.Author)
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);

        if (!await CanViewAsync(actor, discussion, cancellationToken))
            throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);

        discussion.ViewCount += 1;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await BuildDetailAsync(actor, id, cancellationToken);
    }

    public async Task<ForumDiscussionDetail> CreateAsync(ForumActor actor, CreateDiscussionInput input, CancellationToken cancellationToken)
    {
        var title = (input.Title ?? string.Empty).Trim();
        var body = (input.Body ?? string.Empty).Trim();
        if (title.Length is < 5 or > 180) throw new ForumException("Title must be between 5 and 180 characters.", StatusCodes.Status400BadRequest);
        if (body.Length is < 10 or > 20000) throw new ForumException("Body must be between 10 and 20000 characters.", StatusCodes.Status400BadRequest);

        var courseId = await ResolveCourseAsync(actor, input.Category, input.CourseId, input.LessonId, cancellationToken);
        await access.EnsureNotSuspendedAsync(actor.UserId, cancellationToken);
        await spamGuard.EnsureCanCreateDiscussionAsync(actor.UserId, title, body, cancellationToken);
        EnsureNoPatientIdentifiers(input.Category, body);

        var attachments = ValidateAttachments(input.Attachments);
        var now = DateTimeOffset.UtcNow;
        var discussion = new ForumDiscussion
        {
            Id = Guid.NewGuid(),
            AuthorUserId = actor.UserId,
            CourseId = courseId,
            LessonId = courseId is not null ? input.LessonId : null,
            Category = input.Category,
            Title = title,
            Body = body,
            Tags = NormalizeTags(input.Tags),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            LastActivityAtUtc = now
        };
        dbContext.ForumDiscussions.Add(discussion);
        AddAttachments(discussion.Id, null, actor.UserId, attachments, now);

        await dbContext.SaveChangesAsync(cancellationToken);
        await notifications.NotifyMentionsAsync(body, discussion.Id, actor.UserId, actor.DisplayName, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await BuildDetailAsync(actor, discussion.Id, cancellationToken);
    }

    public async Task<ForumDiscussionDetail> UpdateAsync(ForumActor actor, Guid id, UpdateDiscussionInput input, CancellationToken cancellationToken)
    {
        var discussion = await dbContext.ForumDiscussions
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);

        var canModerate = await CanModerateAsync(actor, discussion, cancellationToken);
        if (discussion.AuthorUserId != actor.UserId && !canModerate)
            throw new ForumException("You can only edit your own discussions.", StatusCodes.Status403Forbidden);

        var title = (input.Title ?? string.Empty).Trim();
        var body = (input.Body ?? string.Empty).Trim();
        if (title.Length is < 5 or > 180) throw new ForumException("Title must be between 5 and 180 characters.", StatusCodes.Status400BadRequest);
        if (body.Length is < 10 or > 20000) throw new ForumException("Body must be between 10 and 20000 characters.", StatusCodes.Status400BadRequest);

        dbContext.DiscussionContentHistories.Add(new DiscussionContentHistory
        {
            Id = Guid.NewGuid(),
            DiscussionId = discussion.Id,
            ChangedByUserId = actor.UserId,
            PreviousContent = discussion.Body,
            ChangeReason = "Discussion edited",
            ChangedAtUtc = DateTimeOffset.UtcNow
        });

        discussion.Title = title;
        discussion.Body = body;
        if (input.Tags is not null) discussion.Tags = NormalizeTags(input.Tags);
        discussion.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await BuildDetailAsync(actor, id, cancellationToken);
    }

    public async Task DeleteAsync(ForumActor actor, Guid id, CancellationToken cancellationToken)
    {
        var discussion = await dbContext.ForumDiscussions
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);

        var canModerate = await CanModerateAsync(actor, discussion, cancellationToken);
        if (discussion.AuthorUserId != actor.UserId && !canModerate)
            throw new ForumException("You can only delete your own discussions.", StatusCodes.Status403Forbidden);

        await RemoveDiscussionCascadeAsync(id, cancellationToken);
        dbContext.ForumDiscussions.Remove(discussion);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ForumReplyView> AddReplyAsync(ForumActor actor, Guid id, AddReplyInput input, CancellationToken cancellationToken)
    {
        var discussion = await dbContext.ForumDiscussions
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);
        if (discussion.Status != ContentStatus.Visible)
            throw new ForumException("This discussion is not accepting replies.", StatusCodes.Status409Conflict);
        if (discussion.IsLocked)
            throw new ForumException("This discussion is locked.", StatusCodes.Status409Conflict);
        if (!await CanViewAsync(actor, discussion, cancellationToken))
            throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);

        var body = (input.Body ?? string.Empty).Trim();
        if (body.Length is < 2 or > 20000) throw new ForumException("Reply must be between 2 and 20000 characters.", StatusCodes.Status400BadRequest);

        await access.EnsureNotSuspendedAsync(actor.UserId, cancellationToken);
        await spamGuard.EnsureCanReplyAsync(actor.UserId, id, body, cancellationToken);
        if (discussion.Category == DiscussionCategory.ClinicalCase) EnsureNoPatientIdentifiers(discussion.Category, body);

        if (input.ParentReplyId is Guid parentId)
        {
            var parent = await dbContext.ForumReplies.AsNoTracking()
                .SingleOrDefaultAsync(r => r.Id == parentId && r.DiscussionId == id, cancellationToken)
                ?? throw new ForumException("Parent reply not found in this discussion.", StatusCodes.Status400BadRequest);
            var depth = await ComputeDepthAsync(parentId, cancellationToken) + 1;
            if (depth > MaxReplyDepth)
                throw new ForumException($"Replies can be nested up to {MaxReplyDepth} levels deep.", StatusCodes.Status400BadRequest);
        }

        var now = DateTimeOffset.UtcNow;
        var reply = new ForumReply
        {
            Id = Guid.NewGuid(),
            DiscussionId = id,
            ParentReplyId = input.ParentReplyId,
            AuthorUserId = actor.UserId,
            Body = body,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        dbContext.ForumReplies.Add(reply);
        discussion.LastActivityAtUtc = now;
        discussion.UpdatedAtUtc = now;

        AddAttachments(null, reply.Id, actor.UserId, ValidateAttachments(input.Attachments), now);

        notifications.NotifyReply(discussion, reply, actor.UserId, actor.DisplayName);
        await dbContext.SaveChangesAsync(cancellationToken);
        await notifications.NotifyMentionsAsync(body, id, actor.UserId, actor.DisplayName, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await BuildReplyViewAsync(actor, reply.Id, cancellationToken);
    }

    public async Task<ForumReplyView> UpdateReplyAsync(ForumActor actor, Guid id, Guid replyId, UpdateReplyInput input, CancellationToken cancellationToken)
    {
        var reply = await dbContext.ForumReplies
            .Include(r => r.Discussion).ThenInclude(d => d.Course)
            .SingleOrDefaultAsync(r => r.Id == replyId && r.DiscussionId == id, cancellationToken)
            ?? throw new ForumException("Reply not found.", StatusCodes.Status404NotFound);

        var canModerate = await CanModerateAsync(actor, reply.Discussion, cancellationToken);
        if (reply.AuthorUserId != actor.UserId && !canModerate)
            throw new ForumException("You can only edit your own replies.", StatusCodes.Status403Forbidden);
        if (reply.Discussion.IsLocked && !canModerate)
            throw new ForumException("This discussion is locked.", StatusCodes.Status409Conflict);

        var body = (input.Body ?? string.Empty).Trim();
        if (body.Length is < 2 or > 20000) throw new ForumException("Reply must be between 2 and 20000 characters.", StatusCodes.Status400BadRequest);
        dbContext.DiscussionContentHistories.Add(new DiscussionContentHistory
        {
            Id = Guid.NewGuid(),
            ReplyId = reply.Id,
            DiscussionId = reply.DiscussionId,
            ChangedByUserId = actor.UserId,
            PreviousContent = reply.Body,
            ChangeReason = "Reply edited",
            ChangedAtUtc = DateTimeOffset.UtcNow
        });
        reply.Body = body;
        reply.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await BuildReplyViewAsync(actor, reply.Id, cancellationToken);
    }

    public async Task DeleteReplyAsync(ForumActor actor, Guid id, Guid replyId, CancellationToken cancellationToken)
    {
        var reply = await dbContext.ForumReplies
            .Include(r => r.Discussion).ThenInclude(d => d.Course)
            .SingleOrDefaultAsync(r => r.Id == replyId && r.DiscussionId == id, cancellationToken)
            ?? throw new ForumException("Reply not found.", StatusCodes.Status404NotFound);

        var canModerate = await CanModerateAsync(actor, reply.Discussion, cancellationToken);
        if (reply.AuthorUserId != actor.UserId && !canModerate)
            throw new ForumException("You can only delete your own replies.", StatusCodes.Status403Forbidden);
        if (reply.Discussion.IsLocked && !canModerate)
            throw new ForumException("This discussion is locked.", StatusCodes.Status409Conflict);

        var removeIds = await CollectSubtreeAsync(id, replyId, cancellationToken);
        await RemoveRepliesCascadeAsync(removeIds, cancellationToken);
        var replies = await dbContext.ForumReplies.Where(r => removeIds.Contains(r.Id)).ToListAsync(cancellationToken);
        dbContext.ForumReplies.RemoveRange(replies);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<VoteResult> VoteDiscussionAsync(ForumActor actor, Guid id, int value, CancellationToken cancellationToken)
    {
        if (value is not (-1 or 1)) throw new ForumException("Vote value must be 1 or -1.", StatusCodes.Status400BadRequest);
        var discussion = await dbContext.ForumDiscussions.AsNoTracking()
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);
        if (!await CanViewAsync(actor, discussion, cancellationToken))
            throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);
        if (discussion.AuthorUserId == actor.UserId)
            throw new ForumException("You cannot vote on your own discussion.", StatusCodes.Status400BadRequest);

        return await ApplyVoteAsync(actor.UserId, discussionId: id, replyId: null, value, cancellationToken);
    }

    public async Task<VoteResult> VoteReplyAsync(ForumActor actor, Guid id, Guid replyId, int value, CancellationToken cancellationToken)
    {
        if (value is not (-1 or 1)) throw new ForumException("Vote value must be 1 or -1.", StatusCodes.Status400BadRequest);
        var reply = await dbContext.ForumReplies.AsNoTracking()
            .Include(r => r.Discussion).ThenInclude(d => d.Course)
            .SingleOrDefaultAsync(r => r.Id == replyId && r.DiscussionId == id, cancellationToken)
            ?? throw new ForumException("Reply not found.", StatusCodes.Status404NotFound);
        if (!await CanViewAsync(actor, reply.Discussion, cancellationToken))
            throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);
        if (reply.AuthorUserId == actor.UserId)
            throw new ForumException("You cannot vote on your own reply.", StatusCodes.Status400BadRequest);

        return await ApplyVoteAsync(actor.UserId, discussionId: null, replyId: replyId, value, cancellationToken);
    }

    public async Task SetPinAsync(ForumActor actor, Guid id, bool pinned, CancellationToken cancellationToken)
    {
        var discussion = await dbContext.ForumDiscussions
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);
        if (!await CanModerateAsync(actor, discussion, cancellationToken))
            throw new ForumException("You do not have permission to moderate this discussion.", StatusCodes.Status403Forbidden);
        discussion.IsPinned = pinned;
        discussion.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SetLockAsync(ForumActor actor, Guid id, bool locked, CancellationToken cancellationToken)
    {
        var discussion = await dbContext.ForumDiscussions
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);
        if (!await CanModerateAsync(actor, discussion, cancellationToken))
            throw new ForumException("You do not have permission to moderate this discussion.", StatusCodes.Status403Forbidden);
        discussion.IsLocked = locked;
        discussion.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ForumDiscussionDetail> MarkAnswerAsync(ForumActor actor, Guid id, Guid? replyId, CancellationToken cancellationToken)
    {
        var discussion = await dbContext.ForumDiscussions
            .Include(d => d.Course)
            .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ForumException("Discussion not found.", StatusCodes.Status404NotFound);

        var canModerate = await CanModerateAsync(actor, discussion, cancellationToken);
        var isAuthor = discussion.AuthorUserId == actor.UserId;
        if (!canModerate && !isAuthor)
            throw new ForumException("Only the author or a moderator can mark an answer.", StatusCodes.Status403Forbidden);

        if (replyId is Guid answerId)
        {
            var answer = await dbContext.ForumReplies
                .SingleOrDefaultAsync(r => r.Id == answerId && r.DiscussionId == id, cancellationToken)
                ?? throw new ForumException("Reply not found in this discussion.", StatusCodes.Status404NotFound);
            foreach (var existing in await dbContext.ForumReplies.Where(r => r.DiscussionId == id && r.IsAnswer).ToListAsync(cancellationToken))
                existing.IsAnswer = false;
            answer.IsAnswer = true;
            discussion.IsAnswered = true;
            discussion.AnsweredReplyId = answerId;
            discussion.AnsweredByUserId = actor.UserId;
            discussion.AnsweredAtUtc = DateTimeOffset.UtcNow;
            notifications.NotifyAnswer(discussion, answer, actor.DisplayName);
        }
        else
        {
            foreach (var existing in await dbContext.ForumReplies.Where(r => r.DiscussionId == id && r.IsAnswer).ToListAsync(cancellationToken))
                existing.IsAnswer = false;
            discussion.IsAnswered = false;
            discussion.AnsweredReplyId = null;
            discussion.AnsweredByUserId = null;
            discussion.AnsweredAtUtc = null;
        }

        discussion.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await BuildDetailAsync(actor, id, cancellationToken);
    }

    public Task ReportAsync(ForumActor actor, Guid id, ReportInput input, CancellationToken cancellationToken) =>
        ReportContentAsync(actor, discussionId: id, replyId: null, input, cancellationToken);

    public async Task ReportReplyAsync(ForumActor actor, Guid id, Guid replyId, ReportInput input, CancellationToken cancellationToken)
    {
        var exists = await dbContext.ForumReplies.AsNoTracking().AnyAsync(r => r.Id == replyId && r.DiscussionId == id, cancellationToken);
        if (!exists) throw new ForumException("Reply not found.", StatusCodes.Status404NotFound);
        await ReportContentAsync(actor, discussionId: id, replyId: replyId, input, cancellationToken);
    }

    public async Task<IReadOnlyList<TagCount>> GetTagsAsync(CancellationToken cancellationToken)
    {
        var tags = await dbContext.ForumDiscussions.AsNoTracking()
            .Where(d => d.Status == ContentStatus.Visible && d.Tags != string.Empty)
            .Select(d => d.Tags)
            .ToListAsync(cancellationToken);

        return tags
            .SelectMany(t => t.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .GroupBy(t => t, StringComparer.OrdinalIgnoreCase)
            .Select(g => new TagCount(g.Key, g.Count()))
            .OrderByDescending(t => t.Count)
            .Take(40)
            .ToList();
    }

    public static IReadOnlyList<string> GetCategories() => Enum.GetNames<DiscussionCategory>();

    private async Task ReportContentAsync(ForumActor actor, Guid? discussionId, Guid? replyId, ReportInput input, CancellationToken cancellationToken)
    {
        var details = (input.Details ?? string.Empty).Trim();
        if (details.Length > 2000) throw new ForumException("Report details must be 2000 characters or fewer.", StatusCodes.Status400BadRequest);

        var duplicate = await dbContext.ForumReports.AsNoTracking().AnyAsync(
            r => r.ReporterUserId == actor.UserId && r.DiscussionId == discussionId && r.ReplyId == replyId
                && r.Status == ReportStatus.Open, cancellationToken);
        if (duplicate)
            throw new ForumException("You have already reported this content and it is awaiting review.", StatusCodes.Status409Conflict);

        dbContext.ForumReports.Add(new ForumReport
        {
            Id = Guid.NewGuid(),
            ReporterUserId = actor.UserId,
            DiscussionId = discussionId,
            ReplyId = replyId,
            Reason = input.Reason,
            Details = details,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<VoteResult> ApplyVoteAsync(Guid userId, Guid? discussionId, Guid? replyId, int value, CancellationToken cancellationToken)
    {
        var existing = await dbContext.ForumVotes.SingleOrDefaultAsync(
            v => v.UserId == userId && v.DiscussionId == discussionId && v.ReplyId == replyId, cancellationToken);

        if (existing is null)
        {
            dbContext.ForumVotes.Add(new ForumVote
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                DiscussionId = discussionId,
                ReplyId = replyId,
                Value = value,
                CreatedAtUtc = DateTimeOffset.UtcNow
            });
        }
        else if (existing.Value == value)
        {
            dbContext.ForumVotes.Remove(existing);
        }
        else
        {
            existing.Value = value;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var score = discussionId is Guid did
            ? await dbContext.ForumVotes.Where(v => v.DiscussionId == did).SumAsync(v => (int?)v.Value, cancellationToken) ?? 0
            : await dbContext.ForumVotes.Where(v => v.ReplyId == replyId).SumAsync(v => (int?)v.Value, cancellationToken) ?? 0;
        var viewerVote = await dbContext.ForumVotes
            .Where(v => v.UserId == userId && v.DiscussionId == discussionId && v.ReplyId == replyId)
            .Select(v => (int?)v.Value)
            .SingleOrDefaultAsync(cancellationToken);
        return new VoteResult(score, viewerVote);
    }

    private async Task<int> ComputeDepthAsync(Guid replyId, CancellationToken cancellationToken)
    {
        var depth = 1;
        Guid? current = await dbContext.ForumReplies.AsNoTracking()
            .Where(r => r.Id == replyId).Select(r => r.ParentReplyId).SingleOrDefaultAsync(cancellationToken);
        while (current is Guid parentId && depth < 16)
        {
            depth++;
            current = await dbContext.ForumReplies.AsNoTracking()
                .Where(r => r.Id == parentId).Select(r => r.ParentReplyId).SingleOrDefaultAsync(cancellationToken);
        }
        return depth;
    }

    private async Task<List<Guid>> CollectSubtreeAsync(Guid discussionId, Guid rootReplyId, CancellationToken cancellationToken)
    {
        var all = await dbContext.ForumReplies.AsNoTracking()
            .Where(r => r.DiscussionId == discussionId)
            .Select(r => new { r.Id, r.ParentReplyId })
            .ToListAsync(cancellationToken);

        var children = all.Where(r => r.ParentReplyId != null)
            .GroupBy(r => r.ParentReplyId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(r => r.Id).ToList());

        var result = new List<Guid>();
        var stack = new Stack<Guid>();
        stack.Push(rootReplyId);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            result.Add(current);
            if (children.TryGetValue(current, out var kids))
            {
                foreach (var kid in kids) stack.Push(kid);
            }
        }
        return result;
    }

    private async Task RemoveRepliesCascadeAsync(IReadOnlyCollection<Guid> replyIds, CancellationToken cancellationToken)
    {
        if (replyIds.Count == 0) return;
        var votes = await dbContext.ForumVotes.Where(v => v.ReplyId != null && replyIds.Contains(v.ReplyId.Value)).ToListAsync(cancellationToken);
        dbContext.ForumVotes.RemoveRange(votes);
        var attachments = await dbContext.ForumAttachments.Where(a => a.ReplyId != null && replyIds.Contains(a.ReplyId.Value)).ToListAsync(cancellationToken);
        dbContext.ForumAttachments.RemoveRange(attachments);
        var reports = await dbContext.ForumReports.Where(r => r.ReplyId != null && replyIds.Contains(r.ReplyId.Value)).ToListAsync(cancellationToken);
        dbContext.ForumReports.RemoveRange(reports);
    }

    private async Task RemoveDiscussionCascadeAsync(Guid discussionId, CancellationToken cancellationToken)
    {
        var replyIds = await dbContext.ForumReplies.AsNoTracking()
            .Where(r => r.DiscussionId == discussionId).Select(r => r.Id).ToListAsync(cancellationToken);
        await RemoveRepliesCascadeAsync(replyIds, cancellationToken);

        var discussionVotes = await dbContext.ForumVotes.Where(v => v.DiscussionId == discussionId).ToListAsync(cancellationToken);
        dbContext.ForumVotes.RemoveRange(discussionVotes);
        var discussionAttachments = await dbContext.ForumAttachments.Where(a => a.DiscussionId == discussionId).ToListAsync(cancellationToken);
        dbContext.ForumAttachments.RemoveRange(discussionAttachments);
        var discussionReports = await dbContext.ForumReports.Where(r => r.DiscussionId == discussionId).ToListAsync(cancellationToken);
        dbContext.ForumReports.RemoveRange(discussionReports);
    }

    private async Task<ForumDiscussionDetail> BuildDetailAsync(ForumActor actor, Guid id, CancellationToken cancellationToken)
    {
        var discussion = await dbContext.ForumDiscussions.AsNoTracking()
            .Include(d => d.Author)
            .Include(d => d.Course)
            .SingleAsync(d => d.Id == id, cancellationToken);

        var canModerate = await CanModerateAsync(actor, discussion, cancellationToken);
        var canEdit = discussion.AuthorUserId == actor.UserId || canModerate;
        var canReply = discussion.Status == ContentStatus.Visible && !discussion.IsLocked
            && await CanViewAsync(actor, discussion, cancellationToken)
            && !await IsSuspendedAsync(actor.UserId, cancellationToken);

        var replies = await dbContext.ForumReplies.AsNoTracking()
            .Where(r => r.DiscussionId == id && r.Status == ContentStatus.Visible)
            .OrderBy(r => r.CreatedAtUtc)
            .Take(500)
            .Select(r => new { r.Id, r.ParentReplyId, r.Body, r.AuthorUserId, AuthorName = r.Author.FirstName + " " + r.Author.LastName, r.IsAnswer, r.CreatedAtUtc, r.UpdatedAtUtc })
            .ToListAsync(cancellationToken);

        var replyIds = replies.Select(r => r.Id).ToList();
        var scoreByReply = await dbContext.ForumVotes.AsNoTracking()
            .Where(v => v.ReplyId != null && replyIds.Contains(v.ReplyId.Value))
            .GroupBy(v => v.ReplyId!.Value)
            .Select(g => new { ReplyId = g.Key, Score = g.Sum(v => v.Value) })
            .ToDictionaryAsync(x => x.ReplyId, x => x.Score, cancellationToken);
        var viewerVotesByReply = await dbContext.ForumVotes.AsNoTracking()
            .Where(v => v.UserId == actor.UserId && v.ReplyId != null && replyIds.Contains(v.ReplyId.Value))
            .ToDictionaryAsync(v => v.ReplyId!.Value, v => v.Value, cancellationToken);

        var discussionScore = await dbContext.ForumVotes.AsNoTracking()
            .Where(v => v.DiscussionId == id).SumAsync(v => (int?)v.Value, cancellationToken) ?? 0;
        var viewerDiscussionVote = await dbContext.ForumVotes.AsNoTracking()
            .Where(v => v.DiscussionId == id && v.UserId == actor.UserId)
            .Select(v => (int?)v.Value).SingleOrDefaultAsync(cancellationToken);

        var instructorAuthorIds = await GetInstructorAuthorIdsAsync(discussion, replies.Select(r => r.AuthorUserId), cancellationToken);
        var attachmentsByTarget = await LoadAttachmentsAsync(replyIds, id, cancellationToken);
        var discussionAttachments = attachmentsByTarget.GetValueOrDefault(Guid.Empty) ?? new List<ForumAttachmentView>();

        var flat = replies.Select(r => new ForumReplyView(
            r.Id, r.ParentReplyId, r.Body, r.AuthorUserId, r.AuthorName,
            instructorAuthorIds.Contains(r.AuthorUserId), r.IsAnswer,
            scoreByReply.GetValueOrDefault(r.Id), viewerVotesByReply.GetValueOrDefault(r.Id),
            r.CreatedAtUtc, r.UpdatedAtUtc,
            r.AuthorUserId == actor.UserId || canModerate, canModerate,
            attachmentsByTarget.GetValueOrDefault(r.Id) ?? new List<ForumAttachmentView>(),
            new List<ForumReplyView>()))
            .ToList();

        var tree = BuildTree(flat);

        return new ForumDiscussionDetail(
            discussion.Id, discussion.Title, discussion.Body, discussion.AuthorUserId,
            $"{discussion.Author.FirstName} {discussion.Author.LastName}".Trim(),
            discussion.Category, discussion.CourseId, discussion.Course?.Title, discussion.LessonId,
            discussion.Tags, discussion.IsPinned, discussion.IsLocked, discussion.IsAnswered, discussion.AnsweredReplyId,
            discussionScore, viewerDiscussionVote, discussion.ViewCount,
            discussion.CreatedAtUtc, discussion.UpdatedAtUtc, discussion.LastActivityAtUtc,
            canEdit, canModerate, canReply, discussionAttachments, tree);
    }

    private async Task<ForumReplyView> BuildReplyViewAsync(ForumActor actor, Guid replyId, CancellationToken cancellationToken)
    {
        var reply = await dbContext.ForumReplies.AsNoTracking()
            .Include(r => r.Author)
            .Include(r => r.Discussion).ThenInclude(d => d.Course)
            .SingleAsync(r => r.Id == replyId, cancellationToken);
        var canModerate = await CanModerateAsync(actor, reply.Discussion, cancellationToken);
        var score = await dbContext.ForumVotes.AsNoTracking().Where(v => v.ReplyId == replyId).SumAsync(v => (int?)v.Value, cancellationToken) ?? 0;
        var viewerVote = await dbContext.ForumVotes.AsNoTracking().Where(v => v.ReplyId == replyId && v.UserId == actor.UserId).Select(v => (int?)v.Value).SingleOrDefaultAsync(cancellationToken);
        var instructor = await access.IsAuthorInstructorAsync(reply.AuthorUserId, reply.Discussion.CourseId, cancellationToken);
        var attachments = await LoadAttachmentsAsync(new[] { replyId }, Guid.Empty, cancellationToken);
        return new ForumReplyView(
            reply.Id, reply.ParentReplyId, reply.Body, reply.AuthorUserId,
            $"{reply.Author.FirstName} {reply.Author.LastName}".Trim(), instructor, reply.IsAnswer,
            score, viewerVote, reply.CreatedAtUtc, reply.UpdatedAtUtc,
            reply.AuthorUserId == actor.UserId || canModerate, canModerate,
            attachments.GetValueOrDefault(replyId) ?? new List<ForumAttachmentView>(),
            new List<ForumReplyView>());
    }

    private static IReadOnlyList<ForumReplyView> BuildTree(IReadOnlyList<ForumReplyView> flat)
    {
        var map = flat.ToDictionary(r => r.Id);
        foreach (var reply in Enumerable.Reverse(flat))
        {
            if (reply.ParentReplyId is Guid parentId && map.TryGetValue(parentId, out var parent))
            {
                var childNode = map[reply.Id];
                var children = new List<ForumReplyView>(parent.Children) { childNode };
                map[parentId] = parent with { Children = children };
            }
        }
        return flat
            .Where(r => r.ParentReplyId is null || !map.ContainsKey(r.ParentReplyId.Value))
            .Select(r => map[r.Id])
            .ToList();
    }

    private async Task<Dictionary<Guid, List<ForumAttachmentView>>> LoadAttachmentsAsync(IReadOnlyCollection<Guid> replyIds, Guid discussionId, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, List<ForumAttachmentView>>();
        var discussionAttachments = await dbContext.ForumAttachments.AsNoTracking()
            .Where(a => a.DiscussionId == discussionId && a.ReplyId == null)
            .Select(a => new ForumAttachmentView(a.Id, a.FileName, a.ContentType, a.SizeBytes, a.DataUrl))
            .ToListAsync(cancellationToken);
        if (discussionAttachments.Count > 0) result[Guid.Empty] = discussionAttachments;

        if (replyIds.Count > 0)
        {
            var replyAttachments = await dbContext.ForumAttachments.AsNoTracking()
                .Where(a => a.ReplyId != null && replyIds.Contains(a.ReplyId.Value))
                .Select(a => new { a.ReplyId, View = new ForumAttachmentView(a.Id, a.FileName, a.ContentType, a.SizeBytes, a.DataUrl) })
                .ToListAsync(cancellationToken);
            foreach (var group in replyAttachments.GroupBy(a => a.ReplyId!.Value))
                result[group.Key] = group.Select(a => a.View).ToList();
        }

        return result;
    }

    private async Task<HashSet<Guid>> GetInstructorAuthorIdsAsync(ForumDiscussion discussion, IEnumerable<Guid> authorIds, CancellationToken cancellationToken)
    {
        var ids = authorIds.Distinct().ToList();
        var result = new HashSet<Guid>();
        if (ids.Count == 0) return result;
        if (discussion.CourseId is Guid courseId)
        {
            var courseInstructor = await dbContext.Courses.AsNoTracking()
                .Where(c => c.Id == courseId).Select(c => (Guid?)c.InstructorUserId).SingleOrDefaultAsync(cancellationToken);
            if (courseInstructor is Guid ci) result.Add(ci);
        }
        var profileUsers = await dbContext.InstructorProfiles.AsNoTracking()
            .Where(p => p.UserId != null && ids.Contains(p.UserId.Value))
            .Select(p => p.UserId!.Value)
            .ToListAsync(cancellationToken);
        foreach (var id in profileUsers) result.Add(id);
        return result;
    }

    private async Task<HashSet<Guid>> GetModeratedCourseIdsAsync(ForumActor actor, CancellationToken cancellationToken)
    {
        if (actor.IsGlobalModerator)
            return await dbContext.Courses.AsNoTracking().Select(c => c.Id).ToHashSetAsync(cancellationToken);
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .Where(p => p.UserId == actor.UserId).Select(p => p.Id).SingleOrDefaultAsync(cancellationToken);
        if (profile == Guid.Empty) return new HashSet<Guid>();
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == profile)
            .Select(a => a.CourseId)
            .ToHashSetAsync(cancellationToken);
    }

    private async Task<List<Guid>> GetAccessibleCourseIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var courses = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.StudentUserId == userId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed)
                && (e.ExpiresAtUtc == null || e.ExpiresAtUtc > now))
            .Select(e => e.CourseId)
            .ToListAsync(cancellationToken);
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .Where(p => p.UserId == userId).Select(p => p.Id).SingleOrDefaultAsync(cancellationToken);
        if (profile != Guid.Empty)
        {
            courses.AddRange(await dbContext.InstructorCourseAssignments.AsNoTracking()
                .Where(a => a.InstructorProfileId == profile)
                .Select(a => a.CourseId)
                .ToListAsync(cancellationToken));
        }
        return courses.Distinct().ToList();
    }

    private async Task<bool> CanViewAsync(ForumActor actor, ForumDiscussion discussion, CancellationToken cancellationToken)
    {
        if (discussion.Status != ContentStatus.Visible && !actor.IsGlobalModerator) return false;
        if (discussion.CourseId is not Guid courseId) return true;
        return actor.IsGlobalModerator || await access.CanAccessCourseAsync(courseId, actor.UserId, cancellationToken);
    }

    private async Task<bool> CanModerateAsync(ForumActor actor, ForumDiscussion discussion, CancellationToken cancellationToken)
    {
        if (actor.IsGlobalModerator) return true;
        if (discussion.CourseId is not Guid courseId) return false;
        return await access.IsCourseInstructorAsync(courseId, actor.UserId, cancellationToken);
    }

    private async Task<bool> IsSuspendedAsync(Guid userId, CancellationToken cancellationToken) =>
        await dbContext.ForumPostingSuspensions.AsNoTracking().AnyAsync(
            s => s.UserId == userId && s.IsActive && s.SuspendedUntilUtc > DateTimeOffset.UtcNow, cancellationToken);

    private async Task<Guid?> ResolveCourseAsync(ForumActor actor, DiscussionCategory category, Guid? courseId, Guid? lessonId, CancellationToken cancellationToken)
    {
        var requiresCourse = category is DiscussionCategory.CourseQuestion or DiscussionCategory.LessonQuestion;
        if (requiresCourse && courseId is null)
            throw new ForumException("A course is required for course or lesson questions.", StatusCodes.Status400BadRequest);
        if (courseId is not Guid resolved) return null;

        if (!await access.CanAccessCourseAsync(resolved, actor.UserId, cancellationToken))
            throw new ForumException("You do not have access to that course.", StatusCodes.Status403Forbidden);

        if (lessonId is Guid lesson)
        {
            var belongs = await dbContext.CourseLessons.AsNoTracking().AnyAsync(l => l.Id == lesson && l.Section.CourseId == resolved, cancellationToken);
            if (!belongs) throw new ForumException("The lesson does not belong to the specified course.", StatusCodes.Status400BadRequest);
        }
        else if (category == DiscussionCategory.LessonQuestion)
        {
            throw new ForumException("A lesson is required for lesson questions.", StatusCodes.Status400BadRequest);
        }

        return resolved;
    }

    private void AddAttachments(Guid? discussionId, Guid? replyId, Guid uploaderId, IReadOnlyList<AttachmentInput> attachments, DateTimeOffset now)
    {
        foreach (var attachment in attachments)
        {
            dbContext.ForumAttachments.Add(new ForumAttachment
            {
                Id = Guid.NewGuid(),
                DiscussionId = discussionId,
                ReplyId = replyId,
                UploaderUserId = uploaderId,
                FileName = attachment.FileName,
                ContentType = attachment.ContentType,
                DataUrl = attachment.DataUrl,
                SizeBytes = attachment.DataUrl.Length,
                CreatedAtUtc = now
            });
        }
    }

    private static void EnsureNoPatientIdentifiers(DiscussionCategory category, string body)
    {
        if (category != DiscussionCategory.ClinicalCase) return;
        var identifiable = ForumSpamGuard.FindIdentifiablePatientInfo(body);
        if (identifiable is not null)
        {
            throw new ForumException(
                $"Clinical cases must not contain identifiable patient information (we detected {identifiable}). Please de-identify the case before posting.",
                StatusCodes.Status400BadRequest);
        }
    }

    private static string NormalizeTags(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags)) return string.Empty;
        var parts = tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => t.ToLowerInvariant())
            .Where(t => t.Length is >= 2 and <= 24)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(8);
        return string.Join(",", parts);
    }

    private static IReadOnlyList<AttachmentInput> ValidateAttachments(IReadOnlyList<AttachmentInput>? attachments)
    {
        if (attachments is null || attachments.Count == 0) return Array.Empty<AttachmentInput>();
        if (attachments.Count > MaxAttachments)
            throw new ForumException($"A maximum of {MaxAttachments} attachments is allowed.", StatusCodes.Status400BadRequest);
        foreach (var attachment in attachments)
        {
            if (string.IsNullOrWhiteSpace(attachment.DataUrl) || !attachment.DataUrl.StartsWith("data:", StringComparison.Ordinal))
                throw new ForumException("Attachments must be uploaded as data URLs.", StatusCodes.Status400BadRequest);
            if (attachment.DataUrl.Length > MaxAttachmentChars)
                throw new ForumException("Each attachment must be 1.5 MB or smaller.", StatusCodes.Status400BadRequest);
            if (string.IsNullOrWhiteSpace(attachment.FileName) || attachment.FileName.Length > 260)
                throw new ForumException("Attachment file names must be between 1 and 260 characters.", StatusCodes.Status400BadRequest);
        }
        return attachments;
    }
}