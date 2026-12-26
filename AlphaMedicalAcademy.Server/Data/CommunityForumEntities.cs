namespace AlphaMedicalAcademy.Server.Data;

public enum DiscussionCategory
{
    General = 0,
    CourseQuestion = 1,
    LessonQuestion = 2,
    ClinicalCase = 3,
    StudyGroup = 4,
    Announcement = 5,
    TechnicalSupport = 6
}

public enum ContentStatus
{
    Visible = 0,
    Hidden = 1,
    Removed = 2
}

public enum ReportReason
{
    Spam = 0,
    Abusive = 1,
    MisleadingMedical = 2,
    UnsafeClinicalAdvice = 3,
    IdentifiablePatientInfo = 4,
    OffTopic = 5,
    Other = 6
}

public enum ReportStatus
{
    Open = 0,
    UnderReview = 1,
    Dismissed = 2,
    Actioned = 3
}

public enum ModerationActionType
{
    Warn = 0,
    Hide = 1,
    Remove = 2,
    SuspendPosting = 3,
    Reinstate = 4,
    MarkAnswer = 5,
    Pin = 6,
    Lock = 7
}

public sealed class ForumDiscussion
{
    public Guid Id { get; set; }

    public Guid AuthorUserId { get; set; }

    public Guid? CourseId { get; set; }

    public Guid? LessonId { get; set; }

    public DiscussionCategory Category { get; set; } = DiscussionCategory.General;

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string Tags { get; set; } = string.Empty;

    public bool IsPinned { get; set; }

    public bool IsLocked { get; set; }

    public bool IsAnswered { get; set; }

    public Guid? AnsweredReplyId { get; set; }

    public Guid? AnsweredByUserId { get; set; }

    public DateTimeOffset? AnsweredAtUtc { get; set; }

    public ContentStatus Status { get; set; } = ContentStatus.Visible;

    public int ViewCount { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset LastActivityAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Author { get; set; } = null!;

    public Course? Course { get; set; }

    public CourseLesson? Lesson { get; set; }

    public ICollection<ForumReply> Replies { get; set; } = new List<ForumReply>();

    public ICollection<ForumVote> Votes { get; set; } = new List<ForumVote>();

    public ICollection<ForumAttachment> Attachments { get; set; } = new List<ForumAttachment>();
}

public sealed class ForumReply
{
    public Guid Id { get; set; }

    public Guid DiscussionId { get; set; }

    public Guid? ParentReplyId { get; set; }

    public Guid AuthorUserId { get; set; }

    public string Body { get; set; } = string.Empty;

    public bool IsAnswer { get; set; }

    public ContentStatus Status { get; set; } = ContentStatus.Visible;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ForumDiscussion Discussion { get; set; } = null!;

    public ForumReply? ParentReply { get; set; }

    public ApplicationUser Author { get; set; } = null!;

    public ICollection<ForumVote> Votes { get; set; } = new List<ForumVote>();

    public ICollection<ForumAttachment> Attachments { get; set; } = new List<ForumAttachment>();
}

public sealed class ForumVote
{
    public Guid Id { get; set; }

    public Guid? DiscussionId { get; set; }

    public Guid? ReplyId { get; set; }

    public Guid UserId { get; set; }

    public int Value { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ForumDiscussion? Discussion { get; set; }

    public ForumReply? Reply { get; set; }

    public ApplicationUser User { get; set; } = null!;
}

public sealed class ForumAttachment
{
    public Guid Id { get; set; }

    public Guid? DiscussionId { get; set; }

    public Guid? ReplyId { get; set; }

    public Guid UploaderUserId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string DataUrl { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ForumDiscussion? Discussion { get; set; }

    public ForumReply? Reply { get; set; }

    public ApplicationUser Uploader { get; set; } = null!;
}

public sealed class ForumReport
{
    public Guid Id { get; set; }

    public Guid ReporterUserId { get; set; }

    public Guid? DiscussionId { get; set; }

    public Guid? ReplyId { get; set; }

    public ReportReason Reason { get; set; }

    public string Details { get; set; } = string.Empty;

    public ReportStatus Status { get; set; } = ReportStatus.Open;

    public string? ResolutionNotes { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Reporter { get; set; } = null!;

    public ApplicationUser? ReviewedBy { get; set; }

    public ForumDiscussion? Discussion { get; set; }

    public ForumReply? Reply { get; set; }
}

public sealed class ForumModerationAction
{
    public Guid Id { get; set; }

    public Guid? TargetUserId { get; set; }

    public Guid? DiscussionId { get; set; }

    public Guid? ReplyId { get; set; }

    public Guid ModeratorUserId { get; set; }

    public ModerationActionType Action { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Moderator { get; set; } = null!;

    public ApplicationUser? TargetUser { get; set; }
}

public sealed class ForumPostingSuspension
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid IssuedByUserId { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset SuspendedUntilUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LiftedAtUtc { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public ApplicationUser IssuedBy { get; set; } = null!;
}

public sealed class CourseCommunitySettings
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public bool DiscussionsEnabled { get; set; } = true;
    public bool QuestionsEnabled { get; set; } = true;
    public bool StudentTopicsEnabled { get; set; } = true;
    public bool StudentRepliesEnabled { get; set; } = true;
    public bool AttachmentsEnabled { get; set; } = true;
    public bool ReactionsEnabled { get; set; } = true;
    public bool ApprovalRequired { get; set; }
    public string DiscussionGuidelines { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course Course { get; set; } = null!;
}

public sealed class CommunityCategory
{
    public Guid Id { get; set; }
    public Guid? CourseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "MessagesSquare";
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Course? Course { get; set; }
}

public sealed class DiscussionContentHistory
{
    public Guid Id { get; set; }
    public Guid? DiscussionId { get; set; }
    public Guid? ReplyId { get; set; }
    public Guid ChangedByUserId { get; set; }
    public string PreviousContent { get; set; } = string.Empty;
    public string ChangeReason { get; set; } = string.Empty;
    public DateTimeOffset ChangedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ForumDiscussion? Discussion { get; set; }
    public ForumReply? Reply { get; set; }
    public ApplicationUser ChangedBy { get; set; } = null!;
}