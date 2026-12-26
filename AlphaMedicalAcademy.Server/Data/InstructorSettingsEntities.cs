namespace AlphaMedicalAcademy.Server.Data;

public enum InstructorDashboardDefault
{
    Dashboard = 0,
    Courses = 1,
    Students = 2,
    Earnings = 3,
    Calendar = 4
}

public enum InterfaceDensity
{
    Comfortable = 0,
    Compact = 1
}

public enum ThemeMode
{
    Light = 0,
    Dark = 1,
    System = 2
}

public enum SupportedLocale
{
    En = 0,
    Fa = 1,
    Ps = 2
}

public enum TimeFormat
{
    Hour12 = 0,
    Hour24 = 1
}

public enum WeekStartDay
{
    Sunday = 0,
    Monday = 1,
    Saturday = 6
}

public enum CalendarView
{
    Month = 0,
    Week = 1,
    Day = 2,
    Agenda = 3
}

public sealed class InstructorAccountPreference
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public InstructorDashboardDefault DefaultDashboard { get; set; } = InstructorDashboardDefault.Dashboard;

    public string? DefaultCourseId { get; set; }

    public int DefaultPageSize { get; set; } = 20;

    public bool DefaultListView { get; set; } = true;

    public int DefaultDateRangeDays { get; set; } = 30;

    public string DefaultSortField { get; set; } = "createdAt";

    public bool DefaultSortDescending { get; set; } = true;

    public string NotificationSummaryBehavior { get; set; } = "immediate";

    public InterfaceDensity ContentDensity { get; set; } = InterfaceDensity.Comfortable;

    public bool RememberLastWorkspace { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class InstructorAppearancePreference
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public ThemeMode Theme { get; set; } = ThemeMode.System;

    public InterfaceDensity Density { get; set; } = InterfaceDensity.Comfortable;

    public bool ReducedMotion { get; set; }

    public bool HighContrast { get; set; }

    public bool LargerText { get; set; }

    public bool EnhancedFocusIndicators { get; set; }

    public bool ClearerLabels { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class InstructorLocalizationPreference
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public SupportedLocale PreferredLanguage { get; set; } = SupportedLocale.En;

    public string DateFormat { get; set; } = "MM/dd/yyyy";

    public TimeFormat TimeFormat { get; set; } = TimeFormat.Hour12;

    public string NumberFormat { get; set; } = "en-US";

    public WeekStartDay WeekStartsOn { get; set; } = WeekStartDay.Sunday;

    public string TimeZone { get; set; } = "UTC";

    public bool Use24HourClock { get; set; } = false;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class InstructorTeachingPreference
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string PreferredTeachingLanguage { get; set; } = "en";

    public string AdditionalTeachingLanguagesJson { get; set; } = "[]";

    public string AvailableDaysJson { get; set; } = "[1,2,3,4,5]";

    public TimeOnly PreferredStartTime { get; set; } = new TimeOnly(9, 0);

    public TimeOnly PreferredEndTime { get; set; } = new TimeOnly(17, 0);

    public string TimeZone { get; set; } = "UTC";

    public string TemporaryUnavailabilityJson { get; set; } = "[]";

    public string DefaultCourseLanguage { get; set; } = "en";

    public string DefaultLessonVisibility { get; set; } = "enrolled";

    public string DefaultContentOrganization { get; set; } = "sections";

    public string DefaultCommunicationSettingsJson { get; set; } = "{}";

    public int PreferredLiveSessionDurationMinutes { get; set; } = 60;

    public int DefaultSchedulingBufferMinutes { get; set; } = 15;

    public string DefaultCourseCategory { get; set; } = string.Empty;

    public string DefaultAssignmentSubmissionPreferencesJson { get; set; } = "{}";

    public string DefaultQuizSettingsJson { get; set; } = "{}";

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class InstructorWorkspacePreference
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string VisibleWidgetsJson { get; set; } = "[]";

    public string WidgetOrderJson { get; set; } = "[]";

    public string QuickActionsJson { get; set; } = "[]";

    public string DefaultDashboardLayoutJson { get; set; } = "{}";

    public string RecentlyUsedModulesJson { get; set; } = "[]";

    public int DefaultTablePageSize { get; set; } = 20;

    public string DefaultTableSortJson { get; set; } = "{}";

    public string DefaultColumnVisibilityJson { get; set; } = "{}";

    public InterfaceDensity TableDensity { get; set; } = InterfaceDensity.Comfortable;

    public string PreferredStartingPage { get; set; } = "/instructor/dashboard";

    public bool SidebarCollapsed { get; set; } = false;

    public string RecentlyVisitedPagesJson { get; set; } = "[]";

    public string FavoriteNavigationItemsJson { get; set; } = "[]";

    public string SavedViewsJson { get; set; } = "[]";

    public bool KeyboardShortcutsEnabled { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class InstructorCalendarPreference
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string TimeZone { get; set; } = "UTC";

    public WeekStartDay WeekStartsOn { get; set; } = WeekStartDay.Sunday;

    public CalendarView DefaultView { get; set; } = CalendarView.Month;

    public TimeFormat TimeFormat { get; set; } = TimeFormat.Hour12;

    public int DefaultEventDurationMinutes { get; set; } = 60;

    public string DefaultReminderIntervalsJson { get; set; } = "[15,60,1440]";

    public string CalendarColorsJson { get; set; } = "{}";

    public string AvailabilityDisplayJson { get; set; } = "{}";

    public bool ExternalCalendarEnabled { get; set; } = false;

    public string ExternalCalendarProvider { get; set; } = string.Empty;

    public string ExternalCalendarConfigJson { get; set; } = "{}";

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class InstructorCommunicationConsent
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public bool ProductAnnouncements { get; set; } = true;

    public bool PlatformNews { get; set; } = true;

    public bool EducationalUpdates { get; set; } = true;

    public bool PromotionalEmails { get; set; } = false;

    public bool CommunityUpdates { get; set; } = true;

    public bool TeachingRecommendations { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class InstructorSavedView
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Module { get; set; } = string.Empty;

    public string FiltersJson { get; set; } = "{}";

    public string SortJson { get; set; } = "{}";

    public string ColumnVisibilityJson { get; set; } = "{}";

    public bool IsDefault { get; set; } = false;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class InstructorSettingsAuditLog
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string SettingCategory { get; set; } = string.Empty;

    public string SettingKey { get; set; } = string.Empty;

    public string PreviousValueJson { get; set; } = string.Empty;

    public string NewValueJson { get; set; } = string.Empty;

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class AccountDataExportRequest
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Status { get; set; } = "Pending";

    public string RequestedDataTypesJson { get; set; } = "[]";

    public string? DownloadUrl { get; set; }

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public DateTimeOffset RequestedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public string? ErrorMessage { get; set; }

    public ApplicationUser User { get; set; } = null!;
}

public sealed class AccountLifecycleRequest
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string RequestType { get; set; } = string.Empty;

    public string Status { get; set; } = "Draft";

    public string Reason { get; set; } = string.Empty;

    public string DependenciesJson { get; set; } = "[]";

    public DateTimeOffset? ReviewedAtUtc { get; set; }

    public string? ReviewedByUserId { get; set; }

    public string? ReviewNotes { get; set; }

    public DateTimeOffset? ProcessedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}

public sealed class SupportRequest
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = "General";

    public string Priority { get; set; } = "Normal";

    public string Status { get; set; } = "Open";

    public string? AssignedToUserId { get; set; }

    public DateTimeOffset? ResolvedAtUtc { get; set; }

    public string? ResolutionNotes { get; set; }

    public string? DiagnosticInfoJson { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}
