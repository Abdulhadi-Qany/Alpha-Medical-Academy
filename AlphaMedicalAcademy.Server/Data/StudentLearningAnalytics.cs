namespace AlphaMedicalAcademy.Server.Data;

public sealed class StudentLearningAnalytics
{
    public Guid StudentUserId { get; set; }
    public DateTime WeekStart { get; set; }
    public double StudyMinutes { get; set; }
    public int LessonsCompleted { get; set; }
    public int AssessmentsAttempted { get; set; }
    public int AssessmentsPassed { get; set; }
    public int ExamsAttempted { get; set; }
    public int ExamsPassed { get; set; }
    public int QuizzesAttempted { get; set; }
    public int QuizzesPassed { get; set; }
    public int AssignmentsSubmitted { get; set; }
    public int AssignmentsGraded { get; set; }
    public int LiveClassesAttended { get; set; }
    public int StudySessionsCompleted { get; set; }
    public int ActiveDaysCount { get; set; }
}