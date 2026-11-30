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

        var heading = template?.Heading is { Length: > 0 } ? template.Heading : "Certificate of Completion";
        var background = SafeColor(template?.BackgroundColor, "#ffffff");
        var border = SafeColor(template?.BorderColor, "#0b3d91");
        var borderWidth = template?.BorderWidth is > 0 and <= 20 ? template!.BorderWidth : 2;
        var recipient = certificate.RecipientName;
        var courseTitle = certificate.CourseTitle;
        var instructor = certificate.InstructorName ?? template?.InstructorDetails;
        var completionDate = (certificate.CompletionDateUtc ?? certificate.IssuedAtUtc)
            .ToString("dd MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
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

                page.Content().Border(borderWidth).BorderColor(border).Padding(28).Column(column =>
                {
                    column.Spacing(8);

                    if (logoBytes is { Length: > 0 })
                        column.Item().AlignCenter().Width(120).Image(logoBytes).FitWidth();

                    column.Item().AlignCenter().Text(heading).FontSize(30).Bold().FontColor(border);
                    if (!string.IsNullOrWhiteSpace(template?.Subheading))
                        column.Item().AlignCenter().Text(template!.Subheading!).FontSize(13).FontColor("#555555");

                    column.Item().AlignCenter().Text("This certificate is proudly presented to").FontSize(12).FontColor("#555555");
                    column.Item().AlignCenter().Text(recipient).FontSize(34).Bold().FontColor("#111111");
                    column.Item().AlignCenter().Text("for successfully completing the course").FontSize(12).FontColor("#555555");
                    column.Item().AlignCenter().Text(courseTitle).FontSize(22).Bold().FontColor(border);

                    if (!string.IsNullOrWhiteSpace(instructor))
                        column.Item().AlignCenter().Text($"Instructor: {instructor}").FontSize(11).FontColor("#555555");

                    column.Item().AlignCenter().Text($"Completed on {completionDate}").FontSize(11).FontColor("#555555");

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

    private string BuildVerificationUrl(CourseCertificate certificate)
    {
        var baseUrl = string.IsNullOrWhiteSpace(_foundation.ClientBaseUrl)
            ? "https://localhost:48840"
            : _foundation.ClientBaseUrl!.TrimEnd('/');
        var url = $"{baseUrl}/certificates/verify/{certificate.CertificateNumber}";
        if (!string.IsNullOrWhiteSpace(certificate.VerificationCode))
            url += $"?code={Uri.EscapeDataString(certificate.VerificationCode)}";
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
                : System.Text.Encoding.UTF8.GetBytes(Uri.UnescapeDataString(payload));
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