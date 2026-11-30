using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Services.Community;

public sealed record ForumActor(Guid UserId, bool IsGlobalModerator, string DisplayName);

public sealed record AttachmentInput(string FileName, string ContentType, string DataUrl);

public sealed record CreateDiscussionInput(
    string Title,
    string Body,
    DiscussionCategory Category,
    Guid? CourseId,
    Guid? LessonId,
    string? Tags,
    IReadOnlyList<AttachmentInput>? Attachments);

public sealed record UpdateDiscussionInput(string Title, string Body, string? Tags);

public sealed record AddReplyInput(string Body, Guid? ParentReplyId, IReadOnlyList<AttachmentInput>? Attachments);

public sealed record UpdateReplyInput(string Body);

public sealed record ReportInput(ReportReason Reason, string? Details);

public sealed record ForumAttachmentView(Guid Id, string FileName, string ContentType, long SizeBytes, string DataUrl);

public sealed record ForumReplyView(
    Guid Id,
    Guid? ParentReplyId,
    string Body,
    Guid AuthorUserId,
    string AuthorName,
    bool IsInstructor,
    bool IsAnswer,
    int Score,
    int? ViewerVote,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    bool CanEdit,
    bool CanModerate,
    IReadOnlyList<ForumAttachmentView> Attachments,
    IReadOnlyList<ForumReplyView> Children);

public sealed record ForumDiscussionListItem(
    Guid Id,
    string Title,
    string Body,
    Guid AuthorUserId,
    string AuthorName,
    DiscussionCategory Category,
    Guid? CourseId,
    string? CourseTitle,
    Guid? LessonId,
    string Tags,
    bool IsPinned,
    bool IsLocked,
    bool IsAnswered,
    int ReplyCount,
    int Score,
    int ViewCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset LastActivityAtUtc,
    bool CanEdit,
    bool CanModerate);

public sealed record ForumDiscussionDetail(
    Guid Id,
    string Title,
    string Body,
    Guid AuthorUserId,
    string AuthorName,
    DiscussionCategory Category,
    Guid? CourseId,
    string? CourseTitle,
    Guid? LessonId,
    string Tags,
    bool IsPinned,
    bool IsLocked,
    bool IsAnswered,
    Guid? AnsweredReplyId,
    int Score,
    int? ViewerVote,
    int ViewCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset LastActivityAtUtc,
    bool CanEdit,
    bool CanModerate,
    bool CanReply,
    IReadOnlyList<ForumAttachmentView> Attachments,
    IReadOnlyList<ForumReplyView> Replies);

public sealed record ForumDiscussionPage(
    IReadOnlyList<ForumDiscussionListItem> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record VoteResult(int Score, int? ViewerVote);

public sealed record TagCount(string Tag, int Count);

public sealed class ForumException(string title, int status) : Exception(title)
{
    public int Status { get; } = status;
    public string Title { get; } = title;
}