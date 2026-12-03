namespace AlphaMedicalAcademy.Server.Controllers;

public sealed record StudentEnrollmentResponse(
    Guid Id,
    Guid CourseId,
    string CourseTitle,
    string CourseSlug,
    string? CourseThumbnailUrl,
    string Status,
    string Method,
    DateTimeOffset EnrolledAtUtc,
    DateTimeOffset? ActivatedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset? CancelledAtUtc,
    decimal AmountPaid,
    string Currency,
    bool CanAccess,
    string? CourseVersion,
    bool TermsAccepted,
    DateTimeOffset? TermsAcceptedAtUtc,
    string? TransactionReference);

public sealed record EnrollmentHistoryEntryResponse(
    Guid Id,
    string? FromStatus,
    string ToStatus,
    Guid? ChangedByUserId,
    DateTimeOffset ChangedAtUtc,
    string? Note);

public sealed record AdminEnrollmentResponse(
    Guid Id,
    Guid StudentUserId,
    string StudentName,
    string StudentEmail,
    Guid CourseId,
    string CourseTitle,
    string Status,
    string Method,
    DateTimeOffset EnrolledAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    decimal AmountPaid,
    string Currency,
    string? SponsorName,
    string? ScholarshipReference,
    string? SubscriptionId,
    string? CourseVersion,
    bool TermsAccepted,
    DateTimeOffset? TermsAcceptedAtUtc,
    string? TransactionReference);

public sealed record PagedEnrollmentsResponse(
    IReadOnlyCollection<AdminEnrollmentResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record EnrollRequest(
    string? Method,
    bool PaymentConfirmed,
    string? SubscriptionId,
    string? InvitationToken,
    string? ScholarshipReference,
    Guid? SponsorUserId,
    DateTimeOffset? ExpiresAtUtc,
    bool TermsAccepted,
    string? TransactionReference);

public sealed record BulkEnrollRequest(
    Guid CourseId,
    IReadOnlyList<Guid> StudentIds,
    string? Method);

public sealed record ImportEnrollmentItem(string Email, Guid CourseId, string? Method);

public sealed record ImportEnrollmentsRequest(IReadOnlyList<ImportEnrollmentItem> Items);