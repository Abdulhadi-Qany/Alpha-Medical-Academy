using System.Globalization;
using System.Text;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.Extensions.Options;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AlphaMedicalAcademy.Server.Services;

public sealed class CertificatePdfService(IOptions<ApplicationFoundationOptions> foundationOptions)
{
    private readonly ApplicationFoundationOptions _foundation = foundationOptions.Value;

    public byte[] Generate(CourseCertificate certificate, CertificateTemplate? template)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var language = template?.Language ?? "en";
        var isRtl = template?.IsRtl ?? (language is "fa" or "ps");
        
        var heading = GetLocalizedText(template?.Heading, template?.HeadingFa, template?.HeadingPs, language, "Certificate of Completion");
        var subheading = GetLocalizedText(template?.Subheading, template?.SubheadingFa, template?.SubheadingPs, language);
        var instructor = certificate.InstructorName ?? GetLocalizedText(template?.InstructorDetails, template?.InstructorDetailsFa, template?.InstructorDetailsPs, language);
        var background = SafeColor(template?.BackgroundColor, "#ffffff");
        var border = SafeColor(template?.BorderColor, "#0b3d91");
        var borderWidth = template?.BorderWidth is > 0 and <= 20 ? template!.BorderWidth : 2;
        var recipient = certificate.RecipientName;
        var courseTitle = certificate.CourseTitle;
        var completionDate = (certificate.CompletionDateUtc ?? certificate.IssuedAtUtc)
            .ToString("dd MMMM yyyy", CultureInfo.InvariantCulture);
        var certificateTypeText = GetCertificateTypeText(certificate.CertificateType, language);
        var learningHoursText = certificate.LearningHours > 0 
            ? (language switch
            {
                "fa" => $"ساعات یادگیری: {certificate.LearningHours}",
                "ps" => $"ساعات یادگیری: {certificate.LearningHours}",
                _ => $"Learning Hours: {certificate.LearningHours}"
            })
            : null;
        var verificationUrl = BuildVerificationUrl(certificate);
        var qrBytes = GenerateQr(verificationUrl);
        var logoBytes = DecodeDataUrl(template?.AcademyLogo);
        var signatures = ParseSignatures(template?.SignatureFieldsJson);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.Background().Background(background);
                page.DefaultTextStyle(x => x.FontFamily(isRtl ? "Noto Sans Arabic" : "Helvetica"));

