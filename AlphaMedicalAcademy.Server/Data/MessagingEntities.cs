namespace AlphaMedicalAcademy.Server.Data;

public enum ConversationKind
{
    Direct = 0,
    Support = 1
}

public enum MessageStatus
{
    Sent = 0,
    Edited = 1,
    Retracted = 2
}

public enum MessageReportStatus
{
    Open = 0,
    UnderReview = 1,
    Dismissed = 2,
    Actioned = 3
}

public enum MessageReportReason
{
    Spam = 0,
    Harassment = 1,
    InappropriateContent = 2,
    SharingPrivateInfo = 3,
    Other = 4
}

public sealed class MessageConversation
{
    public Guid Id { get; set; }

    public ConversationKind Kind { get; set; } = ConversationKind.Direct;

    public string? Subject { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? CourseId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset LastMessageAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser CreatedBy { get; set; } = null!;

    public Course? Course { get; set; }

    public ICollection<MessageParticipant> Participants { get; set; } = new List<MessageParticipant>();

    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public sealed class MessageParticipant
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Guid UserId { get; set; }

    public bool IsArchived { get; set; }

    public bool IsPinned { get; set; }

    public bool IsMuted { get; set; }

    public DateTimeOffset? ArchivedAtUtc { get; set; }

    public DateTimeOffset? LastReadAtUtc { get; set; }

    public DateTimeOffset JoinedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public MessageConversation Conversation { get; set; } = null!;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class Message
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Guid SenderUserId { get; set; }

    public string Body { get; set; } = string.Empty;

    public MessageStatus Status { get; set; } = MessageStatus.Sent;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? EditedAtUtc { get; set; }

    public DateTimeOffset? RetractedAtUtc { get; set; }

    public MessageConversation Conversation { get; set; } = null!;

    public ApplicationUser Sender { get; set; } = null!;

    public ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
}

public sealed class MessageAttachment
{
    public Guid Id { get; set; }

    public Guid MessageId { get; set; }

    public Guid UploaderUserId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string DataUrl { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Message Message { get; set; } = null!;

    public ApplicationUser Uploader { get; set; } = null!;
}

public sealed class MessageBlock
{
    public Guid Id { get; set; }

    public Guid BlockerUserId { get; set; }

    public Guid BlockedUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Blocker { get; set; } = null!;

    public ApplicationUser BlockedUser { get; set; } = null!;
}

public sealed class MessageReport
{
    public Guid Id { get; set; }

    public Guid ReporterUserId { get; set; }

    public Guid ConversationId { get; set; }

    public Guid? MessageId { get; set; }

    public MessageReportReason Reason { get; set; }

    public string Details { get; set; } = string.Empty;

    public MessageReportStatus Status { get; set; } = MessageReportStatus.Open;

    public string? ResolutionNotes { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Reporter { get; set; } = null!;

    public ApplicationUser? ReviewedBy { get; set; }

    public MessageConversation Conversation { get; set; } = null!;

    public Message? Message { get; set; }
}

public sealed class InstructorCommunicationSettings
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public bool StudentMessagesEnabled { get; set; } = true;
    public bool ReadReceiptsEnabled { get; set; } = true;
    public bool InAppNotificationsEnabled { get; set; } = true;
    public bool EmailNotificationsEnabled { get; set; }
    public string NotificationFrequency { get; set; } = "Immediate";
    public string DefaultAnnouncementTimezone { get; set; } = "UTC";
    public AnnouncementPriority DefaultAnnouncementPriority { get; set; } = AnnouncementPriority.Normal;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public InstructorProfile InstructorProfile { get; set; } = null!;
}

public sealed class InstructorCommunicationAuditEvent
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid? ReferenceId { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public InstructorProfile InstructorProfile { get; set; } = null!;
}