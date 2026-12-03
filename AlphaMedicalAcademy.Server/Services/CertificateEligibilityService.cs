using System.Security.Cryptography;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

public static class CertificateCodes
{
    // 32-char lowercase hex, matches the existing certificate-number format.
    public static string NewNumber() => Guid.NewGuid().ToString("N");

    // High-entropy, URL-safe verification code (16 chars, ~80 bits).
    public static string NewVerificationCode()
    {
        Span<byte> bytes = stackalloc byte[10];
        RandomNumberGenerator.Fill(bytes);
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var chars = new char[bytes.Length];
        for (var i = 0; i < bytes.Length; i++)
            chars[i] = alphabet[bytes[i] % alphabet.Length];
        return new string(chars);
    }
}

public sealed record EligibilityEvaluation(
    bool CertificateAvailable,
    bool IsEligible,
    int TotalLessons,
    int CompletedLessons,
    int RequiredAssessments,
    int PassedAssessments,
    decimal? BestExaminationScore,
    decimal? MinimumExaminationScore,
    int TotalAssignments,
    int CompletedAssignments,
    int RequiredAssignments,
    decimal? AttendancePercent,
    bool HasAdministrativeApproval,
    IReadOnlyList<string> OutstandingRequirements);

public sealed class CertificateEligibilityService(ApplicationDbContext dbContext)
{
    public async Task<EligibilityEvaluation> EvaluateAsync(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken)
            ?? throw new InvalidOperationException("Course not found.");

        var lessonIds = await dbContext.CourseLessons.AsNoTracking()
            .Where(lesson => lesson.Section.CourseId == courseId)
            .Select(lesson => lesson.Id)
            .ToArrayAsync(cancellationToken);
        var completedLessons = lessonIds.Length == 0 ? 0 : await dbContext.LessonProgress.AsNoTracking()
            .CountAsync(p => p.StudentUserId == studentId && lessonIds.Contains(p.LessonId), cancellationToken);

        var assessmentIds = await dbContext.LessonAssessments.AsNoTracking()
            .Where(a => a.Lesson.Section.CourseId == courseId)
            .Select(a => a.Id)
            .ToArrayAsync(cancellationToken);
        var passedAssessments = assessmentIds.Length == 0 ? 0 : await dbContext.AssessmentAttempts.AsNoTracking()
            .Where(a => a.StudentUserId == studentId && a.Passed && assessmentIds.Contains(a.AssessmentId))
            .Select(a => a.AssessmentId)
            .Distinct()
            .CountAsync(cancellationToken);

        var examIds = await dbContext.Exams.AsNoTracking().Where(e => e.CourseId == courseId)
            .Select(e => e.Id).ToArrayAsync(cancellationToken);
        decimal? bestExamScore = null;
        if (examIds.Length > 0)
        {
            var scores = await dbContext.ExamAttempts.AsNoTracking()
                .Where(a => a.StudentUserId == studentId && examIds.Contains(a.ExamId)
                    && (a.Status == ExamAttemptStatus.Graded || a.Status == ExamAttemptStatus.Submitted || a.Status == ExamAttemptStatus.AutoSubmitted))
                .Select(a => (decimal?)a.ScorePercent)
                .ToListAsync(cancellationToken);
            if (scores.Count > 0) bestExamScore = scores.Max();
        }

        var assignmentIds = await dbContext.CourseAssignments.AsNoTracking().Where(a => a.CourseId == courseId)
            .Select(a => a.Id).ToArrayAsync(cancellationToken);
        var completedAssignments = 0;
        if (assignmentIds.Length > 0)
        {
            completedAssignments = await dbContext.AssignmentSubmissions.AsNoTracking()
                .Where(s => s.StudentUserId == studentId && assignmentIds.Contains(s.AssignmentId)
                    && s.Score != null
                    && (s.Status == AssignmentSubmissionStatus.Submitted || s.Status == AssignmentSubmissionStatus.Late
                        || s.Status == AssignmentSubmissionStatus.UnderReview || s.Status == AssignmentSubmissionStatus.Graded
                        || s.Status == AssignmentSubmissionStatus.ReturnedForRevision))
                .Select(s => s.AssignmentId)
                .Distinct()
                .CountAsync(cancellationToken);
        }

