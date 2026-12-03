namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseTypeEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NameFa { get; set; } = string.Empty;

    public string NamePs { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? DescriptionFa { get; set; }

    public string? DescriptionPs { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; } = false;

    public int DisplayOrder { get; set; }

    public DateTimeOffset? DeletedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}