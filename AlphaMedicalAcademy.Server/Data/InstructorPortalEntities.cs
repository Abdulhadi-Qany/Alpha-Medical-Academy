using System.Text.Json.Serialization;

namespace AlphaMedicalAcademy.Server.Data;

public sealed class InstructorOnboarding
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile? InstructorProfile { get; set; }
    public Guid ApplicationId { get; set; }
    public InstructorApplication? Application { get; set; }
    public bool IsCompleted { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<InstructorOnboardingTask> Tasks { get; set; } = new List<InstructorOnboardingTask>();
}

public sealed class InstructorOnboardingTask
{
    public Guid Id { get; set; }
    public Guid OnboardingId { get; set; }
    public InstructorOnboarding Onboarding { get; set; } = null!;
    public string TaskKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsRequired { get; set; }
    public bool IsCompleted { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public int SortOrder { get; set; }
}

public enum PayoutStatus
{
    Draft,
    Submitted,
    PendingReview,
    Pending,
    Approved,
    Processing,
    Completed,
    Failed,
    Rejected,
    Cancelled,
    OnHold
}

public enum LiveClassStatus
{
    Scheduled,
    Live,
    Completed,
    Cancelled,
    Recording
}

public enum MeetingProvider
{
    Zoom,
    MicrosoftTeams,
    GoogleMeet,
    WebRtc
}

public enum LiveClassAccessPolicy
{
    Enrolled,
    Public,
    InviteOnly
}

public enum LiveAttendanceStatus
{
    Registered,
    Joined,
    Completed,
    Absent
}

public enum AnnouncementType
{
    General,
    Assignment,
    Exam,
    ScheduleChange,
    Important
}

public enum AnnouncementStatus
{
    Draft,
    Scheduled,
    Published,
    Archived,
    Cancelled
}

public enum AnnouncementPriority
{
    Normal,
    Important,
    Urgent
}

public enum RecordingConsentStatus
{
    NotRequested,
    Pending,
    Granted,
    Denied
}

public sealed class InstructorCourseAssignment
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile? InstructorProfile { get; set; }
    public Guid CourseId { get; set; }
    public Course? Course { get; set; }
    public string Role { get; set; } = "Primary";
    public bool CanManageContent { get; set; } = true;
    public bool CanManageStudents { get; set; } = true;
    public bool CanGrade { get; set; } = true;
    public bool CanViewAnalytics { get; set; } = true;
    public DateTimeOffset AssignedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid? AssignedByUserId { get; set; }
    public ApplicationUser? AssignedBy { get; set; }
}

