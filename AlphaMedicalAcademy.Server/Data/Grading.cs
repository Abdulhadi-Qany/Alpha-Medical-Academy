namespace AlphaMedicalAcademy.Server.Data;

public enum GradeCategoryType
{
    Quiz,
    Exam,
    Assignment,
    Practical,
    Participation,
    Custom
}

public enum GradeScale
{
    Percentage,
    Letter,
    Gpa4
}

public enum GradeCompletionStatus
{
    InProgress,
    Completed,
    Failed,
    Exempt
}

public sealed class CourseGradingConfig
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    // Overall passing threshold for the course (0-100).
    public int PassingScorePercent { get; set; } = 70;

    public GradeScale GradeScale { get; set; } = GradeScale.Letter;

    // Penalty applied to late submissions (percentage points off the item score).
    public decimal LatePenaltyPercent { get; set; }

    // When true, a missing assessment counts as zero; when false it is excluded from the average.
    public bool MissingCountsAsZero { get; set; } = true;

    public bool AllowExemptions { get; set; } = true;

    public bool AllowRetakes { get; set; } = true;

    // When true the best attempt/score is used for retakes; otherwise the latest.
    public bool RetakeUsesBest { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;
}

public sealed class GradeCategory
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public string Name { get; set; } = string.Empty;

    public GradeCategoryType Type { get; set; }

    // Relative weight (percentage) of this category in the final grade.
    public decimal Weight { get; set; }

    public int Position { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;

    public ICollection<ManualAssessment> ManualAssessments { get; set; } = new List<ManualAssessment>();
}

// Instructor-defined assessment column (practical / participation / custom) that applies to all students.
public sealed class ManualAssessment
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid CategoryId { get; set; }

    public string Title { get; set; } = string.Empty;

    public decimal MaxMarks { get; set; } = 100;

    public int Position { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public GradeCategory Category { get; set; } = null!;

    public ICollection<ManualAssessmentScore> Scores { get; set; } = new List<ManualAssessmentScore>();
}

public sealed class ManualAssessmentScore
{
    public Guid Id { get; set; }

    public Guid ManualAssessmentId { get; set; }

    public Guid StudentUserId { get; set; }

    public decimal? ObtainedMarks { get; set; }

    public bool IsExempt { get; set; }

    public string? Feedback { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ManualAssessment Assessment { get; set; } = null!;
}

// Computed (and optionally manually adjusted) final grade for a student in a course.
public sealed class StudentCourseGrade
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid CourseId { get; set; }

    public decimal FinalPercentage { get; set; }

    public string? LetterGrade { get; set; }

    public decimal? GpaPoints { get; set; }

    public bool Passed { get; set; }

    public GradeCompletionStatus CompletionStatus { get; set; } = GradeCompletionStatus.InProgress;

    // Manual override (percentage points added on top of the computed value).
    public decimal ManualAdjustmentPercent { get; set; }

    public bool IsManuallyAdjusted { get; set; }

    public string? AdjustmentReason { get; set; }

    public DateTimeOffset ComputedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser Student { get; set; } = null!;

    public Course Course { get; set; } = null!;

    public ICollection<GradeAdjustmentAudit> AuditHistory { get; set; } = new List<GradeAdjustmentAudit>();
}

public sealed class GradeAdjustmentAudit
{
    public Guid Id { get; set; }

    public Guid StudentCourseGradeId { get; set; }

    public Guid AdjustedByUserId { get; set; }

    public decimal OldPercentage { get; set; }

    public decimal NewPercentage { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public StudentCourseGrade StudentCourseGrade { get; set; } = null!;
}