using System.Text;

namespace AlphaMedicalAcademy.Server.Services.Ai;

// Built-in, deterministic provider. No external API calls or keys required.
// Produces structured, clearly-labeled AI-assisted drafts that must be reviewed by qualified educators.
public sealed class HeuristicAiProvider : IAiProvider
{
    public string Name => "heuristic";

    private const string Disclaimer =
        "AI-assisted content. Review and validate by a qualified educator before authoritative or clinical use. " +
        "Do not rely on this for unsupported medical claims.";

    public Task<AiResult> GenerateAsync(AiRequest request, CancellationToken cancellationToken)
    {
        var prompt = (request.Prompt ?? string.Empty).Trim();
        var context = (request.Context ?? string.Empty).Trim();
        var text = request.Feature switch
        {
            AiFeatures.Quiz => BuildQuiz(prompt),
            AiFeatures.Flashcards => BuildFlashcards(prompt),
            AiFeatures.Summarize => Summarize(prompt, context),
            AiFeatures.StudyPlan => BuildStudyPlan(prompt),
            AiFeatures.Explain => Explain(prompt),
            AiFeatures.Recommendations => Recommendations(prompt),
            AiFeatures.Personalized => Personalized(prompt),
            AiFeatures.InstructorContent => InstructorContent(prompt),
            AiFeatures.Support => Support(prompt),
            AiFeatures.CourseQA => CourseQA(prompt, context),
            _ => Assistant(prompt)
        };

        var tokensIn = EstimateTokens(prompt + " " + context);
        var tokensOut = EstimateTokens(text);
        return Task.FromResult(new AiResult(text, Name, AiAssisted: true, RequiresExpertReview: true, Disclaimer, tokensIn, tokensOut));
    }

    private static string Assistant(string prompt) =>
        $"Here is a study-focused response to: \"{prompt}\".\n\n" +
        "1. Break the topic into key concepts.\n2. Summarize each concept in one sentence.\n3. Add a worked example.\n4. End with a quick self-check question.";

    private static string Support(string prompt) =>
        $"Support guidance for \"{prompt}\":\n- Review the relevant course section.\n- Attempt the practice questions.\n- If you are still stuck, post in the course discussion so an instructor can help.";

    private static string Recommendations(string prompt) =>
        $"Recommended next steps for \"{prompt}\":\n- Continue your in-progress courses.\n- Revisit completed lessons you scored low on.\n- Enroll in the follow-up course in the same department.";

    private static string Personalized(string prompt) =>
        $"Personalized plan for \"{prompt}\": focus on your weakest topics first, then spaced repetition every 3 days, then a mock assessment.";

    private static string InstructorContent(string prompt) =>
        $"Draft teaching outline for \"{prompt}\":\n1. Learning objectives\n2. Key concepts\n3. Examples\n4. Common misconceptions\n5. Assessment questions\n(Review before publishing.)";

    private static string BuildQuiz(string prompt)
    {
        var topic = string.IsNullOrWhiteSpace(prompt) ? "the topic" : prompt;
        var sb = new StringBuilder();
        sb.AppendLine($"Quiz: {topic}");
        sb.AppendLine("1. Which statement best describes the core idea?");
        sb.AppendLine("   A) Option A   B) Option B   C) Option C   D) Option D");
        sb.AppendLine("2. Which is the most accurate example?");
        sb.AppendLine("   A) Option A   B) Option B   C) Option C   D) Option D");
        sb.AppendLine("3. Which is a common misconception?");
        sb.AppendLine("   A) Option A   B) Option B   C) Option C   D) Option D");
        return sb.ToString();
    }

    private static string BuildFlashcards(string prompt)
    {
        var topic = string.IsNullOrWhiteSpace(prompt) ? "the topic" : prompt;
        return $"Flashcards: {topic}\n- Q: What is the definition? A: <definition>\n- Q: Give an example. A: <example>\n- Q: What is a common pitfall? A: <pitfall>";
    }

    private static string Summarize(string prompt, string context)
    {
        var source = string.IsNullOrWhiteSpace(context) ? prompt : context;
        var sentences = source.Split(['.', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim()).Where(s => s.Length > 0).Take(3);
        var summary = string.Join(" ", sentences);
        return string.IsNullOrWhiteSpace(summary) ? "No content provided to summarize." : "Summary: " + summary;
    }

    private static string BuildStudyPlan(string prompt)
    {
        var topic = string.IsNullOrWhiteSpace(prompt) ? "your goal" : prompt;
        var sb = new StringBuilder($"7-day study plan for {topic}:\n");
        string[] days = ["Day 1: Learn core concepts", "Day 2: Worked examples", "Day 3: Practice questions", "Day 4: Review weak spots", "Day 5: Mock assessment", "Day 6: Revise mistakes", "Day 7: Final review"];
        foreach (var day in days) sb.AppendLine("- " + day);
        return sb.ToString();
    }

    private static string Explain(string prompt)
    {
        var q = string.IsNullOrWhiteSpace(prompt) ? "the question" : prompt;
        return $"Explanation for \"{q}\":\n1. Identify what is being asked.\n2. Recall the relevant concept.\n3. Apply it step by step.\n4. State the answer and why the distractors are wrong.";
    }

    private static string CourseQA(string prompt, string context)
    {
        var question = string.IsNullOrWhiteSpace(prompt) ? "the question" : prompt;
        var source = string.IsNullOrWhiteSpace(context) ? "course materials" : "the provided context";
        return $"Course Q&A for \"{question}\" based on {source}:\n\n" +
               "This is a heuristic response. In a real implementation, this would search " +
               "your enrolled course content (lessons, assessments, discussions) with permission filtering " +
               "and synthesize an answer with citations.\n\n" +
               "Sample answer structure:\n" +
               "1. Direct answer to the question\n" +
               "2. Relevant course sections/lessons\n" +
               "3. Key concepts referenced\n" +
               "4. Suggested follow-up topics";
    }

    private static int EstimateTokens(string text) => text.Length / 4 + 1;
}