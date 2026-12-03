namespace AlphaMedicalAcademy.Server.Data;

public enum TagType
{
    Topic,
    Level,
    Language,
    Audience,
    LearningFormat,
    Specialty
}

public sealed class Tag
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string NameFa { get; set; } = string.Empty;

    public string NamePs { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? DescriptionFa { get; set; }

    public string? DescriptionPs { get; set; }

    public TagType Type { get; set; }

    public string? Color { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsSystem { get; set; } = false;

    public int DisplayOrder { get; set; }

    public bool IsDeleted { get; set; } = false;

    public DateTimeOffset? DeletedAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<CourseTag> CourseTags { get; set; } = new List<CourseTag>();
}

public sealed class CourseTag
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public Guid TagId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;

    public Tag Tag { get; set; } = null!;
}

public sealed class TaxonomyAudit
{
    public Guid Id { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid EntityId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? OldValueJson { get; set; }

    public string? NewValueJson { get; set; }

    public Guid ChangedByUserId { get; set; }

    public string? ChangedByUserName { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }
}

public sealed class TaxonomyMergeRecord
{
    public Guid Id { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid SourceEntityId { get; set; }

    public string SourceEntityName { get; set; } = string.Empty;

    public Guid TargetEntityId { get; set; }

    public string TargetEntityName { get; set; } = string.Empty;

    public int AffectedCourseCount { get; set; }

    public Guid MergedByUserId { get; set; }

    public string? MergedByUserName { get; set; }

    public DateTimeOffset MergedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}