namespace AlphaMedicalAcademy.Server.Data;

public sealed class StudentDashboardSummary
{
    public Guid StudentUserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? TimeZone { get; set; }
    public int ActiveEnrollmentsCount { get; set; }
    public int CompletedCoursesCount { get; set; }
    public int PendingEnrollmentsCount { get; set; }
    public decimal TotalStudyHours { get; set; }
    public int LessonsCompletedCount { get; set; }
    public int CertificatesEarnedCount { get; set; }
    public int UnreadNotificationsCount { get; set; }
    public DateTimeOffset? LastActivityAtUtc { get; set; }
    public DateTimeOffset? LastCompletionAtUtc { get; set; }
}