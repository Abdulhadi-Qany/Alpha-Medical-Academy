namespace AlphaMedicalAcademy.Server.Data;

// Global, immutable audit trail for administrative actions.
public sealed class AuditLog
{
    public Guid Id { get; set; }

    public Guid? ActorUserId { get; set; }

    public string? ActorEmail { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public string? EntityId { get; set; }

    public string? Detail { get; set; }

    public string? IpAddress { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

// Key/value configuration for site content, integrations, email, storage, and maintenance mode.
public sealed class SiteSetting
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public bool IsSecret { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

// Navigation menu entry (header or footer).
public sealed class NavigationItem
{
    public Guid Id { get; set; }

    public string Label { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public string Location { get; set; } = "Header";

    public int SortOrder { get; set; }

    public bool IsPublished { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

// Site-wide announcement shown to all visitors (distinct from course announcements).
public sealed class SiteAnnouncement
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? Link { get; set; }

    public bool IsPublished { get; set; } = true;

    public DateTimeOffset? PublishAtUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

// Per-request AI usage record for limits, cost monitoring, and audit.
public sealed class AiUsageRecord
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Feature { get; set; } = string.Empty;

    public string Provider { get; set; } = string.Empty;

    public int TokensIn { get; set; }

    public int TokensOut { get; set; }

    public decimal CostUsd { get; set; }

    public bool Succeeded { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}