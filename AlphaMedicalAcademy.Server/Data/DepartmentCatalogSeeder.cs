using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Data;

public static class DepartmentCatalogSeeder
{
    private static readonly string[] InitialDepartments =
    [
        "Medicine", "Nursing", "Pharmacy", "Dentistry", "Midwifery", "Public Health",
        "Medical Laboratory Sciences", "Radiology", "Anesthesia", "Surgery", "Emergency Medicine",
        "Pediatrics", "Obstetrics and Gynecology", "Anatomy", "Physiology", "Pharmacology",
        "Pathology", "Microbiology", "Medical Ethics", "Healthcare Management"
    ];

    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        var existingNames = await context.Departments
            .Select(department => department.Name)
            .ToListAsync(cancellationToken);
        var existing = existingNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow;
        var missing = InitialDepartments
            .Where(name => !existing.Contains(name))
            .Select(name => new Department
            {
                Id = Guid.NewGuid(),
                Name = name,
                Slug = Slugify(name),
                Description = string.Empty,
                IsActive = true,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            })
            .ToArray();

        if (missing.Length > 0)
        {
            await context.Departments.AddRangeAsync(missing, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static string Slugify(string value) =>
        string.Join('-', value.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
