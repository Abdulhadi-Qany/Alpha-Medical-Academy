namespace AlphaMedicalAcademy.Server.Configuration;

// Server-side AI configuration. API keys never leave the server.
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    // Master switch; when false every AI feature reports unavailable.
    public bool Enabled { get; set; }

    // Configurable provider: "heuristic" (built-in, no external calls) or an external provider id
    // ("openai", "azure", "anthropic", "groq", "openrouter", ...).
    public string Provider { get; set; } = "heuristic";

    public string ApiKey { get; set; } = string.Empty;

    public string Endpoint { get; set; } = string.Empty;

    public string Model { get; set; } = "local";

    // Azure OpenAI requires the API version query parameter (e.g. "2024-10-21").
    public string ApiVersion { get; set; } = string.Empty;

    public int MaxRequestsPerUserPerDay { get; set; } = 50;

    public decimal MaxCostPerDayUsd { get; set; } = 25m;

    // Pricing used to estimate cost from token counts (USD per 1,000 tokens).
    // Defaults are placeholders; override per provider/model in configuration.
    public decimal InputCostPer1kTokensUsd { get; set; } = 0.0015m;

    public decimal OutputCostPer1kTokensUsd { get; set; } = 0.006m;

    // Per-feature availability (administrator-controlled).
    public bool LearningAssistant { get; set; } = true;
    public bool Recommendations { get; set; } = true;
    public bool StudyPlan { get; set; } = true;
    public bool QuizGeneration { get; set; } = true;
    public bool Flashcards { get; set; } = true;
    public bool Summarization { get; set; } = true;
    public bool StudentSupport { get; set; } = true;
    public bool QuestionExplanation { get; set; } = true;
    public bool PersonalizedLearning { get; set; } = true;
    public bool InstructorContent { get; set; } = true;
    public bool CourseQA { get; set; } = true;
}