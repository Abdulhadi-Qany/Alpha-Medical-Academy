using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AlphaMedicalAcademy.Server.Data.StudyPlanner;

public enum CaseStatus
{
    Draft = 0,
    Submitted = 1,
    UnderReview = 2,
    Approved = 3,
    Rejected = 4,
    Published = 5
}

public enum CaseSpecialty
{
    InternalMedicine = 0,
    Surgery = 1,
    Pediatrics = 2,
    ObstetricsGynecology = 3,
    Psychiatry = 4,
    EmergencyMedicine = 5,
    Cardiology = 6,
    Neurology = 7,
    Oncology = 8,
    Radiology = 9,
    Pathology = 10,
    Anesthesiology = 11,
    Dermatology = 12,
    Orthopedics = 13,
    Ophthalmology = 14,
    ENT = 15,
    Urology = 16,
    Other = 99
}

public sealed class ClinicalCase
{
    public Guid Id { get; set; }

    public Guid StudentUserId { get; set; }

    public Guid? CourseId { get; set; }

    [Required]
    [MaxLength(300)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string PatientInitials { get; set; } = string.Empty;

    public int PatientAge { get; set; }

    [Required]
    [MaxLength(20)]
    public string PatientGender { get; set; } = string.Empty;

    public CaseSpecialty Specialty { get; set; } = CaseSpecialty.Other;

    [MaxLength(500)]
    public string ChiefComplaint { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string HistoryOfPresentIllness { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string PastMedicalHistory { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Medications { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Allergies { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string FamilyHistory { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string SocialHistory { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string ReviewOfSystems { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string PhysicalExamination { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string Assessment { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string DifferentialDiagnosis { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string Plan { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string FollowUp { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string Reflection { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Tags { get; set; } = string.Empty;

    public CaseStatus Status { get; set; } = CaseStatus.Draft;

    public DateTimeOffset? SubmittedAtUtc { get; set; }

    public Guid? ReviewedByUserId { get; set; }

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    [MaxLength(2000)]
    public string ReviewerComments { get; set; } = string.Empty;

    public bool IsAnonymized { get; set; } = true;

    public bool AllowPeerReview { get; set; } = false;

    public int ViewCount { get; set; } = 0;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(StudentUserId))]
    public ApplicationUser Student { get; set; } = null!;

    [ForeignKey(nameof(CourseId))]
    public Course? Course { get; set; }

    [ForeignKey(nameof(ReviewedByUserId))]
    public ApplicationUser? ReviewedBy { get; set; }

    public ICollection<ClinicalCaseAttachment> Attachments { get; set; } = new List<ClinicalCaseAttachment>();
    public ICollection<ClinicalCaseComment> Comments { get; set; } = new List<ClinicalCaseComment>();
}

public sealed class ClinicalCaseAttachment
{
    public Guid Id { get; set; }

    public Guid ClinicalCaseId { get; set; }

    [Required]
    [MaxLength(500)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    [Required]
    [MaxLength(2048)]
    public string StoragePath { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public DateTimeOffset UploadedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(ClinicalCaseId))]
    public ClinicalCase ClinicalCase { get; set; } = null!;
}

public sealed class ClinicalCaseComment
{
    public Guid Id { get; set; }

    public Guid ClinicalCaseId { get; set; }

    public Guid AuthorUserId { get; set; }

    [Required]
    [MaxLength(3000)]
    public string Content { get; set; } = string.Empty;

    public bool IsInstructorFeedback { get; set; } = false;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(ClinicalCaseId))]
    public ClinicalCase ClinicalCase { get; set; } = null!;

    [ForeignKey(nameof(AuthorUserId))]
    public ApplicationUser Author { get; set; } = null!;
}