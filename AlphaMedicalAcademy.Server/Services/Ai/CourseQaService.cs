using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace AlphaMedicalAcademy.Server.Services.Ai;

public sealed class CourseQaService(ApplicationDbContext dbContext)
{
    public async Task<CourseQaResult> AnswerAsync(Guid userId, string question, int maxResults = 5, CancellationToken cancellationToken = default)
    {
        var enrolledCourseIds = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.StudentUserId == userId && e.Status == EnrollmentStatus.Active)
            .Select(e => e.CourseId)
            .ToListAsync(cancellationToken);

        if (enrolledCourseIds.Count == 0)
        {
            return new CourseQaResult(
                "You are not enrolled in any active courses. Enroll in a course to ask questions about its content.",
                [],
                0);
        }

        var lessonResults = await SearchLessonsAsync(enrolledCourseIds, question, maxResults, cancellationToken);
        var assessmentResults = await SearchAssessmentsAsync(enrolledCourseIds, question, maxResults, cancellationToken);
        var discussionResults = await SearchDiscussionsAsync(enrolledCourseIds, question, maxResults, cancellationToken);

        var allResults = lessonResults
            .Concat(assessmentResults)
            .Concat(discussionResults)
            .OrderByDescending(r => r.RelevanceScore)
            .Take(maxResults)
            .ToList();

        var answer = BuildAnswer(question, allResults);

