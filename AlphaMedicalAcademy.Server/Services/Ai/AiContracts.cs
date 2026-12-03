namespace AlphaMedicalAcademy.Server.Services.Ai;

public sealed record AiRequest(Guid UserId, string Feature, string Prompt, string? Context, int MaxTokens = 512);

public sealed record AiResult(
    string Text,
    string Provider,
    bool AiAssisted,
    bool RequiresExpertReview,
    string Disclaimer,
    int TokensIn,
    int TokensOut);

public interface IAiProvider
{
    string Name { get; }

    Task<AiResult> GenerateAsync(AiRequest request, CancellationToken cancellationToken);
}

public sealed class AiUnavailableException : Exception
{
    public AiUnavailableException(string message) : base(message) { }
    public AiUnavailableException(string message, Exception inner) : base(message, inner) { }
}
public sealed class AiLimitException(string message) : Exception(message);

public static class AiFeatures
{
    public const string Assistant = "assistant";
    public const string Recommendations = "recommendations";
    public const string StudyPlan = "study-plan";
    public const string Quiz = "quiz";
    public const string Flashcards = "flashcards";
    public const string Summarize = "summarize";
    public const string Support = "support";
    public const string Explain = "explain";
    public const string Personalized = "personalized";
    public const string InstructorContent = "instructor-content";
    public const string CourseQA = "course-qa";

    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        [Assistant] = "AI Learning Assistant",
        [Recommendations] = "AI Course Recommendations",
        [StudyPlan] = "AI Study Plan Generator",
        [Quiz] = "AI Quiz Generation",
        [Flashcards] = "AI Flashcard Generation",
        [Summarize] = "AI Document Summarization",
        [Support] = "AI Student Support",
        [Explain] = "AI Question Explanation",
        [Personalized] = "AI Personalized Learning",
        [InstructorContent] = "AI Instructor Content Assistant",
        [CourseQA] = "AI Course Q&A"
    };
}