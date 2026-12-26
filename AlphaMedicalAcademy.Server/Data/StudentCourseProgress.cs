namespace AlphaMedicalAcademy.Server.Data;

public sealed class StudentCourseProgress
{
    public Guid StudentUserId { get; set; }
    public Guid CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public string CourseSlug { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public EnrollmentStatus EnrollmentStatus { get; set; }
    public DateTimeOffset EnrolledAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public DateTimeOffset? ExpiresAtUtc { get; set; }
    public int TotalSections { get; set; }
    public int TotalLessons { get; set; }
    public int RequiredLessons { get; set; }
    public int CompletedLessons { get; set; }
    public int InProgressLessons { get; set; }
    public int TotalLessonAssessments { get; set; }
    public int PassedLessonAssessments { get; set; }
    public int TotalExams { get; set; }
    public int PassedExams { get; set; }
    public int TotalQuizzes { get; set; }
    public int PassedQuizzes { get; set; }
    public int TotalAssignments { get; set; }
    public int SubmittedAssignments { get; set; }
    public int GradedAssignments { get; set; }
    public decimal LessonCompletionPercent { get; set; }
    public decimal? CurrentGradePercent { get; set; }
    public string? LetterGrade { get; set; }
    public bool? CoursePassed { get; set; }
    public GradeReleaseStatus? GradeReleaseStatus { get; set; }
}