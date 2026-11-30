using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Notifications;

public sealed class EmailTemplateService(ApplicationDbContext dbContext)
{
    private static readonly (string Key, string Subject, string Body)[] Defaults =
    [
        ("welcome", "Welcome to {{AppName}}, {{FirstName}}!",
            "<p>Hi {{FirstName}},</p><p>Welcome to {{AppName}}. Your account is ready.</p><p><a href=\"{{Link}}\">Get started</a></p>"),
        ("email-verification", "Verify your email, {{FirstName}}",
            "<p>Hi {{FirstName}},</p><p>Please confirm your email address to activate your account.</p><p><a href=\"{{Link}}\">Verify email</a></p>"),
        ("password-reset", "Reset your {{AppName}} password",
            "<p>Hi {{FirstName}},</p><p>We received a request to reset your password. This link expires shortly.</p><p><a href=\"{{Link}}\">Reset password</a></p><p>If you did not request this, you can ignore this email.</p>"),
        ("enrollment", "You're enrolled: {{Title}}",
            "<p>Hi {{FirstName}},</p><p>You have been enrolled in <strong>{{Title}}</strong>.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">Continue learning</a></p>"),
        ("payment-receipt", "Payment received — {{Title}}",
            "<p>Hi {{FirstName}},</p><p>We received your payment.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">View receipt</a></p>"),
        ("exam-reminder", "Reminder: {{Title}}",
            "<p>Hi {{FirstName}},</p><p>This is a reminder about {{Title}}.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">View details</a></p>"),
        ("assignment-deadline", "Assignment due soon: {{Title}}",
            "<p>Hi {{FirstName}},</p><p><strong>{{Title}}</strong> is due soon.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">Open assignment</a></p>"),
        ("certificate", "Your certificate is ready, {{FirstName}}",
            "<p>Hi {{FirstName}},</p><p>Congratulations! Your certificate for {{Title}} is ready.</p><p><a href=\"{{Link}}\">View certificate</a></p>")
    ];

    public async Task EnsureSeededAsync(CancellationToken cancellationToken)
    {
        var existingKeys = await dbContext.EmailTemplates.AsNoTracking()
            .Select(template => template.Key).ToListAsync(cancellationToken);
        var existing = existingKeys.ToHashSet(StringComparer.Ordinal);
        var missing = Defaults.Where(template => !existing.Contains(template.Key)).ToList();
        if (missing.Count == 0) return;

        foreach (var template in missing)
        {
            dbContext.EmailTemplates.Add(new EmailTemplate
            {
                Key = template.Key,
                Subject = template.Subject,
                BodyHtml = template.Body
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<RenderedMessage> RenderAsync(
        string? templateKey,
        NotificationDispatch dispatch,
        CancellationToken cancellationToken)
    {
        var model = BuildModel(dispatch);

        if (string.IsNullOrWhiteSpace(templateKey))
        {
            return new RenderedMessage(dispatch.Title, WrapDefault(dispatch, model));
        }

        var template = await dbContext.EmailTemplates.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Key == templateKey && item.IsActive, cancellationToken);
        if (template is null)
        {
            return new RenderedMessage(dispatch.Title, WrapDefault(dispatch, model));
        }

        return new RenderedMessage(Apply(template.Subject, model), Apply(template.BodyHtml, model));
    }

    private static Dictionary<string, string> BuildModel(NotificationDispatch dispatch) => new(StringComparer.Ordinal)
    {
        ["FirstName"] = Encode(dispatch.FirstName),
        ["LastName"] = Encode(dispatch.LastName),
        ["FullName"] = Encode($"{dispatch.FirstName} {dispatch.LastName}".Trim()),
        ["Title"] = Encode(dispatch.Title),
        ["Message"] = Encode(dispatch.Message),
        ["Link"] = Encode(dispatch.Link ?? string.Empty),
        ["Category"] = Encode(dispatch.Category.ToString()),
        ["Date"] = Encode(DateTimeOffset.UtcNow.ToString("u")),
        ["AppName"] = "Alpha Medical Academy"
    };

    private static string WrapDefault(NotificationDispatch dispatch, IReadOnlyDictionary<string, string> model)
    {
        var body = $"<p>Hi {model["FirstName"]},</p><p>{model["Message"]}</p>";
        if (!string.IsNullOrWhiteSpace(dispatch.Link))
        {
            body += $"<p><a href=\"{model["Link"]}\">Open Alpha Medical Academy</a></p>";
        }

        return body;
    }

    private static string Encode(string value) => System.Net.WebUtility.HtmlEncode(value);

    private static string Apply(string template, IReadOnlyDictionary<string, string> model)
    {
        var result = template;
        foreach (var (key, value) in model)
        {
            result = result.Replace($"{{{{{key}}}}}", value, StringComparison.Ordinal);
        }

        return result;
    }
}