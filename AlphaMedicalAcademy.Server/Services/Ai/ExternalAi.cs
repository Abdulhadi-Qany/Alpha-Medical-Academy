using System.Text;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Configuration;

namespace AlphaMedicalAcademy.Server.Services.Ai;

public enum AiProviderFamily
{
    OpenAi,
    AzureOpenAi,
    Anthropic,
}

// Pure request-building and response-parsing for external AI providers.
// Kept free of HttpClient so it can be unit-tested deterministically.
public static class ExternalAi
{
    public const string Disclaimer =
        "AI-assisted content. Review and validate by a qualified educator before authoritative or clinical use. " +
        "Do not rely on this for unsupported medical claims.";

    public static AiProviderFamily ResolveFamily(string? provider) => (provider ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "azure" or "azure-openai" or "azureopenai" => AiProviderFamily.AzureOpenAi,
        "anthropic" or "claude" => AiProviderFamily.Anthropic,
        _ => AiProviderFamily.OpenAi, // openai, groq, openrouter, and other OpenAI-compatible endpoints
    };

    // Validates provider-specific configuration. Returns null when valid, else an error message.
    public static string? Validate(AiOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Provider)
            || string.Equals(options.Provider, "heuristic", StringComparison.OrdinalIgnoreCase))
            return null;

        if (string.IsNullOrWhiteSpace(options.ApiKey))
            return $"The '{options.Provider}' provider requires an API key.";
        if (string.IsNullOrWhiteSpace(options.Endpoint))
            return $"The '{options.Provider}' provider requires an endpoint.";

        var family = ResolveFamily(options.Provider);
        if (family == AiProviderFamily.AzureOpenAi)
        {
            if (string.IsNullOrWhiteSpace(options.ApiVersion))
                return "The 'azure' provider requires an API version (Ai:ApiVersion).";
            if (string.IsNullOrWhiteSpace(options.Model))
                return "The 'azure' provider requires a deployment name (Ai:Model).";
        }

        return null;
    }

    public sealed record PreparedRequest(string Url, Dictionary<string, string> Headers, string Body);

    public static PreparedRequest BuildRequest(AiOptions options, AiRequest request)
    {
        var family = ResolveFamily(options.Provider);
        var systemPrompt = BuildSystemPrompt(request.Feature);
        var userContent = BuildUserContent(request);
        var model = string.IsNullOrWhiteSpace(options.Model) ? "gpt-4o-mini" : options.Model;

        return family switch
        {
            AiProviderFamily.Anthropic => BuildAnthropic(options, model, systemPrompt, userContent, request.MaxTokens),
            AiProviderFamily.AzureOpenAi => BuildAzure(options, systemPrompt, userContent, request.MaxTokens),
            _ => BuildOpenAi(options, model, systemPrompt, userContent, request.MaxTokens),
        };
    }

    private static PreparedRequest BuildOpenAi(AiOptions options, string model, string system, string user, int maxTokens)
    {
        var payload = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            },
            max_tokens = maxTokens,
            temperature = 0.3
        };
        return new PreparedRequest(options.Endpoint, new() { ["Authorization"] = $"Bearer {options.ApiKey}" }, JsonSerializer.Serialize(payload));
    }

    private static PreparedRequest BuildAzure(AiOptions options, string system, string user, int maxTokens)
    {
        var deployment = string.IsNullOrWhiteSpace(options.Model) ? "gpt-4o-mini" : options.Model;
        var url = $"{options.Endpoint.TrimEnd('/')}/openai/deployments/{deployment}/chat/completions?api-version={options.ApiVersion}";
        var payload = new
        {
            messages = new[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            },
            max_tokens = maxTokens,
            temperature = 0.3
        };
        return new PreparedRequest(url, new() { ["api-key"] = options.ApiKey }, JsonSerializer.Serialize(payload));
    }

    private static PreparedRequest BuildAnthropic(AiOptions options, string model, string system, string user, int maxTokens)
    {
        var payload = new
        {
            model,
            max_tokens = maxTokens,
            temperature = 0.3,
            system,
            messages = new[] { new { role = "user", content = user } }
        };
        return new PreparedRequest(options.Endpoint, new()
        {
            ["x-api-key"] = options.ApiKey,
            ["anthropic-version"] = "2023-06-01",
        }, JsonSerializer.Serialize(payload));
    }

    public sealed record ParsedResponse(string Text, int TokensIn, int TokensOut);

    // Parses a successful JSON response into text + token usage, or returns null when empty.
    public static ParsedResponse? ParseResponse(AiProviderFamily family, string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        return family switch
        {
            AiProviderFamily.Anthropic => ParseAnthropic(root),
            _ => ParseOpenAi(root),
        };
    }

    private static ParsedResponse? ParseOpenAi(JsonElement root)
    {
        string? text = null;
        if (root.TryGetProperty("choices", out var choices)
            && choices.ValueKind == JsonValueKind.Array
            && choices.GetArrayLength() > 0
            && choices[0].TryGetProperty("message", out var message)
            && message.TryGetProperty("content", out var content))
        {
            text = content.GetString();
        }

        var tokensIn = root.TryGetProperty("usage", out var usage) && usage.TryGetProperty("prompt_tokens", out var pt) ? pt.GetInt32() : 0;
        var tokensOut = root.TryGetProperty("usage", out usage) && usage.TryGetProperty("completion_tokens", out var ct) ? ct.GetInt32() : 0;
        return Build(text, tokensIn, tokensOut);
    }

    private static ParsedResponse? ParseAnthropic(JsonElement root)
    {
        string? text = null;
        if (root.TryGetProperty("content", out var content)
            && content.ValueKind == JsonValueKind.Array
            && content.GetArrayLength() > 0
            && content[0].TryGetProperty("text", out var textElement))
        {
            text = textElement.GetString();
        }

        var tokensIn = root.TryGetProperty("usage", out var usage) && usage.TryGetProperty("input_tokens", out var it) ? it.GetInt32() : 0;
        var tokensOut = root.TryGetProperty("usage", out usage) && usage.TryGetProperty("output_tokens", out var ot) ? ot.GetInt32() : 0;
        return Build(text, tokensIn, tokensOut);
    }

    private static ParsedResponse? Build(string? text, int tokensIn, int tokensOut)
        => string.IsNullOrWhiteSpace(text) ? null : new ParsedResponse(text, tokensIn, tokensOut);

    private static string BuildSystemPrompt(string feature) => feature switch
    {
        AiFeatures.Quiz => "You are an assessment author for medical education. Produce multiple-choice questions with 4 options and a clearly marked correct answer. Output is a draft requiring qualified educator review.",
        AiFeatures.Flashcards => "You are a medical education study aid. Produce question/answer flashcards. Output is a draft requiring qualified educator review.",
        AiFeatures.Summarize => "You summarize provided educational text faithfully without adding unsupported claims.",
        AiFeatures.StudyPlan => "You produce a structured study plan. Output is a draft requiring qualified educator review.",
        AiFeatures.Explain => "You explain a question step by step for a medical student. Do not assert unsupported medical claims.",
        AiFeatures.InstructorContent => "You draft teaching outlines for qualified educators to review before publication.",
        AiFeatures.Support => "You provide supportive study guidance and direct the student to instructors for clinical questions.",
        AiFeatures.CourseQA => "You answer questions about course content for medical students. Only use the provided context from course materials the student has access to. Cite specific lessons/sections. Do not assert unsupported medical claims. If the answer is not in the context, say so.",
        _ => "You are a medical education learning assistant. Be accurate, cite uncertainty, and never assert unsupported medical claims."
    };

    private static string BuildUserContent(AiRequest request)
    {
        var builder = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(request.Context))
            builder.Append("Context:\n").Append(request.Context.Trim()).Append("\n\n");
        builder.Append("Request:\n").Append(request.Prompt?.Trim() ?? string.Empty);
        return builder.ToString();
    }
}