public sealed class InstructorEarnings
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile? InstructorProfile { get; set; }
    public Guid CourseId { get; set; }
    public Course? Course { get; set; }
    public Guid PaymentOrderId { get; set; }
    public PaymentOrder? PaymentOrder { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal InstructorShare { get; set; }
    public decimal PlatformFee { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTimeOffset EarnedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid? PayoutId { get; set; }
    public InstructorPayout? Payout { get; set; }
}

public sealed class InstructorPayout
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile? InstructorProfile { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public PayoutStatus Status { get; set; } = PayoutStatus.Pending;
    public string? PaymentReference { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset RequestedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public Guid? PayoutMethodId { get; set; }
    public decimal FeeAmount { get; set; }
    public decimal NetAmount { get; set; }
    public string? ProviderReference { get; set; }
    public DateTimeOffset? ApprovedAtUtc { get; set; }
    public DateTimeOffset? CanceledAtUtc { get; set; }
    public DateTimeOffset? RejectedAtUtc { get; set; }
    public InstructorPayoutMethod? PayoutMethod { get; set; }
    public ICollection<InstructorEarnings> Earnings { get; set; } = new List<InstructorEarnings>();
}

public sealed class LiveClass
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Course? Course { get; set; }
    public Guid? SectionId { get; set; }
    public CourseSection? Section { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile? InstructorProfile { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset ScheduledAtUtc { get; set; }
    public DateTimeOffset? StartedAtUtc { get; set; }
    public DateTimeOffset? EndedAtUtc { get; set; }
    public int DurationMinutes { get; set; } = 60;
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public LiveClassStatus Status { get; set; } = LiveClassStatus.Scheduled;
    public int MaxAttendees { get; set; } = 100;
    public string? MeetingUrl { get; set; }
    public string? MeetingPassword { get; set; }
    public string? RecordingUrl { get; set; }
    public string? RecordingPassword { get; set; }
    public bool IsRecorded { get; set; } = false;

    // Module 27 — scheduling, providers, access, recurrence, reminders, retention.
    public string TimeZone { get; set; } = "UTC";
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public MeetingProvider Provider { get; set; } = MeetingProvider.Zoom;
    public string? ProviderMeetingId { get; set; }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public LiveClassAccessPolicy AccessPolicy { get; set; } = LiveClassAccessPolicy.Enrolled;
    public string? JoinInstructions { get; set; }
    public string? RecurrenceRule { get; set; }
    public Guid? RecurrenceParentId { get; set; }
    public int? ReminderMinutes { get; set; }
    public bool ReminderSent { get; set; } = false;
    public int? RecordingRetentionDays { get; set; }
    public bool IsProvisioned { get; set; } = false;

    // Recording consent tracking
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RecordingConsentStatus RecordingConsent { get; set; } = RecordingConsentStatus.NotRequested;
    public DateTimeOffset? RecordingConsentRequestedAtUtc { get; set; }
    public DateTimeOffset? RecordingConsentRespondedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<LiveClassAttendee> Attendees { get; set; } = new List<LiveClassAttendee>();
    public ICollection<LiveClassRegistration> Registrations { get; set; } = new List<LiveClassRegistration>();
    public ICollection<LiveClassRecording> Recordings { get; set; } = new List<LiveClassRecording>();
}

public sealed class LiveClassRegistration
{
    public Guid Id { get; set; }
    public Guid LiveClassId { get; set; }
    public LiveClass? LiveClass { get; set; }
    public Guid StudentUserId { get; set; }
    public ApplicationUser? Student { get; set; }
    public DateTimeOffset RegisteredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReminderSentAtUtc { get; set; }

    // Recording consent for this registration
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public RecordingConsentStatus RecordingConsent { get; set; } = RecordingConsentStatus.NotRequested;
    public DateTimeOffset? RecordingConsentRespondedAtUtc { get; set; }
}

public sealed class LiveClassRecording
{
    public Guid Id { get; set; }
    public Guid LiveClassId { get; set; }
    public LiveClass? LiveClass { get; set; }
    public string? Url { get; set; }
    public string? Password { get; set; }
    public int DurationSeconds { get; set; }
    public DateTimeOffset? RetentionUntilUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class LiveClassAttendee
{
    public Guid Id { get; set; }
    public Guid LiveClassId { get; set; }
    public LiveClass? LiveClass { get; set; }
    public Guid StudentUserId { get; set; }
    public ApplicationUser? Student { get; set; }
    public DateTimeOffset JoinedAtUtc { get; set; }
    public DateTimeOffset? LeftAtUtc { get; set; }
    public int DurationSeconds { get; set; }
    public bool Completed { get; set; } = false;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string Status => Completed ? "Completed" : (LeftAtUtc == null ? "Joined" : "Left");
}

public sealed class MeetingWebhookEvent
{
    public Guid Id { get; set; }
    public MeetingProvider Provider { get; set; }
    public string EventId { get; set; } = string.Empty; // Provider's unique event ID for idempotency
    public string EventType { get; set; } = string.Empty;
    public string? MeetingId { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    public bool IsProcessed { get; set; } = false;
    public string? ErrorMessage { get; set; }
}

public sealed class Announcement
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Course? Course { get; set; }
    public Guid? SectionId { get; set; }
    public CourseSection? Section { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile? InstructorProfile { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public AnnouncementType Type { get; set; } = AnnouncementType.General;
    public bool IsPinned { get; set; } = false;
    public bool SendEmail { get; set; } = true;
    public DateTimeOffset PublishedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public AnnouncementStatus Status { get; set; } = AnnouncementStatus.Published;
    public AnnouncementPriority Priority { get; set; } = AnnouncementPriority.Normal;
    public string TargetAudience { get; set; } = "EnrolledStudents";
    public bool IsArchived { get; set; }
}

public sealed class InstructorResource
{
    public Guid Id { get; set; }
    public Guid InstructorProfileId { get; set; }
    public InstructorProfile? InstructorProfile { get; set; }
    public Guid CourseId { get; set; }
    public Course? Course { get; set; }
    public Guid? SectionId { get; set; }
    public CourseSection? Section { get; set; }
    public Guid? LessonId { get; set; }
    public CourseLesson? Lesson { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public bool IsPublic { get; set; } = false;
    public int DownloadCount { get; set; } = 0;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}