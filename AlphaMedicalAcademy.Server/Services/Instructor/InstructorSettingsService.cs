using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorSettingsService
{
    private readonly ApplicationDbContext _dbContext;

    public InstructorSettingsService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<InstructorAccountPreference> GetOrCreateAccountPreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var prefs = await _dbContext.InstructorAccountPreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        if (prefs is null)
        {
            prefs = new InstructorAccountPreference { UserId = userId };
            _dbContext.InstructorAccountPreferences.Add(prefs);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return prefs;
    }

    public async Task<InstructorAccountPreference> UpdateAccountPreferencesAsync(Guid userId, InstructorAccountPreference input, CancellationToken cancellationToken)
    {
        var prefs = await GetOrCreateAccountPreferencesAsync(userId, cancellationToken);
        
        prefs.DefaultDashboard = input.DefaultDashboard;
        prefs.DefaultCourseId = input.DefaultCourseId;
        prefs.DefaultPageSize = input.DefaultPageSize;
        prefs.DefaultListView = input.DefaultListView;
        prefs.DefaultDateRangeDays = input.DefaultDateRangeDays;
        prefs.DefaultSortField = input.DefaultSortField;
        prefs.DefaultSortDescending = input.DefaultSortDescending;
        prefs.NotificationSummaryBehavior = input.NotificationSummaryBehavior;
        prefs.ContentDensity = input.ContentDensity;
        prefs.RememberLastWorkspace = input.RememberLastWorkspace;
        prefs.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return prefs;
    }

    public async Task<InstructorAppearancePreference> GetOrCreateAppearancePreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var prefs = await _dbContext.InstructorAppearancePreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        if (prefs is null)
        {
            prefs = new InstructorAppearancePreference { UserId = userId };
            _dbContext.InstructorAppearancePreferences.Add(prefs);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return prefs;
    }

    public async Task<InstructorAppearancePreference> UpdateAppearancePreferencesAsync(Guid userId, InstructorAppearancePreference input, CancellationToken cancellationToken)
    {
        var prefs = await GetOrCreateAppearancePreferencesAsync(userId, cancellationToken);
        
        prefs.Theme = input.Theme;
        prefs.Density = input.Density;
        prefs.ReducedMotion = input.ReducedMotion;
        prefs.HighContrast = input.HighContrast;
        prefs.LargerText = input.LargerText;
        prefs.EnhancedFocusIndicators = input.EnhancedFocusIndicators;
        prefs.ClearerLabels = input.ClearerLabels;
        prefs.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return prefs;
    }

    public async Task<InstructorLocalizationPreference> GetOrCreateLocalizationPreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var prefs = await _dbContext.InstructorLocalizationPreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        if (prefs is null)
        {
            prefs = new InstructorLocalizationPreference { UserId = userId };
            _dbContext.InstructorLocalizationPreferences.Add(prefs);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return prefs;
    }

    public async Task<InstructorLocalizationPreference> UpdateLocalizationPreferencesAsync(Guid userId, InstructorLocalizationPreference input, CancellationToken cancellationToken)
    {
        var prefs = await GetOrCreateLocalizationPreferencesAsync(userId, cancellationToken);
        
        prefs.PreferredLanguage = input.PreferredLanguage;
        prefs.DateFormat = input.DateFormat;
        prefs.TimeFormat = input.TimeFormat;
        prefs.NumberFormat = input.NumberFormat;
        prefs.WeekStartsOn = input.WeekStartsOn;
        prefs.TimeZone = input.TimeZone;
        prefs.Use24HourClock = input.Use24HourClock;
        prefs.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return prefs;
    }

    public async Task<InstructorTeachingPreference> GetOrCreateTeachingPreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var prefs = await _dbContext.InstructorTeachingPreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        if (prefs is null)
        {
            prefs = new InstructorTeachingPreference { UserId = userId };
            _dbContext.InstructorTeachingPreferences.Add(prefs);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return prefs;
    }

    public async Task<InstructorTeachingPreference> UpdateTeachingPreferencesAsync(Guid userId, InstructorTeachingPreference input, CancellationToken cancellationToken)
    {
        var prefs = await GetOrCreateTeachingPreferencesAsync(userId, cancellationToken);
        
        prefs.PreferredTeachingLanguage = input.PreferredTeachingLanguage;
        prefs.AdditionalTeachingLanguagesJson = input.AdditionalTeachingLanguagesJson;
        prefs.AvailableDaysJson = input.AvailableDaysJson;
        prefs.PreferredStartTime = input.PreferredStartTime;
        prefs.PreferredEndTime = input.PreferredEndTime;
        prefs.TimeZone = input.TimeZone;
        prefs.TemporaryUnavailabilityJson = input.TemporaryUnavailabilityJson;
        prefs.DefaultCourseLanguage = input.DefaultCourseLanguage;
        prefs.DefaultLessonVisibility = input.DefaultLessonVisibility;
        prefs.DefaultContentOrganization = input.DefaultContentOrganization;
        prefs.DefaultCommunicationSettingsJson = input.DefaultCommunicationSettingsJson;
        prefs.PreferredLiveSessionDurationMinutes = input.PreferredLiveSessionDurationMinutes;
        prefs.DefaultSchedulingBufferMinutes = input.DefaultSchedulingBufferMinutes;
        prefs.DefaultCourseCategory = input.DefaultCourseCategory;
        prefs.DefaultAssignmentSubmissionPreferencesJson = input.DefaultAssignmentSubmissionPreferencesJson;
        prefs.DefaultQuizSettingsJson = input.DefaultQuizSettingsJson;
        prefs.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return prefs;
    }

    public async Task<InstructorWorkspacePreference> GetOrCreateWorkspacePreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var prefs = await _dbContext.InstructorWorkspacePreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        if (prefs is null)
        {
            prefs = new InstructorWorkspacePreference { UserId = userId };
            _dbContext.InstructorWorkspacePreferences.Add(prefs);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return prefs;
    }

    public async Task<InstructorWorkspacePreference> UpdateWorkspacePreferencesAsync(Guid userId, InstructorWorkspacePreference input, CancellationToken cancellationToken)
    {
        var prefs = await GetOrCreateWorkspacePreferencesAsync(userId, cancellationToken);
        
        prefs.VisibleWidgetsJson = input.VisibleWidgetsJson;
        prefs.WidgetOrderJson = input.WidgetOrderJson;
        prefs.QuickActionsJson = input.QuickActionsJson;
        prefs.DefaultDashboardLayoutJson = input.DefaultDashboardLayoutJson;
        prefs.RecentlyUsedModulesJson = input.RecentlyUsedModulesJson;
        prefs.DefaultTablePageSize = input.DefaultTablePageSize;
        prefs.DefaultTableSortJson = input.DefaultTableSortJson;
        prefs.DefaultColumnVisibilityJson = input.DefaultColumnVisibilityJson;
        prefs.TableDensity = input.TableDensity;
        prefs.PreferredStartingPage = input.PreferredStartingPage;
        prefs.SidebarCollapsed = input.SidebarCollapsed;
        prefs.RecentlyVisitedPagesJson = input.RecentlyVisitedPagesJson;
        prefs.FavoriteNavigationItemsJson = input.FavoriteNavigationItemsJson;
        prefs.SavedViewsJson = input.SavedViewsJson;
        prefs.KeyboardShortcutsEnabled = input.KeyboardShortcutsEnabled;
        prefs.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return prefs;
    }

    public async Task<InstructorCalendarPreference> GetOrCreateCalendarPreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var prefs = await _dbContext.InstructorCalendarPreferences
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        
        if (prefs is null)
        {
            prefs = new InstructorCalendarPreference { UserId = userId };
            _dbContext.InstructorCalendarPreferences.Add(prefs);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return prefs;
    }

    public async Task<InstructorCalendarPreference> UpdateCalendarPreferencesAsync(Guid userId, InstructorCalendarPreference input, CancellationToken cancellationToken)
    {
        var prefs = await GetOrCreateCalendarPreferencesAsync(userId, cancellationToken);
        
        prefs.TimeZone = input.TimeZone;
        prefs.WeekStartsOn = input.WeekStartsOn;
        prefs.DefaultView = input.DefaultView;
        prefs.TimeFormat = input.TimeFormat;
        prefs.DefaultEventDurationMinutes = input.DefaultEventDurationMinutes;
        prefs.DefaultReminderIntervalsJson = input.DefaultReminderIntervalsJson;
        prefs.CalendarColorsJson = input.CalendarColorsJson;
        prefs.AvailabilityDisplayJson = input.AvailabilityDisplayJson;
        prefs.ExternalCalendarEnabled = input.ExternalCalendarEnabled;
        prefs.ExternalCalendarProvider = input.ExternalCalendarProvider;
        prefs.ExternalCalendarConfigJson = input.ExternalCalendarConfigJson;
        prefs.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return prefs;
    }

    public async Task<InstructorCommunicationConsent> GetOrCreateCommunicationConsentAsync(Guid userId, CancellationToken cancellationToken)
    {
        var consent = await _dbContext.InstructorCommunicationConsents
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        
        if (consent is null)
        {
            consent = new InstructorCommunicationConsent { UserId = userId };
            _dbContext.InstructorCommunicationConsents.Add(consent);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return consent;
    }

    public async Task<InstructorCommunicationConsent> UpdateCommunicationConsentAsync(Guid userId, InstructorCommunicationConsent input, CancellationToken cancellationToken)
    {
        var consent = await GetOrCreateCommunicationConsentAsync(userId, cancellationToken);
        
        consent.ProductAnnouncements = input.ProductAnnouncements;
        consent.PlatformNews = input.PlatformNews;
        consent.EducationalUpdates = input.EducationalUpdates;
        consent.PromotionalEmails = input.PromotionalEmails;
        consent.CommunityUpdates = input.CommunityUpdates;
        consent.TeachingRecommendations = input.TeachingRecommendations;
        consent.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return consent;
    }

    public async Task<IReadOnlyList<InstructorSavedView>> GetSavedViewsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _dbContext.InstructorSavedViews
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.Module)
            .ThenBy(v => v.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<InstructorSavedView> CreateSavedViewAsync(Guid userId, InstructorSavedView input, CancellationToken cancellationToken)
    {
        var view = new InstructorSavedView
        {
            UserId = userId,
            Name = input.Name,
            Module = input.Module,
            FiltersJson = input.FiltersJson,
            SortJson = input.SortJson,
            ColumnVisibilityJson = input.ColumnVisibilityJson,
            IsDefault = input.IsDefault
        };
        _dbContext.InstructorSavedViews.Add(view);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return view;
    }

    public async Task<InstructorSavedView?> UpdateSavedViewAsync(Guid userId, Guid viewId, InstructorSavedView input, CancellationToken cancellationToken)
    {
        var view = await _dbContext.InstructorSavedViews
            .FirstOrDefaultAsync(v => v.Id == viewId && v.UserId == userId, cancellationToken);
        
        if (view is null) return null;

        view.Name = input.Name;
        view.Module = input.Module;
        view.FiltersJson = input.FiltersJson;
        view.SortJson = input.SortJson;
        view.ColumnVisibilityJson = input.ColumnVisibilityJson;
        view.IsDefault = input.IsDefault;
        view.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return view;
    }

    public async Task<bool> DeleteSavedViewAsync(Guid userId, Guid viewId, CancellationToken cancellationToken)
    {
        var view = await _dbContext.InstructorSavedViews
            .FirstOrDefaultAsync(v => v.Id == viewId && v.UserId == userId, cancellationToken);
        
        if (view is null) return false;

        _dbContext.InstructorSavedViews.Remove(view);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task LogSettingsChangeAsync(Guid userId, string category, string key, string previousValue, string newValue, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var audit = new InstructorSettingsAuditLog
        {
            UserId = userId,
            SettingCategory = category,
            SettingKey = key,
            PreviousValueJson = previousValue,
            NewValueJson = newValue,
            IpAddress = httpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = httpContext.Request.Headers.UserAgent.ToString()
        };
        _dbContext.InstructorSettingsAuditLogs.Add(audit);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}