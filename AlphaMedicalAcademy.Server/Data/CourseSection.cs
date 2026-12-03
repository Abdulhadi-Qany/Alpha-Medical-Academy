using System.Text.Json.Serialization;

namespace AlphaMedicalAcademy.Server.Data;

public sealed class CourseSection
{
    public Guid Id { get; set; }

    public Guid CourseId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? LearningObjectivesJson { get; set; }

    public bool IsAvailable { get; set; } = true;

    public DateTimeOffset? AvailabilityDateUtc { get; set; }

    public string? CompletionRequirementsJson { get; set; }

    public int Position { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Course Course { get; set; } = null!;

    public ICollection<CourseLesson> Lessons { get; set; } = new List<CourseLesson>();

    public ICollection<CourseCurriculumTopic> Topics { get; set; } = new List<CourseCurriculumTopic>();

    public List<string> LearningObjectives
    {
        get
        {
            if (string.IsNullOrWhiteSpace(LearningObjectivesJson)) return new List<string>();
            try { return System.Text.Json.JsonSerializer.Deserialize<List<string>>(LearningObjectivesJson) ?? new List<string>(); }
            catch { return new List<string>(); }
        }
    }

    public Dictionary<string, object?> CompletionRequirements
    {
        get
        {
            if (string.IsNullOrWhiteSpace(CompletionRequirementsJson)) return new Dictionary<string, object?>();
            try { return System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object?>>(CompletionRequirementsJson) ?? new Dictionary<string, object?>(); }
            catch { return new Dictionary<string, object?>(); }
        }
    }
}
