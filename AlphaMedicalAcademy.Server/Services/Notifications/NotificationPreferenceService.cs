using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AlphaMedicalAcademy.Server.Services.Notifications;

public sealed record NotificationPreferenceDto(
    NotificationCategory Category,
    bool InApp,
    bool Email,
    bool Sms,
    bool WebPush);

public sealed record NotificationChannelStatusDto(
    NotificationCategory Category,
    NotificationChannel Channel,
    bool IsEnabled,
    bool IsUnsubscribed,
    bool HasConsent);

public sealed class NotificationPreferenceService(
    ApplicationDbContext dbContext,
    IOptions<NotificationOptions> options)
{
    private readonly NotificationOptions _options = options.Value;

    public async Task<IReadOnlyList<NotificationPreferenceDto>> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var stored = await dbContext.NotificationPreferences.AsNoTracking()
            .Where(preference => preference.UserId == userId)
            .ToDictionaryAsync(preference => preference.Category, cancellationToken);

        return Enum.GetValues<NotificationCategory>()
            .Select(category => stored.TryGetValue(category, out var preference)
                ? new NotificationPreferenceDto(category, preference.InApp, preference.Email, preference.Sms, preference.WebPush)
                : Default(category))
            .ToList();
    }

    public async Task<IReadOnlyList<NotificationChannelStatusDto>> GetChannelStatusAsync(Guid userId, CancellationToken cancellationToken)
    {
        var preferences = await dbContext.NotificationPreferences.AsNoTracking()
            .Where(preference => preference.UserId == userId)
            .ToDictionaryAsync(preference => preference.Category, cancellationToken);

        var unsubscribes = await dbContext.NotificationUnsubscribes.AsNoTracking()
            .Where(u => u.UserId == userId)
            .ToListAsync(cancellationToken);

        var consents = await dbContext.NotificationConsents.AsNoTracking()
            .Where(c => c.UserId == userId)
            .ToListAsync(cancellationToken);

        var results = new List<NotificationChannelStatusDto>();

        foreach (var category in Enum.GetValues<NotificationCategory>())
        {
            var preference = preferences.TryGetValue(category, out var p) ? p : null;
            var defaults = Default(category);

            foreach (var channel in Enum.GetValues<NotificationChannel>())
            {
                var isEnabled = IsEnabled(preference, channel, defaults);
                var isUnsubscribed = unsubscribes.Any(u => u.Category == category && u.Channel == channel);
                var consent = consents.FirstOrDefault(c => c.Category == category && c.Channel == channel);
                var hasConsent = consent is null || consent.IsGranted;

                results.Add(new NotificationChannelStatusDto(category, channel, isEnabled, isUnsubscribed, hasConsent));
            }
        }

        return results;
    }

    public async Task SaveAsync(Guid userId, IReadOnlyList<NotificationPreferenceDto> preferences, CancellationToken cancellationToken)
    {
        var existing = await dbContext.NotificationPreferences
            .Where(preference => preference.UserId == userId)
            .ToDictionaryAsync(preference => preference.Category, cancellationToken);

        foreach (var dto in preferences)
        {
            if (existing.TryGetValue(dto.Category, out var preference))
            {
                preference.InApp = dto.InApp;
                preference.Email = dto.Email;
                preference.Sms = dto.Sms;
                preference.WebPush = dto.WebPush;
                preference.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }
            else
            {
                dbContext.NotificationPreferences.Add(new NotificationPreference
                {
                    UserId = userId,
                    Category = dto.Category,
                    InApp = dto.InApp,
                    Email = dto.Email,
                    Sms = dto.Sms,
                    WebPush = dto.WebPush
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UnsubscribeAsync(Guid userId, NotificationCategory category, NotificationChannel channel, string? reason, CancellationToken cancellationToken)
    {
        var existing = await dbContext.NotificationUnsubscribes
            .FirstOrDefaultAsync(u => u.UserId == userId && u.Category == category && u.Channel == channel, cancellationToken);

        if (existing is null)
        {
            dbContext.NotificationUnsubscribes.Add(new NotificationUnsubscribe
            {
                UserId = userId,
                Category = category,
                Channel = channel,
                Reason = reason
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task ResubscribeAsync(Guid userId, NotificationCategory category, NotificationChannel channel, CancellationToken cancellationToken)
    {
        var existing = await dbContext.NotificationUnsubscribes
            .FirstOrDefaultAsync(u => u.UserId == userId && u.Category == category && u.Channel == channel, cancellationToken);

        if (existing is not null)
        {
            dbContext.NotificationUnsubscribes.Remove(existing);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task SetConsentAsync(Guid userId, NotificationCategory category, NotificationChannel channel, bool granted, string? source, CancellationToken cancellationToken)
    {
        var existing = await dbContext.NotificationConsents
            .FirstOrDefaultAsync(c => c.UserId == userId && c.Category == category && c.Channel == channel, cancellationToken);

        if (existing is not null)
        {
            existing.IsGranted = granted;
            if (!granted) existing.RevokedAtUtc = DateTimeOffset.UtcNow;
            existing.ConsentSource = source;
        }
        else
        {
            dbContext.NotificationConsents.Add(new NotificationConsent
            {
                UserId = userId,
                Category = category,
                Channel = channel,
                IsGranted = granted,
                ConsentSource = source
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> IsChannelEnabledAsync(
        Guid userId,
        NotificationCategory category,
        NotificationChannel channel,
        CancellationToken cancellationToken)
    {
        var preference = await dbContext.NotificationPreferences.AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == userId && item.Category == category, cancellationToken);

        // Check unsubscribe
        var unsubscribe = await dbContext.NotificationUnsubscribes.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId && u.Category == category && u.Channel == channel, cancellationToken);
        if (unsubscribe is not null) return false;

        // Check consent
        var consent = await dbContext.NotificationConsents.AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId && c.Category == category && c.Channel == channel, cancellationToken);
        if (consent is not null && !consent.IsGranted) return false;

        return IsEnabled(preference, channel);
    }

    private NotificationPreferenceDto Default(NotificationCategory category) => new(
        category,
        InApp: true,
        Email: category is not NotificationCategory.Message and not NotificationCategory.Announcement,
        Sms: false,
        WebPush: false);

    private bool IsEnabled(NotificationPreference? preference, NotificationChannel channel, NotificationPreferenceDto? defaults = null)
    {
        defaults ??= Default(preference?.Category ?? NotificationCategory.Other);
        return channel switch
        {
            NotificationChannel.InApp => preference?.InApp ?? defaults.InApp,
            NotificationChannel.Email => (preference?.Email ?? defaults.Email) && _options.EmailEnabled,
            NotificationChannel.Sms => (preference?.Sms ?? defaults.Sms) && _options.SmsEnabled,
            NotificationChannel.WebPush => (preference?.WebPush ?? defaults.WebPush) && _options.WebPushEnabled,
            _ => false
        };
    }
}