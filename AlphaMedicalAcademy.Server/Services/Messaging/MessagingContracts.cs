using AlphaMedicalAcademy.Server.Data;

namespace AlphaMedicalAcademy.Server.Services.Messaging;

public sealed record MessagingActor(Guid UserId, bool CanManage, string DisplayName);

public sealed record MessageAttachmentInput(string FileName, string ContentType, string DataUrl);

public sealed record SendMessageInput(string Body, IReadOnlyList<MessageAttachmentInput>? Attachments);

public sealed record EditMessageInput(string Body);

public sealed record CreateConversationInput(Guid RecipientUserId, string? Subject, ConversationKind Kind, Guid? CourseId = null);

public sealed record MessageAttachmentView(Guid Id, string FileName, string ContentType, long SizeBytes, string DataUrl);

public sealed record MessageView(
    Guid Id,
    Guid ConversationId,
    Guid SenderUserId,
    string SenderName,
    string Body,
    MessageStatus Status,
    bool IsRead,
    bool CanEdit,
    bool CanRetract,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? EditedAtUtc,
    IReadOnlyList<MessageAttachmentView> Attachments);

public sealed record ConversationListItem(
    Guid Id,
    ConversationKind Kind,
    string? Subject,
    Guid OtherUserId,
    string OtherName,
    string? LastMessagePreview,
    DateTimeOffset? LastMessageAtUtc,
    int UnreadCount,
    bool IsArchived,
    DateTimeOffset CreatedAtUtc);

public sealed record ConversationDetail(
    Guid Id,
    ConversationKind Kind,
    string? Subject,
    bool IsArchived,
    IReadOnlyList<ConversationParticipantView> Participants,
    IReadOnlyList<MessageView> Messages,
    bool HasMore);

public sealed record ConversationParticipantView(Guid UserId, string Name, bool IsBlocked);

public sealed record ConversationPage(IReadOnlyList<ConversationListItem> Items, int Page, int PageSize, int TotalCount);

public sealed record UnreadCount(int Count);

public sealed record BlockView(Guid Id, Guid BlockedUserId, string BlockedUserName, DateTimeOffset CreatedAtUtc);

public sealed class MessagingException(string title, int status) : Exception(title)
{
    public int Status { get; } = status;
    public string Title { get; } = title;
}