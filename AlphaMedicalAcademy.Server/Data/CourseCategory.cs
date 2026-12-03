namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseCategory
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NameFa { get; set; } = string.Empty;

    public string NamePs { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string DescriptionFa { get; set; } = string.Empty;

    public string DescriptionPs { get; set; } = string.Empty;

    public Guid? ParentCategoryId { get; set; }

    public string? CategoryImageUrl { get; set; }

    public string? MetaTitle { get; set; }

    public string? MetaDescription { get; set; }

    public string? MetaKeywords { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; } = false;

    public DateTimeOffset? DeletedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public CourseCategory? ParentCategory { get; set; }

    public ICollection<CourseCategory> ChildCategories { get; set; } = new List<CourseCategory>();

    public ICollection<Course> Courses { get; set; } = new List<Course>();

    public ICollection<CourseSubcategory> Subcategories { get; set; } = new List<CourseSubcategory>();
}