        var rules = await dbContext.CertificateEligibilityRules.AsNoTracking()
            .Where(r => r.IsActive && (r.CourseId == null || r.CourseId == courseId))
            .ToListAsync(cancellationToken);

        var enrollmentId = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId && e.StudentUserId == studentId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        decimal? attendancePercent = null;
        if (enrollmentId is Guid eid)
        {
            var attendance = await dbContext.AttendanceRecords.AsNoTracking()
                .Where(a => a.EnrollmentId == eid)
                .Select(a => a.Status)
                .ToListAsync(cancellationToken);
            if (attendance.Count > 0)
            {
                var counted = attendance.Count(s => s != AttendanceStatus.Excused);
                var attended = attendance.Count(s => s == AttendanceStatus.Present || s == AttendanceStatus.Late);
                attendancePercent = counted > 0 ? Math.Round(attended * 100m / counted, 2) : 100m;
            }
        }

        var hasApproval = enrollmentId is Guid eid2
            && await dbContext.CertificateApprovals.AnyAsync(a => a.EnrollmentId == eid2, cancellationToken);

        // Check fee payment status
        var hasPaidFees = enrollmentId is Guid eid3
            && await dbContext.FeePayments.AsNoTracking()
                .AnyAsync(p => p.EnrollmentId == eid3 && p.Status == FeePaymentStatus.Completed, cancellationToken);

        var outstanding = new List<string>();
        if (!course.CertificateAvailable) outstanding.Add("This course does not offer a certificate.");
        if (lessonIds.Length > 0 && completedLessons < lessonIds.Length)
            outstanding.Add($"Complete {lessonIds.Length - completedLessons} remaining lesson(s).");
        if (assessmentIds.Length > 0 && passedAssessments < assessmentIds.Length)
            outstanding.Add($"Pass {assessmentIds.Length - passedAssessments} remaining assessment(s).");

        decimal? minimumExamScore = null;
        var requiredAssignments = assignmentIds.Length;
        foreach (var rule in rules)
        {
            switch (rule.RequirementType)
            {
                case CertificateEligibilityType.CourseCompletion:
                    break;
                case CertificateEligibilityType.LessonCompletion:
                    if (rule.Threshold > 0 && completedLessons < rule.Threshold)
                        outstanding.Add($"Complete at least {rule.Threshold} lesson(s).");
                    break;
                case CertificateEligibilityType.MinimumExaminationScore:
                    minimumExamScore = rule.Threshold;
                    if (bestExamScore is null || bestExamScore < rule.Threshold)
                        outstanding.Add($"Achieve at least {rule.Threshold}% in the examination.");
                    break;
                case CertificateEligibilityType.AssignmentCompletion:
                    requiredAssignments = rule.Threshold > 0 ? (int)Math.Min(rule.Threshold, assignmentIds.Length) : assignmentIds.Length;
                    if (completedAssignments < requiredAssignments)
                        outstanding.Add($"Complete at least {requiredAssignments} assignment(s).");
                    break;
                case CertificateEligibilityType.Attendance:
                    // Enforced only when attendance has been recorded ("where applicable").
                    if (attendancePercent is decimal pct && rule.Threshold > 0 && pct < rule.Threshold)
                        outstanding.Add($"Maintain at least {rule.Threshold}% attendance.");
                    break;
                case CertificateEligibilityType.AdministrativeApproval:
                    if (rule.IsRequired && !hasApproval)
                        outstanding.Add("Awaiting administrative approval.");
                    break;
                case CertificateEligibilityType.FeePayment:
                    if (rule.IsRequired && !hasPaidFees)
                        outstanding.Add("Outstanding fees must be paid before certificate issuance.");
                    break;
            }
        }

        var isEligible = course.CertificateAvailable && outstanding.Count == 0;
        return new EligibilityEvaluation(
            course.CertificateAvailable, isEligible, lessonIds.Length, completedLessons,
            assessmentIds.Length, passedAssessments, bestExamScore, minimumExamScore,
            assignmentIds.Length, completedAssignments, requiredAssignments,
            attendancePercent, hasApproval, outstanding);
    }
}