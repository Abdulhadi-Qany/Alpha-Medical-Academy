using Microsoft.AspNetCore.Identity;

namespace AlphaMedicalAcademy.Server.Data;

public enum AccountLifecycleState
{
    PendingVerification = 0,
    Active = 1,
    Suspended = 2,
    DeletionRequested = 3,
    Deleted = 4
}

public enum ProfileVisibility
{
    Private = 0,
    VisibleToInstructors = 1,
    VisibleToClassmates = 2,
    Public = 3
}

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? PreferredDisplayName { get; set; }

    public string? PhoneNumberNormalized { get; set; }

    public string? AlternateEmail { get; set; }

    public string? AlternatePhone { get; set; }

    public string? PhoneCountryCode { get; set; }

    public bool TermsAccepted { get; set; }

    public DateTimeOffset? TermsAcceptedAtUtc { get; set; }

    public bool IsSuspended { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    // General profile
    public string? ProfileImageUrl { get; set; }

    public string? Country { get; set; }

    public string? State { get; set; }

    public string? City { get; set; }

    public string? PostalCode { get; set; }

    public string? Address { get; set; }

    public DateTime? DateOfBirth { get; set; }

    public string? Biography { get; set; }

    public string? PreferredLanguage { get; set; } = "en";

    public string? TimeZone { get; set; }

    // Student profile
    public string? EducationBackground { get; set; }

    public string? Institution { get; set; }

    public string? AcademicLevel { get; set; }

    public string? AreasOfInterest { get; set; }

    public string? SpecializationInterests { get; set; }

    public string? LearningGoals { get; set; }

    // Institution-controlled academic record (read-only to student)
    public string? StudentIdNumber { get; set; }

    public string? Program { get; set; }

    public string? Department { get; set; }

    public string? Cohort { get; set; }

    public DateTime? EnrollmentDate { get; set; }

    public string? AcademicStatus { get; set; }

    // Instructor profile
    public string? ProfessionalBiography { get; set; }

    public string? Qualifications { get; set; }

    public string? Degrees { get; set; }

    public string? TeachingExperience { get; set; }

    public string? MedicalSpecialization { get; set; }

    public string? ProfessionalCredentials { get; set; }

    public string? IntroductoryVideoUrl { get; set; }

    public string? SocialLinksJson { get; set; }

    public bool InstructorVerified { get; set; }

    public DateTimeOffset? InstructorVerifiedAtUtc { get; set; }

    public string? InstructorVerificationNotes { get; set; }

    // Preferences
    public string? NotificationPreferencesJson { get; set; }

    public string? DashboardPreferencesJson { get; set; }

    public string? PreferredTheme { get; set; } = "system";

    // Privacy & visibility
    public ProfileVisibility ProfileVisibility { get; set; } = ProfileVisibility.Private;

    public string? PublicProfileFieldsJson { get; set; }

    // Account lifecycle
    public AccountLifecycleState LifecycleState { get; set; } = AccountLifecycleState.PendingVerification;

    public bool IsDeactivated { get; set; }

    public DateTimeOffset? DeactivatedAtUtc { get; set; }

    public DateTimeOffset? DeletionRequestedAtUtc { get; set; }

    public DateTimeOffset? DeletionScheduledForUtc { get; set; }
}