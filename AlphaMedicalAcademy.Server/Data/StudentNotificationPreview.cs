namespace AlphaMedicalAcademy.Server.Data;

public sealed class StudentNotificationPreview
{
    public Guid StudentUserId { get; set; }
    public int UnreadCount { get; set; }
    public int TotalCount { get; set; }
    public DateTimeOffset? LatestUnreadAtUtc { get; set; }
    public DateTimeOffset LatestAtUtc { get; set; }
}