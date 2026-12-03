namespace AlphaMedicalAcademy.Server.Auth;

public static class PermissionCatalog
{
    public const string ClaimType = "permission";
    public const string UsersRead = "users.read";
    public const string UsersManage = "users.manage";
    public const string CoursesRead = "courses.read";
    public const string CoursesManage = "courses.manage";
    public const string CoursesReview = "courses.review";
    public const string EnrollmentsManage = "enrollments.manage";
    public const string AssessmentsManage = "assessments.manage";
    public const string CertificatesView = "certificates.view";
    public const string CertificatesManage = "certificates.manage";
    public const string CertificatesExport = "certificates.export";
    public const string ReportsRead = "reports.read";
    public const string NotificationsManage = "notifications.manage";
    public const string ContentManage = "content-pages.manage";
    public const string GradingView = "grading.view";
    public const string GradingManage = "grading.manage";
    public const string GradingModerate = "grading.moderate";

    private static readonly string[] Actions = ["view", "create", "edit", "delete", "approve", "reject", "publish", "archive", "export", "manage"];
    private static readonly (string Key, string Name)[] Resources =
    [
        ("users", "Users"), ("students", "Students"), ("instructors", "Instructors"),
        ("instructor-applications", "Instructor Applications"), ("earnings", "Earnings"),
        ("courses", "Courses"), ("departments", "Departments"), ("categories", "Categories"),
        ("lessons", "Lessons"), ("enrollments", "Enrollments"), ("assessments", "Assessments"),
        ("examinations", "Examinations"), ("assignments", "Assignments"), ("certificates", "Certificates"),
        ("grading", "Grading"), ("payments", "Payments"), ("subscriptions", "Subscriptions"), ("reports", "Reports"),
        ("coupons", "Coupons"), ("campaigns", "Campaigns"), ("scholarships", "Scholarships"),
        ("institutions", "Institutions"), ("finance", "Finance"),
        ("forums", "Community forums"), ("moderation", "Content moderation"),
        ("messaging", "Internal messaging"),
        ("website-content", "Website content"), ("notifications", "Notifications"),
        ("content-pages", "Content Pages"), ("system-settings", "System settings"), ("audit-logs", "Audit logs")
    ];

    private static readonly string[] LegacyPermissions =
    [
        UsersRead, UsersManage, CoursesRead, CoursesManage, CoursesReview,
        EnrollmentsManage, AssessmentsManage, ReportsRead,
        "grading.view", "grading.manage", "grading.moderate"
    ];

    public static IReadOnlyList<PermissionGroup> Groups { get; } = Resources
        .Select(resource => new PermissionGroup(resource.Key, resource.Name,
            Actions.Select(action => new PermissionDefinition($"{resource.Key}.{action}", action))
                .Concat(LegacyPermissions.Where(permission => permission.StartsWith($"{resource.Key}.", StringComparison.Ordinal)
                    && !Actions.Contains(permission[(resource.Key.Length + 1)..], StringComparer.Ordinal))
                    .Select(permission => new PermissionDefinition(permission, $"legacy {permission[(resource.Key.Length + 1)..]}")))
                .ToArray()))
        .ToArray();

    public static IReadOnlySet<string> All { get; } = new HashSet<string>(
        Groups.SelectMany(group => group.Permissions).Select(permission => permission.Id)
            .Concat(LegacyPermissions), StringComparer.Ordinal);

    public static string[] For(string resource, params string[] actions) => actions
        .Select(action => $"{resource}.{action}")
        .ToArray();
}

public sealed record PermissionGroup(string Key, string Name, IReadOnlyList<PermissionDefinition> Permissions);
public sealed record PermissionDefinition(string Id, string Action);
