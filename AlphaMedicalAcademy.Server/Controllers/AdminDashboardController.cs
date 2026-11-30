using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/dashboard")]
[Authorize]
public sealed class AdminDashboardController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    private static readonly string[] DefaultWidgets =
        ["overview", "revenue", "academics", "users", "pendingApprovals"];

    [HttpGet]
    public async Task<IActionResult> GetMetrics(CancellationToken cancellationToken)
    {
        if (!IsAdmin()) return Forbid();

        var now = DateTimeOffset.UtcNow;
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, now.Offset);
        var registrationWindow = now.AddDays(-30);

        var studentIds = from ur in dbContext.UserRoles
                         join r in dbContext.Roles on ur.RoleId equals r.Id
                         where r.Name == "Student" select ur.UserId;
        var instructorIds = from ur in dbContext.UserRoles
                            join r in dbContext.Roles on ur.RoleId equals r.Id
                            where r.Name == "Instructor" select ur.UserId;

        var totalUsers = await dbContext.Users.CountAsync(cancellationToken);
        var activeStudents = await dbContext.Users.CountAsync(
            u => studentIds.Contains(u.Id) && !u.IsSuspended && !u.IsDeactivated, cancellationToken);
        var totalInstructors = await dbContext.Users.CountAsync(u => instructorIds.Contains(u.Id), cancellationToken);
        var newRegistrations = await dbContext.Users.CountAsync(u => u.CreatedAtUtc >= registrationWindow, cancellationToken);

        var pendingInstructorApprovals = await dbContext.InstructorApplications
            .CountAsync(a => a.Status == InstructorApplicationStatus.Pending, cancellationToken);

        var totalCourses = await dbContext.Courses.CountAsync(cancellationToken);
        var publishedCourses = await dbContext.Courses.CountAsync(c => c.Status == CourseStatus.Published, cancellationToken);
        var pendingCourseReviews = await dbContext.Courses.CountAsync(c => c.Status == CourseStatus.PendingReview, cancellationToken);

        var totalEnrollments = await dbContext.Enrollments.CountAsync(cancellationToken);
        var completedEnrollments = await dbContext.Enrollments.CountAsync(e => e.Status == EnrollmentStatus.Completed, cancellationToken);
        var completionRate = totalEnrollments == 0 ? 0d : Math.Round(completedEnrollments * 100d / totalEnrollments, 1);

        var totalRevenue = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => t.Status == PaymentStatus.Succeeded)
            .SumAsync(t => (decimal?)t.Amount, cancellationToken) ?? 0m;
        var monthlyRevenue = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => t.Status == PaymentStatus.Succeeded && t.CreatedAtUtc >= monthStart)
            .SumAsync(t => (decimal?)t.Amount, cancellationToken) ?? 0m;
        var pendingPayments = await dbContext.PaymentTransactions
            .CountAsync(t => t.Status == PaymentStatus.Pending || t.Status == PaymentStatus.Processing, cancellationToken);

        var upcomingExaminations = await dbContext.Exams
            .CountAsync(e => e.AvailableFromUtc > now, cancellationToken);
        var certificatesIssued = await dbContext.CourseCertificates
            .CountAsync(c => c.Status == CertificateStatus.Issued, cancellationToken);

        var widgets = await GetWidgetsAsync(cancellationToken);

        Response.Headers.CacheControl = "no-store";
        return Ok(new AdminMetricsResponse(
            now,
            new AdminMetric(MetricKeys.TotalUsers, "Total users", totalUsers),
            new AdminMetric(MetricKeys.ActiveStudents, "Active students", activeStudents),
            new AdminMetric(MetricKeys.TotalInstructors, "Total instructors", totalInstructors),
            new AdminMetric(MetricKeys.PendingInstructorApprovals, "Pending instructor approvals", pendingInstructorApprovals),
            new AdminMetric(MetricKeys.TotalCourses, "Total courses", totalCourses),
            new AdminMetric(MetricKeys.PublishedCourses, "Published courses", publishedCourses),
            new AdminMetric(MetricKeys.PendingCourseReviews, "Pending course reviews", pendingCourseReviews),
            new AdminMetric(MetricKeys.TotalEnrollments, "Total enrollments", totalEnrollments),
            new AdminMetric(MetricKeys.CourseCompletionRate, "Course completion rate", completionRate, "percent"),
            new AdminMetric(MetricKeys.TotalRevenue, "Total revenue", (double)totalRevenue, "currency"),
            new AdminMetric(MetricKeys.MonthlyRevenue, "Monthly revenue", (double)monthlyRevenue, "currency"),
            new AdminMetric(MetricKeys.PendingPayments, "Pending payments", pendingPayments),
            new AdminMetric(MetricKeys.UpcomingExaminations, "Upcoming examinations", upcomingExaminations),
            new AdminMetric(MetricKeys.CertificatesIssued, "Certificates issued", certificatesIssued),
            new AdminMetric(MetricKeys.NewRegistrations, "New registrations (30d)", newRegistrations),
            widgets));
    }

    [HttpGet("widgets")]
    public async Task<IActionResult> GetWidgets(CancellationToken cancellationToken)
    {
        if (!IsAdmin()) return Forbid();
        Response.Headers.CacheControl = "no-store";
        return Ok(new AdminWidgetsResponse(await GetWidgetsAsync(cancellationToken)));
    }

    [HttpPut("widgets")]
    public async Task<IActionResult> UpdateWidgets([FromBody] AdminWidgetsRequest request, CancellationToken cancellationToken)
    {
        if (!IsAdmin()) return Forbid();
        if (!TryGetUserId(out var userId)) return Unauthorized();

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null) return Unauthorized();

        var widgets = request.Widgets?.Where(w => !string.IsNullOrWhiteSpace(w)).Distinct(StringComparer.Ordinal).ToArray();
        var chosen = widgets is { Length: > 0 } ? widgets : DefaultWidgets;
        user.DashboardPreferencesJson = JsonSerializer.Serialize(new { widgets = chosen });
        await userManager.UpdateAsync(user);
        return Ok(new AdminWidgetsResponse(chosen));
    }

    private async Task<IReadOnlyList<string>> GetWidgetsAsync(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return DefaultWidgets;
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null || string.IsNullOrWhiteSpace(user.DashboardPreferencesJson)) return DefaultWidgets;
        try
        {
            using var document = JsonDocument.Parse(user.DashboardPreferencesJson);
            if (document.RootElement.TryGetProperty("widgets", out var widgets)
                && widgets.ValueKind == JsonValueKind.Array && widgets.GetArrayLength() > 0)
            {
                return widgets.EnumerateArray().Select(w => w.GetString() ?? string.Empty)
                    .Where(w => w.Length > 0).ToArray();
            }
        }
        catch (JsonException)
        {
        }
        return DefaultWidgets;
    }

    private bool IsAdmin() =>
        User.IsInRole("SuperAdministrator")
        || User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.UsersManage)
        || User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.ReportsRead);

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    public sealed record AdminMetric(string Key, string Label, double Value, string? Unit = null);
    public sealed record AdminMetricsResponse(DateTimeOffset GeneratedAtUtc,
        AdminMetric TotalUsers, AdminMetric ActiveStudents, AdminMetric TotalInstructors,
        AdminMetric PendingInstructorApprovals, AdminMetric TotalCourses, AdminMetric PublishedCourses,
        AdminMetric PendingCourseReviews, AdminMetric TotalEnrollments, AdminMetric CourseCompletionRate,
        AdminMetric TotalRevenue, AdminMetric MonthlyRevenue, AdminMetric PendingPayments,
        AdminMetric UpcomingExaminations, AdminMetric CertificatesIssued, AdminMetric NewRegistrations,
        IReadOnlyList<string> Widgets);
    public sealed record AdminWidgetsResponse(IReadOnlyList<string> Widgets);
    public sealed record AdminWidgetsRequest(IReadOnlyCollection<string>? Widgets);

    private static class MetricKeys
    {
        public const string TotalUsers = "totalUsers";
        public const string ActiveStudents = "activeStudents";
        public const string TotalInstructors = "totalInstructors";
        public const string PendingInstructorApprovals = "pendingInstructorApprovals";
        public const string TotalCourses = "totalCourses";
        public const string PublishedCourses = "publishedCourses";
        public const string PendingCourseReviews = "pendingCourseReviews";
        public const string TotalEnrollments = "totalEnrollments";
        public const string CourseCompletionRate = "courseCompletionRate";
        public const string TotalRevenue = "totalRevenue";
        public const string MonthlyRevenue = "monthlyRevenue";
        public const string PendingPayments = "pendingPayments";
        public const string UpcomingExaminations = "upcomingExaminations";
        public const string CertificatesIssued = "certificatesIssued";
        public const string NewRegistrations = "newRegistrations";
    }
}