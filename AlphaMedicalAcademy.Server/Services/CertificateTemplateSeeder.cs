using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services;

public static class CertificateTemplateSeeder
{
    public static async Task SeedAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.CertificateTemplates.AnyAsync(cancellationToken)) return;

        dbContext.CertificateTemplates.Add(new CertificateTemplate
        {
            Id = Guid.NewGuid(),
            Name = "Default Completion Certificate",
            Heading = "Certificate of Completion",
            Subheading = "Alpha Medical Academy",
            StudentNamePlacement = "center",
            CourseTitlePlacement = "center",
            InstructorDetails = null,
            CompletionDatePlacement = "bottom",
            CertificateNumberPlacement = "bottom-right",
            SignatureFieldsJson = "[]",
            QrPlacement = "bottom-right",
            BackgroundColor = "#ffffff",
            BorderColor = "#0b3d91",
            BorderWidth = 3,
            IsDefault = true
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}