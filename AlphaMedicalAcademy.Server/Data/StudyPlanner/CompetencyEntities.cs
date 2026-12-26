using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaMedicalAcademy.Server.Data.StudyPlanner;

public enum CompetencyDomain
{
    MedicalKnowledge = 0,
    PatientCare = 1,
    PracticeBasedLearning = 2,
    InterpersonalCommunication = 3,
    Professionalism = 4,
    SystemsBasedPractice = 5,
    ClinicalSkills = 6,
    DiagnosticReasoning = 7,
    TherapeuticManagement = 8,
    PreventiveMedicine = 9,
    EmergencyCare = 10,
    ProceduralSkills = 11,
    EthicsLegal = 12,
    CulturalCompetency = 13,
    QualityImprovement = 14,
    InterprofessionalCollaboration = 15,
    TechnologyInformatics = 16,
    Leadership = 17,
    Teaching = 18,
    Research = 19
}

public enum CompetencyLevel
{
    Novice = 0,
    AdvancedBeginner = 1,
    Competent = 2,
    Proficient = 3,
    Expert = 4
}

public enum CompetencyAssessmentMethod
{
    DirectObservation = 0,
    CaseDiscussion = 1,
    Simulation = 2,
    WrittenExam = 3,
    OSCE = 4,
    PortfolioReview = 5,
    PeerAssessment = 6,
    PatientFeedback = 7,
    SelfAssessment = 8,
    ChartReview = 9,
    ProcedureLog = 10
}

public sealed class CompetencyFramework
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Version { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Competency> Competencies { get; set; } = new List<Competency>();
}

public sealed class Competency
{
    public Guid Id { get; set; }

    public Guid FrameworkId { get; set; }

    public Guid? ParentCompetencyId { get; set; }

    [Required]
    [MaxLength(300)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public CompetencyDomain Domain { get; set; }

    public int Order { get; set; } = 0;

    public bool IsRequired { get; set; } = true;

    public int MinAssessmentsRequired { get; set; } = 1;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(FrameworkId))]
    public CompetencyFramework Framework { get; set; } = null!;

    [ForeignKey(nameof(ParentCompetencyId))]
    public Competency? ParentCompetency { get; set; }

    public ICollection<Competency> SubCompetencies { get; set; } = new List<Competency>();

    public ICollection<CompetencyAssessment> Assessments { get; set; } = new List<CompetencyAssessment>();

    public ICollection<StudentCompetencyProgress> StudentProgress { get; set; } = new List<StudentCompetencyProgress>();
}

public sealed class CompetencyAssessment
{
    public Guid Id { get; set; }

    public Guid CompetencyId { get; set; }

    [Required]
    [MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public CompetencyAssessmentMethod Method { get; set; }

    public CompetencyLevel ExpectedLevel { get; set; } = CompetencyLevel.Competent;

    public int Weight { get; set; } = 1;

    public bool IsFormative { get; set; } = true;

    public DateTimeOffset? AvailableFromUtc { get; set; }

    public DateTimeOffset? AvailableToUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(CompetencyId))]
    public Competency Competency { get; set; } = null!;

    public ICollection<StudentCompetencyAssessment> StudentAssessments { get; set; } = new List<StudentCompetencyAssessment>();
}

public sealed class StudentCompetencyProgress
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid CompetencyId { get; set; }

    public CompetencyLevel CurrentLevel { get; set; } = CompetencyLevel.Novice;

    public double OverallScore { get; set; } = 0;

    public int AssessmentsCompleted { get; set; } = 0;

    public int AssessmentsRequired { get; set; } = 0;

    public DateTimeOffset? LastAssessedAtUtc { get; set; }

    public DateTimeOffset? AchievedAtUtc { get; set; }

    public bool IsAchieved => CurrentLevel >= CompetencyLevel.Competent && AssessmentsCompleted >= AssessmentsRequired;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudentUserId))]
    public ApplicationUser Student { get; set; } = null!;

    [ForeignKey(nameof(CompetencyId))]
    public Competency Competency { get; set; } = null!;

    public ICollection<StudentCompetencyAssessment> Assessments { get; set; } = new List<StudentCompetencyAssessment>();
}

public sealed class StudentCompetencyAssessment
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid CompetencyId { get; set; }

    public Guid AssessmentId { get; set; }

    public Guid AssessedByUserId { get; set; }

    public CompetencyLevel AssessedLevel { get; set; }

    public double Score { get; set; }

    [MaxLength(2000)]
    public string Feedback { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Evidence { get; set; } = string.Empty;

    public DateTimeOffset AssessedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudentUserId))]
    public ApplicationUser Student { get; set; } = null!;

    [ForeignKey(nameof(CompetencyId))]
    public Competency Competency { get; set; } = null!;

    [ForeignKey(nameof(AssessmentId))]
    public CompetencyAssessment Assessment { get; set; } = null!;

    [ForeignKey(nameof(AssessedByUserId))]
    public ApplicationUser AssessedBy { get; set; } = null!;
}

public sealed class CompetencyMilestone
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    [Required]
    [MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public CompetencyDomain Domain { get; set; }

    public CompetencyLevel TargetLevel { get; set; }

    public DateTimeOffset TargetDateUtc { get; set; }

    public DateTimeOffset? AchievedAtUtc { get; set; }

    public bool IsCompleted => AchievedAtUtc.HasValue;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudentUserId))]
    public ApplicationUser Student { get; set; } = null!;
}