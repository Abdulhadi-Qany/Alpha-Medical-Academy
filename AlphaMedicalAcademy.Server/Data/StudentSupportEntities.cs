namespace AlphaMedicalAcademy.Server.Data;

public enum StudentNoteVisibility
{
    PrivateInstructor,
    CourseTeam
}

public enum StudentFollowUpStatus
{
    Open,
    InProgress,
    Completed,
    Cancelled
}

public enum StudentRiskLevel
{
    Low,
    Medium,
    High,
    Critical
}

public enum StudentSupportActivityType
{
    AcademicNote,
    FollowUp,
    Communication,
    EnrollmentAction,
    Review,
    Intervention
}

public enum StudentFollowUpPriority
{
    Low,
    Normal,
    High,
    Urgent
}

public enum StudentRiskResolutionStatus
{
    Open,
    Reviewed,
    Resolved,
    Reopened
}

public sealed class StudentAcademicNote
{
    public Guid Id { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid CourseId { get; set; }
    public Guid InstructorUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = "General Academic Note";
    public Guid? RelatedLessonId { get; set; }
    public Guid? RelatedAssessmentId { get; set; }
    public DateTimeOffset? FollowUpAtUtc { get; set; }
    public bool IsArchived { get; set; }
    public StudentNoteVisibility Visibility { get; set; } = StudentNoteVisibility.PrivateInstructor;
    public bool IsPinned { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ApplicationUser Instructor { get; set; } = null!;
}

public sealed class StudentFollowUpTask
{
    public Guid Id { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid CourseId { get; set; }
    public Guid InstructorUserId { get; set; }
    public Guid? AssignedToInstructorUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public StudentFollowUpPriority Priority { get; set; } = StudentFollowUpPriority.Normal;
    public StudentFollowUpStatus Status { get; set; } = StudentFollowUpStatus.Open;
    public DateTimeOffset? DueAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ApplicationUser Instructor { get; set; } = null!;
}

public sealed class StudentRiskIndicator
{
    public Guid Id { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid CourseId { get; set; }
    public StudentRiskLevel RiskLevel { get; set; } = StudentRiskLevel.Low;
    public decimal ProgressPercent { get; set; }
    public decimal? AverageGrade { get; set; }
    public int InactiveDays { get; set; }
    public int PendingAssignments { get; set; }
    public int MissedLiveClasses { get; set; }
    public string ReasonsJson { get; set; } = "[]";
    public DateTimeOffset CalculatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public StudentRiskResolutionStatus ResolutionStatus { get; set; } = StudentRiskResolutionStatus.Open;
    public DateTimeOffset? ResolvedAtUtc { get; set; }
    public string? ResolutionNote { get; set; }
    public ApplicationUser Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ApplicationUser? ReviewedBy { get; set; }
}

public sealed class StudentSupportActivity
{
    public Guid Id { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid CourseId { get; set; }
    public Guid InstructorUserId { get; set; }
    public StudentSupportActivityType ActivityType { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? Details { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser Student { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ApplicationUser Instructor { get; set; } = null!;
}

public sealed class StudentEnrollmentActionLog
{
    public Guid Id { get; set; }
    public Guid EnrollmentId { get; set; }
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? Note { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Enrollment Enrollment { get; set; } = null!;
    public ApplicationUser Actor { get; set; } = null!;
}

public sealed class StudentCommunicationReference
{
    public Guid Id { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid? CourseId { get; set; }
    public Guid InstructorUserId { get; set; }
    public Guid? ConversationId { get; set; }
    public string Channel { get; set; } = "InApp";
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTimeOffset SentAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ApplicationUser Student { get; set; } = null!;
    public Course? Course { get; set; }
    public ApplicationUser Instructor { get; set; } = null!;
}

public sealed class StudentAttendanceCorrection
{
    public Guid Id { get; set; }
    public Guid AttendanceId { get; set; }
    public Guid CourseId { get; set; }
    public Guid StudentUserId { get; set; }
    public Guid InstructorUserId { get; set; }
    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CorrectedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public LiveClassAttendee Attendance { get; set; } = null!;
    public Course Course { get; set; } = null!;
    public ApplicationUser Student { get; set; } = null!;
    public ApplicationUser Instructor { get; set; } = null!;
}
