namespace AlphaMedicalAcademy.Server.Data;

public sealed class StudentRecentActivity
{
    public Guid ActivityId { get; set; }
    public Guid StudentUserId { get; set; }
    public string ActivityType { get; set; } = string.Empty; // LessonProgress, LessonCompletion, AssessmentAttempt, ExamAttempt, QuizAttempt, AssignmentSubmission, LiveClassAttendance
    public string Title { get; set; } = string.Empty;
    public string SectionTitle { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public Guid CourseId { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string Metadata { get; set; } = string.Empty; // JSON
}