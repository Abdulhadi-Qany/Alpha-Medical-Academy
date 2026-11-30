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

    public async Task<bool> IsChannelEnabledAsync(
        Guid userId,
        NotificationCategory category,
        NotificationChannel channel,
        CancellationToken cancellationToken)
    {
        var preference = await dbContext.NotificationPreferences.AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == userId && item.Category == category, cancellationToken);
        return IsEnabled(preference, channel);
    }

    private NotificationPreferenceDto Default(NotificationCategory category) => new(
        category,
        InApp: true,
        Email: category is not NotificationCategory.Message and not NotificationCategory.Announcement,
        Sms: false,
        WebPush: false);

    private bool IsEnabled(NotificationPreference? preference, NotificationChannel channel)
    {
        var defaults = Default(preference?.Category ?? NotificationCategory.Other);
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