        return new CourseQaResult(answer, allResults, allResults.Count);
    }

    private async Task<List<CourseQaSearchResult>> SearchLessonsAsync(
        List<Guid> courseIds, string question, int maxResults, CancellationToken cancellationToken)
    {
        var keywords = ExtractKeywords(question);
        if (keywords.Count == 0) return [];

        var lessons = await dbContext.CourseLessons.AsNoTracking()
            .Where(l => courseIds.Contains(l.Section.CourseId) && l.Section.Course.Status == CourseStatus.Published)
            .Select(l => new
            {
                l.Id,
                l.Title,
                l.Content,
                l.Section.CourseId,
                CourseTitle = l.Section.Course.Title,
                SectionTitle = l.Section.Title
            })
            .ToListAsync(cancellationToken);

        return lessons
            .Select(l => new CourseQaSearchResult
            {
                Id = l.Id,
                Title = l.Title,
                ContentSnippet = GetSnippet(l.Content ?? string.Empty, keywords),
                SourceType = "Lesson",
                CourseId = l.CourseId,
                CourseTitle = l.CourseTitle,
                SectionTitle = l.SectionTitle,
                RelevanceScore = CalculateRelevance(l.Title + " " + (l.Content ?? string.Empty), keywords)
            })
            .Where(r => r.RelevanceScore > 0)
            .OrderByDescending(r => r.RelevanceScore)
            .Take(maxResults)
            .ToList();
    }

    private async Task<List<CourseQaSearchResult>> SearchAssessmentsAsync(
        List<Guid> courseIds, string question, int maxResults, CancellationToken cancellationToken)
    {
        var keywords = ExtractKeywords(question);
        if (keywords.Count == 0) return [];

        var assessments = await dbContext.CourseLessons.AsNoTracking()
            .Where(l => courseIds.Contains(l.Section.CourseId)
                && l.Section.Course.Status == CourseStatus.Published
                && l.Assessment != null)
            .Select(l => new
            {
                l.Assessment!.Id,
                l.Assessment.Title,
                l.Section.CourseId,
                CourseTitle = l.Section.Course.Title,
                SectionTitle = l.Section.Title
            })
            .ToListAsync(cancellationToken);

        return assessments
            .Select(a => new CourseQaSearchResult
            {
                Id = a.Id,
                Title = a.Title,
                ContentSnippet = GetSnippet(a.Title, keywords),
                SourceType = "Assessment",
                CourseId = a.CourseId,
                CourseTitle = a.CourseTitle,
                SectionTitle = a.SectionTitle,
                RelevanceScore = CalculateRelevance(a.Title, keywords)
            })
            .Where(r => r.RelevanceScore > 0)
            .OrderByDescending(r => r.RelevanceScore)
            .Take(maxResults)
            .ToList();
    }

    private async Task<List<CourseQaSearchResult>> SearchDiscussionsAsync(
        List<Guid> courseIds, string question, int maxResults, CancellationToken cancellationToken)
    {
        var keywords = ExtractKeywords(question);
        if (keywords.Count == 0) return [];

        var threads = await dbContext.CourseDiscussionPosts.AsNoTracking()
            .Where(t => courseIds.Contains(t.CourseId))
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.CourseId,
                CourseTitle = t.Course.Title
            })
            .ToListAsync(cancellationToken);

        return threads
            .Select(t => new CourseQaSearchResult
            {
                Id = t.Id,
                Title = t.Title,
                ContentSnippet = GetSnippet(t.Title, keywords),
                SourceType = "Discussion",
                CourseId = t.CourseId,
                CourseTitle = t.CourseTitle,
                SectionTitle = string.Empty,
                RelevanceScore = CalculateRelevance(t.Title, keywords)
            })
            .Where(r => r.RelevanceScore > 0)
            .OrderByDescending(r => r.RelevanceScore)
            .Take(maxResults)
            .ToList();
    }

    private static List<string> ExtractKeywords(string text)
    {
        return text.Split([' ', '\n', '\t', '.', ',', '?', '!', ';', ':', '(', ')', '[', ']', '{', '}'],
                StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 2)
            .Select(w => w.ToLowerInvariant())
            .Distinct()
            .Take(10)
            .ToList();
    }

    private static int CalculateRelevance(string content, List<string> keywords)
    {
        var lowerContent = content.ToLowerInvariant();
        return keywords.Sum(k => lowerContent.Split(k, StringSplitOptions.None).Length - 1);
    }

    private static string GetSnippet(string content, List<string> keywords)
    {
        var lowerContent = content.ToLowerInvariant();
        var firstMatch = keywords
            .Select(k => lowerContent.IndexOf(k))
            .Where(i => i >= 0)
            .DefaultIfEmpty(-1)
            .Min();

        if (firstMatch < 0) return content.Length > 200 ? content[..200] + "..." : content;

        var start = Math.Max(0, firstMatch - 100);
        var length = Math.Min(200, content.Length - start);
        var snippet = content.Substring(start, length);
        return start > 0 ? "..." + snippet : snippet + (start + length < content.Length ? "..." : "");
    }

    private static string BuildAnswer(string question, List<CourseQaSearchResult> results)
    {
        if (results.Count == 0)
        {
            return $"I couldn't find any relevant course content for your question: \"{question}\". " +
                   "Try rephrasing your question or check if you're enrolled in the relevant courses.";
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Based on your enrolled course content, here's what I found for: \"{question}\"\n");

        foreach (var result in results)
        {
            sb.AppendLine($"**{result.SourceType}**: {result.Title}");
            if (!string.IsNullOrEmpty(result.SectionTitle))
                sb.AppendLine($"  Section: {result.SectionTitle}");
            sb.AppendLine($"  Course: {result.CourseTitle}");
            sb.AppendLine($"  Relevance: {result.RelevanceScore} keyword matches");
            sb.AppendLine($"  Excerpt: {result.ContentSnippet}");
            sb.AppendLine();
        }

        sb.AppendLine("---");
        sb.AppendLine("Note: This answer is based on keyword matching within your enrolled course materials. " +
                      "For detailed explanations, refer to the specific lessons and assessments cited above. " +
                      "Always consult your instructor for clinical questions.");

        return sb.ToString();
    }
}

public sealed record CourseQaSearchResult
{
    public Guid Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ContentSnippet { get; init; } = string.Empty;
    public string SourceType { get; init; } = string.Empty;
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public string SectionTitle { get; init; } = string.Empty;
    public int RelevanceScore { get; init; }
}

public sealed record CourseQaResult(
    string Answer,
    IReadOnlyList<CourseQaSearchResult> Sources,
    int TotalMatches);