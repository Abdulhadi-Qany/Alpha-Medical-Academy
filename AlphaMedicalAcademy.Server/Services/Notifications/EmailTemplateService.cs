using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Notifications;

public sealed class EmailTemplateService(ApplicationDbContext dbContext)
{
    private static readonly (string Key, string Culture, string Subject, string Body)[] Defaults =
    [
        ("welcome", "en", "Welcome to {{AppName}}, {{FirstName}}!",
            "<p>Hi {{FirstName}},</p><p>Welcome to {{AppName}}. Your account is ready.</p><p><a href=\"{{Link}}\">Get started</a></p>"),
        ("welcome", "fa", "خوش آمدید به {{AppName}}، {{FirstName}}!",
            "<p>سلام {{FirstName}}،</p><p>خوش آمدید به {{AppName}}. حساب کاربری شما آماده است.</p><p><a href=\"{{Link}}\">شروع کنید</a></p>"),
        ("welcome", "ps", "{{AppName}} ته ښه راغلاست، {{FirstName}}!",
            "<p>سلام {{FirstName}}،</p><p>ټه به {{AppName}} ته ښه راغلاست. ستاسو حساب تیار دی.</p><p><a href=\"{{Link}}\">پیل وکړه</a></p>"),
        ("email-verification", "en", "Verify your email, {{FirstName}}",
            "<p>Hi {{FirstName}},</p><p>Please confirm your email address to activate your account.</p><p><a href=\"{{Link}}\">Verify email</a></p>"),
        ("email-verification", "fa", "ایمیل خود را تأیید کنید، {{FirstName}}",
            "<p>سلام {{FirstName}}،</p><p>لطفاً آدرس ایمیل خود را تأیید کنید تا حساب کاربری فعال شود.</p><p><a href=\"{{Link}}\">تأیید ایمیل</a></p>"),
        ("email-verification", "ps", "خپره ستاسو برید کرئ، {{FirstName}}",
            "<p>سلام {{FirstName}}،</p><p>مهربانۍ ستاسو برید پته وریکرئ ته ستاسو حساب فعال شي.</p><p><a href=\"{{Link}}\">برید وریکرئ</a></p>"),
        ("password-reset", "en", "Reset your {{AppName}} password",
            "<p>Hi {{FirstName}},</p><p>We received a request to reset your password. This link expires shortly.</p><p><a href=\"{{Link}}\">Reset password</a></p><p>If you did not request this, you can ignore this email.</p>"),
        ("password-reset", "fa", "بازیابی رمز عبور {{AppName}}",
            "<p>سلام {{FirstName}}،</p><p>ما درخواستی برای بازنشانی رمز عبور دریافت کردیم. این لینک به زودی منقضی می‌شود.</p><p><a href=\"{{Link}}\">بازیابی رمز عبور</a></p><p>اگر این درخواست را ندادید، می‌توانید این ایمیل را نادیده بگیرید.</p>"),
        ("password-reset", "ps", "{{AppName}} د رمز وړیا ولاړه",
            "<p>سلام {{FirstName}}،</p><p>موږ د ستاسو رمز وړیا غوښتنه وریلی. دا لنک به زودی منقضی کیږي.</p><p><a href=\"{{Link}}\">رمز وړیا ولاړه</a></p><p>که تاسو دا غوښتنه نه وکړه، تاسو کولی شئ دا برید لات کړئ.</p>"),
        ("enrollment", "en", "You're enrolled: {{Title}}",
            "<p>Hi {{FirstName}},</p><p>You have been enrolled in <strong>{{Title}}</strong>.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">Continue learning</a></p>"),
        ("enrollment", "fa", "شما ثبت‌نام شده‌اید: {{Title}}",
            "<p>سلام {{FirstName}}،</p><p>شما در <strong>{{Title}}</strong> ثبت‌نام کرده‌اید.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">ادامه یادگیری</a></p>"),
        ("enrollment", "ps", "تاسو داخل شوی: {{Title}}",
            "<p>سلام {{FirstName}}،</p><p>تاسو په <strong>{{Title}}</strong> کی داخل شوی.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">ورد کړئ</a></p>"),
        ("payment-receipt", "en", "Payment received — {{Title}}",
            "<p>Hi {{FirstName}},</p><p>We received your payment.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">View receipt</a></p>"),
        ("payment-receipt", "fa", "پرداخت دریافت شد — {{Title}}",
            "<p>سلام {{FirstName}}،</p><p>ما پرداخت شما را دریافت کردیم.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">مشاهده رسید</a></p>"),
        ("payment-receipt", "ps", "پرداخت ترلاسه شوه — {{Title}}",
            "<p>سلام {{FirstName}}،</p><p>موږ ستاسو پرداخت ترلاسه کړی.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">رسید وګورئ</a></p>"),
        ("exam-reminder", "en", "Reminder: {{Title}}",
            "<p>Hi {{FirstName}},</p><p>This is a reminder about {{Title}}.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">View details</a></p>"),
        ("exam-reminder", "fa", "یادآوری: {{Title}}",
            "<p>سلام {{FirstName}}،</p><p>این یک یادآوری درباره {{Title}} است.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">مشاهده جزئیات</a></p>"),
        ("exam-reminder", "ps", "یاداوړه: {{Title}}",
            "<p>سلام {{FirstName}}،</p><p>دا د {{Title}} په اړه یو یاداوړه دی.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">وګورئ</a></p>"),
        ("assignment-deadline", "en", "Assignment due soon: {{Title}}",
            "<p>Hi {{FirstName}},</p><p><strong>{{Title}}</strong> is due soon.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">Open assignment</a></p>"),
        ("assignment-deadline", "fa", "وظیفه به‌زودی سررسید دارد: {{Title}}",
            "<p>سلام {{FirstName}}،</p><p><strong>{{Title}}</strong> به‌زودی سررسید دارد.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">باز کردن وظیفه</a></p>"),
        ("assignment-deadline", "ps", "وظيفه له نږدې سره سررسید لري: {{Title}}",
            "<p>سلام {{FirstName}}،</p><p><strong>{{Title}}</strong> له نږدې سره سررسید لري.</p><p>{{Message}}</p><p><a href=\"{{Link}}\">وظيفه وکړه</a></p>"),
        ("certificate", "en", "Your certificate is ready, {{FirstName}}",
            "<p>Hi {{FirstName}},</p><p>Congratulations! Your certificate for {{Title}} is ready.</p><p><a href=\"{{Link}}\">View certificate</a></p>"),
        ("certificate", "fa", "گواهینامه‌تان آماده است، {{FirstName}}",
            "<p>سلام {{FirstName}}،</p><p>تبریک! گواهینامه شما برای {{Title}} آماده است.</p><p><a href=\"{{Link}}\">مشاهده گواهینامه</a></p>"),
        ("certificate", "ps", "ستاسو سند تیار دی، {{FirstName}}",
            "<p>سلام {{FirstName}}،</p><p>مبارک شي! ستاسو سند لپاره {{Title}} تیار دی.</p><p><a href=\"{{Link}}\">سند وګورئ</a></p>")
    ];

    public async Task EnsureSeededAsync(CancellationToken cancellationToken)
    {
        var existingKeys = await dbContext.EmailTemplates.AsNoTracking()
            .Select(template => new { template.Key, template.Culture }).ToListAsync(cancellationToken);
        var existing = existingKeys.Select(k => $"{k.Key}|{k.Culture}").ToHashSet(StringComparer.Ordinal);
        var missing = Defaults.Where(template => !existing.Contains($"{template.Key}|{template.Culture}")).ToList();
        if (missing.Count == 0) return;

        foreach (var template in missing)
        {
            dbContext.EmailTemplates.Add(new EmailTemplate
            {
                Key = template.Key,
                Culture = template.Culture,
                Subject = template.Subject,
                BodyHtml = template.Body
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EmailTemplate>> GetTemplatesAsync(CancellationToken cancellationToken)
    {
        return await dbContext.EmailTemplates.AsNoTracking()
            .OrderBy(t => t.Key)
            .ThenBy(t => t.Culture)
            .ToListAsync(cancellationToken);
    }

    public async Task<EmailTemplate?> GetTemplateAsync(string key, string culture, CancellationToken cancellationToken)
    {
        return await dbContext.EmailTemplates.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Key == key && t.Culture == culture, cancellationToken);
    }

    public async Task<EmailTemplate> UpdateTemplateAsync(
        string key,
        string culture,
        string subject,
        string bodyHtml,
        string? changedByUserId,
        string? changeReason,
        CancellationToken cancellationToken)
    {
        var template = await dbContext.EmailTemplates
            .Include(t => t.Versions)
            .FirstOrDefaultAsync(t => t.Key == key && t.Culture == culture, cancellationToken);

        if (template is null)
        {
            template = new EmailTemplate
            {
                Key = key,
                Culture = culture,
                Subject = subject,
                BodyHtml = bodyHtml,
                IsActive = true
            };
            dbContext.EmailTemplates.Add(template);
            await dbContext.SaveChangesAsync(cancellationToken);

            var version = new EmailTemplateVersion
            {
                EmailTemplateId = template.Id,
                Version = 1,
                Culture = culture,
                Subject = subject,
                BodyHtml = bodyHtml,
                ChangedByUserId = changedByUserId,
                ChangeReason = changeReason ?? "Initial creation"
            };
            dbContext.EmailTemplateVersions.Add(version);
            await dbContext.SaveChangesAsync(cancellationToken);
            return template;
        }

        var nextVersion = template.Versions.Count > 0 ? template.Versions.Max(v => v.Version) + 1 : 1;

        var previousVersion = new EmailTemplateVersion
        {
            EmailTemplateId = template.Id,
            Version = nextVersion,
            Culture = culture,
            Subject = template.Subject,
            BodyHtml = template.BodyHtml,
            ChangedByUserId = changedByUserId,
            ChangeReason = changeReason ?? "Updated"
        };
        dbContext.EmailTemplateVersions.Add(previousVersion);

        template.Subject = subject;
        template.BodyHtml = bodyHtml;
        template.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return template;
    }

    public async Task<IReadOnlyList<EmailTemplateVersion>> GetTemplateVersionsAsync(string key, string culture, CancellationToken cancellationToken)
    {
        var template = await dbContext.EmailTemplates.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Key == key && t.Culture == culture, cancellationToken);
        if (template is null) return [];

        return await dbContext.EmailTemplateVersions.AsNoTracking()
            .Where(v => v.EmailTemplateId == template.Id)
            .OrderByDescending(v => v.Version)
            .ToListAsync(cancellationToken);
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

        var culture = dispatch.Culture ?? "en";

        var template = await dbContext.EmailTemplates.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Key == templateKey && item.Culture == culture && item.IsActive, cancellationToken);
        
        // Fallback to English if culture-specific template not found
        if (template is null && culture != "en")
        {
            template = await dbContext.EmailTemplates.AsNoTracking()
                .FirstOrDefaultAsync(item => item.Key == templateKey && item.Culture == "en" && item.IsActive, cancellationToken);
        }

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

public sealed record RenderedMessage(string Subject, string BodyHtml);