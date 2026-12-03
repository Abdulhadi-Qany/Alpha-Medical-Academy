namespace AlphaMedicalAcademy.Server.DTOs;

public sealed record CreateDemoNoteRequest
{
    public string Title { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string? Tags { get; init; }
}

public sealed record UpdateDemoNoteRequest
{
    public string? Title { get; init; }
    public string? Content { get; init; }
    public string? Tags { get; init; }
    public bool? IsPinned { get; init; }
}

public sealed record DemoNoteResponse
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public string? Tags { get; init; }
    public bool IsPinned { get; init; }
    public Guid OwnerId { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset UpdatedAtUtc { get; init; }

    public static DemoNoteResponse FromEntity(Data.DemoNote note) => new()
    {
        Id = note.Id,
        Title = note.Title,
        Content = note.Content,
        Tags = note.Tags,
        IsPinned = note.IsPinned,
        OwnerId = note.OwnerId,
        CreatedAtUtc = note.CreatedAtUtc,
        UpdatedAtUtc = note.UpdatedAtUtc,
    };
}