                page.Content().Border(borderWidth).BorderColor(border).Padding(28).Column(column =>
                {
                    column.Spacing(8);

                    if (logoBytes is { Length: > 0 })
                        column.Item().AlignCenter().Width(120).Image(logoBytes).FitWidth();

                    column.Item().AlignCenter().Text(heading).FontSize(30).Bold().FontColor(border);
                    if (!string.IsNullOrWhiteSpace(subheading))
                        column.Item().AlignCenter().Text(subheading).FontSize(13).FontColor("#555555");

                    var presentedText = language switch
                    {
                        "fa" => "این گواهی‌نامه به افتخار تقدیم می‌شود به",
                        "ps" => "دا گواهینامه با غرور پرisle pära",
                        _ => "This certificate is proudly presented to"
                    };
                    column.Item().AlignCenter().Text(presentedText).FontSize(12).FontColor("#555555");
                    column.Item().AlignCenter().Text(recipient).FontSize(34).Bold().FontColor("#111111");

                    var forCourseText = language switch
                    {
                        "fa" => "برای موفقیت‌آمیز تکمیل دوره",
                        "ps" => "له كورس completarولو",
                        _ => "for successfully completing the course"
                    };
                    column.Item().AlignCenter().Text(forCourseText).FontSize(12).FontColor("#555555");
                    column.Item().AlignCenter().Text(courseTitle).FontSize(22).Bold().FontColor(border);

                    if (!string.IsNullOrWhiteSpace(certificateTypeText))
                    {
                        column.Item().AlignCenter().Text(certificateTypeText).FontSize(12).FontColor("#555555");
                    }

                    if (!string.IsNullOrWhiteSpace(learningHoursText))
                    {
                        column.Item().AlignCenter().Text(learningHoursText).FontSize(11).FontColor("#555555");
                    }

                    if (!string.IsNullOrWhiteSpace(instructor))
                    {
                        var instructorLabel = language switch
                        {
                            "fa" => "مدرس",
                            "ps" => "مدرس",
                            _ => "Instructor"
                        };
                        column.Item().AlignCenter().Text($"{instructorLabel}: {instructor}").FontSize(11).FontColor("#555555");
                    }

                    var completedLabel = language switch
                    {
                        "fa" => "تکمیل شده در",
                        "ps" => "تکمیل شوی",
                        _ => "Completed on"
                    };
                    column.Item().AlignCenter().Text($"{completedLabel} {completionDate}").FontSize(11).FontColor("#555555");

                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Column(signatureColumn =>
                        {
                            foreach (var signature in signatures)
                            {
                                if (signature.Image is { Length: > 0 })
                                    signatureColumn.Item().Width(140).Image(signature.Image).FitWidth();
                                signatureColumn.Item().Text(signature.Name).FontSize(11).Bold();
                                if (!string.IsNullOrWhiteSpace(signature.Title))
                                    signatureColumn.Item().Text(signature.Title).FontSize(9).FontColor("#555555");
                            }
                        });

                        row.RelativeItem().AlignRight().Column(qrColumn =>
                        {
                            if (qrBytes is { Length: > 0 })
                                qrColumn.Item().AlignRight().Width(90).Image(qrBytes).FitWidth();
                            qrColumn.Item().AlignRight().Text($"Certificate No. {certificate.CertificateNumber}")
                                .FontSize(8).FontColor("#555555");
                            if (!string.IsNullOrWhiteSpace(certificate.VerificationCode))
                                qrColumn.Item().AlignRight().Text($"Verification code: {certificate.VerificationCode}")
                                    .FontSize(8).FontColor("#555555");
                        });
                    });
                });
            });
        }).GeneratePdf();
    }

    private static string GetCertificateTypeText(CertificateType type, string language) => (type, language) switch
    {
        (CertificateType.Achievement, "fa") => "گواهی‌نامه دستاورد",
        (CertificateType.Achievement, "ps") => "دستاورد گواهینامه",
        (CertificateType.Achievement, _) => "Certificate of Achievement",
        
        (CertificateType.Mastery, "fa") => "گواهی‌نامه مهارت",
        (CertificateType.Mastery, "ps") => "مهارت گواهینامه",
        (CertificateType.Mastery, _) => "Certificate of Mastery",
        
        (CertificateType.Participation, "fa") => "گواهی‌نامه شرکت",
        (CertificateType.Participation, "ps") => "مشرکت گواهینامه",
        (CertificateType.Participation, _) => "Certificate of Participation",
        
        (CertificateType.ProfessionalDevelopment, "fa") => "گواهی‌نامه توسعه حرفه‌ای",
        (CertificateType.ProfessionalDevelopment, "ps") => "حرفه‌ای پرمختیا گواهینامه",
        (CertificateType.ProfessionalDevelopment, _) => "Certificate of Professional Development",
        
        _ when language == "fa" => "گواهی‌نامه تکمیل",
        _ when language == "ps" => "تکمیل گواهینامه",
        _ => "Certificate of Completion"
    };

    private static string GetLocalizedText(string? en, string? fa, string? ps, string language, string? fallback = null)
    {
        return language switch
        {
            "fa" when !string.IsNullOrWhiteSpace(fa) => fa!,
            "ps" when !string.IsNullOrWhiteSpace(ps) => ps!,
            _ when !string.IsNullOrWhiteSpace(en) => en!,
            _ => fallback ?? string.Empty
        };
    }

    private string BuildVerificationUrl(CourseCertificate certificate)
    {
        var baseUrl = string.IsNullOrWhiteSpace(_foundation.ClientBaseUrl)
            ? "https://localhost:48840"
            : _foundation.ClientBaseUrl!.TrimEnd('/');
        var url = $"{baseUrl}/certificates/verify/{certificate.CertificateNumber}";
        var token = !string.IsNullOrWhiteSpace(certificate.VerificationToken)
            ? certificate.VerificationToken
            : certificate.VerificationCode;
        if (!string.IsNullOrWhiteSpace(token))
            url += $"?token={Uri.EscapeDataString(token!)}";
        return url;
    }

    private static byte[]? GenerateQr(string content)
    {
        try
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
            var png = new PngByteQRCode(data);
            return png.GetGraphic(24);
        }
        catch
        {
            return null;
        }
    }

    private static byte[]? DecodeDataUrl(string? dataUrl)
    {
        if (string.IsNullOrWhiteSpace(dataUrl)) return null;
        var comma = dataUrl.IndexOf(',');
        if (comma < 0) return null;
        var header = dataUrl[..comma];
        var payload = dataUrl[(comma + 1)..];
        if (!header.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) return null;
        try
        {
            return header.Contains(";base64", StringComparison.OrdinalIgnoreCase)
                ? Convert.FromBase64String(payload)
                : Encoding.UTF8.GetBytes(Uri.UnescapeDataString(payload));
        }
        catch
        {
            return null;
        }
    }

    private static IReadOnlyList<SignatureBlock> ParseSignatures(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<SignatureBlock>();
        try
        {
            var raw = JsonSerializer.Deserialize<List<SignatureDto>>(json);
            if (raw is null) return Array.Empty<SignatureBlock>();
            return raw.Select(s => new SignatureBlock(
                s.Name ?? string.Empty,
                s.Title,
                DecodeDataUrl(s.Image))).ToList();
        }
        catch
        {
            return Array.Empty<SignatureBlock>();
        }
    }

    private static string SafeColor(string? color, string fallback) =>
        !string.IsNullOrWhiteSpace(color) && color.TrimStart().StartsWith('#') ? color : fallback;

    private sealed record SignatureBlock(string Name, string? Title, byte[]? Image);

    private sealed record SignatureDto(string? Name, string? Title, string? Image);
}