namespace AlphaMedicalAcademy.Server.Data;

public sealed class Department
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NameFa { get; set; } = string.Empty;

    public string NamePs { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string DescriptionFa { get; set; } = string.Empty;

    public string DescriptionPs { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public Guid? DepartmentHeadId { get; set; }

    public string? ContactEmail { get; set; }

    public string? ContactPhone { get; set; }

    public string? OfficeLocation { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; } = false;

    public DateTimeOffset? DeletedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApplicationUser? DepartmentHead { get; set; }

    public ICollection<Course> Courses { get; set; } = new List<Course>();

    public ICollection<CourseAcademicProgram> AcademicPrograms { get; set; } = new List<CourseAcademicProgram>();
}