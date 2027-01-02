using System.Text.Json;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

/// <summary>
/// Reads the public visibility settings stored on an instructor profile.
/// Missing keys mean visible. The name is always visible. Unreadable JSON shows all fields.
/// </summary>
public sealed class InstructorProfileVisibility
{
    private readonly Dictionary<string, bool>? _values;

    private InstructorProfileVisibility(Dictionary<string, bool>? values) => _values = values;

    public bool IsValid => _values is not null;

    public static InstructorProfileVisibility Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new InstructorProfileVisibility(new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase));
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return new InstructorProfileVisibility(null);
            var values = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                    values[property.Name] = property.Value.GetBoolean();
            }
            return new InstructorProfileVisibility(values);
        }
        catch (JsonException)
        {
            return new InstructorProfileVisibility(null);
        }
    }

    public bool IsVisible(string key) =>
        _values is null || key == "name" || !_values.TryGetValue(key, out var value) || value;
}
