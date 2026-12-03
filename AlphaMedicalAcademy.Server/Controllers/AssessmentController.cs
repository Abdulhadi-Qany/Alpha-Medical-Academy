using System.Data;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Learning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/learning/lessons/{lessonId:guid}/assessment")]
[Authorize]
public sealed class AssessmentController(ApplicationDbContext dbContext, AutomaticCertificateIssuanceService autoIssuance, ILearningEligibilityService eligibility) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAssessment(Guid lessonId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        var assessment = await FindEnrolledAssessmentAsync(lessonId, studentId, cancellationToken);
        if (assessment is null) return NotFound();

        var latestAttempt = await dbContext.AssessmentAttempts.AsNoTracking()
            .Where(attempt => attempt.AssessmentId == assessment.Id && attempt.StudentUserId == studentId)
            .OrderByDescending(attempt => attempt.SubmittedAtUtc)
            .Select(attempt => new LatestAttemptResponse(attempt.ScorePercent, attempt.Passed, attempt.SubmittedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        return Ok(new AssessmentResponse(assessment.Id, assessment.Title, assessment.PassingScorePercent,
            assessment.Questions.OrderBy(question => question.Position)
                .Select(question => new QuestionResponse(question.Id, question.Prompt,
                    question.Options.OrderBy(option => option.Position)
                        .Select(option => new OptionResponse(option.Id, option.Text)).ToArray())).ToArray(), latestAttempt));
    }

    [HttpPost("attempts")]
    public async Task<IActionResult> SubmitAttempt(Guid lessonId, SubmitAttemptRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var assessment = await FindEnrolledAssessmentAsync(lessonId, studentId, cancellationToken);
        if (assessment is null) return NotFound();
        if (assessment.Questions.Count == 0) return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This assessment does not contain any questions." });
        if (request.Answers is null || request.Answers.Count != assessment.Questions.Count
            || request.Answers.Any(answer => answer is null))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Submit exactly one answer for every question." });
        if (request.Answers.Select(answer => answer.QuestionId).Distinct().Count() != request.Answers.Count)
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "A question can only be answered once per attempt." });

        var questions = assessment.Questions.ToDictionary(question => question.Id);
        var submittedAnswers = new List<(AssessmentQuestion Question, AssessmentOption Option)>();
        foreach (var answer in request.Answers)
        {
            if (!questions.TryGetValue(answer.QuestionId, out var question))
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "An answer references a question outside this assessment." });
            var option = question.Options.SingleOrDefault(item => item.Id == answer.OptionId);
            if (option is null)
                return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "An answer references an option outside its question." });
            submittedAnswers.Add((question, option));
        }

        var correctCount = submittedAnswers.Count(answer => answer.Option.IsCorrect);
        var score = (int)Math.Round(100m * correctCount / assessment.Questions.Count, MidpointRounding.AwayFromZero);
        var attempt = new AssessmentAttempt
        {
            Id = Guid.NewGuid(),
            StudentUserId = studentId,
            AssessmentId = assessment.Id,
            ScorePercent = score,
            Passed = score >= assessment.PassingScorePercent,
            SubmittedAtUtc = DateTimeOffset.UtcNow,
            Answers = submittedAnswers.Select(answer => new AssessmentAnswer
            {
                Id = Guid.NewGuid(),
                QuestionId = answer.Question.Id,
                SelectedOptionId = answer.Option.Id,
                IsCorrect = answer.Option.IsCorrect
            }).ToArray()
        };
        dbContext.AssessmentAttempts.Add(attempt);

        dbContext.AssessmentAttempts.Add(attempt);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var courseId = await dbContext.LessonAssessments.AsNoTracking()
            .Where(a => a.Id == assessment.Id)
            .Select(a => (Guid?)a.Lesson.Section.CourseId)
            .SingleOrDefaultAsync(cancellationToken);
        if (courseId.HasValue)
        {
            try { await autoIssuance.EvaluateAndIssueAsync(studentId, courseId.Value, cancellationToken); }
            catch { /* automatic issuance is best-effort and must never fail the request */ }
        }

        return Ok(new AttemptResultResponse(attempt.Id, attempt.ScorePercent, attempt.Passed,
            attempt.SubmittedAtUtc, assessment.PassingScorePercent,
            submittedAnswers.Select(answer => new AnswerResultResponse(answer.Question.Id, answer.Option.Id,
                answer.Question.Options.Single(option => option.IsCorrect).Id, answer.Option.IsCorrect)).ToArray()));
    }

    private async Task<LessonAssessment?> FindEnrolledAssessmentAsync(Guid lessonId, Guid studentId, CancellationToken cancellationToken)
    {
        var lesson = await dbContext.CourseLessons.AsNoTracking()
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .SingleOrDefaultAsync(l => l.Id == lessonId && l.Section.Course.Status == CourseStatus.Published, cancellationToken);
        if (lesson is null) return null;

        var result = await eligibility.CheckContentAccessAsync(studentId, lesson.Section.CourseId, cancellationToken);
        if (!result.CanAccessContent) return null;

        return await dbContext.LessonAssessments.AsNoTracking()
            .Where(assessment => assessment.LessonId == lessonId)
            .Include(assessment => assessment.Questions.OrderBy(question => question.Position))
                .ThenInclude(question => question.Options.OrderBy(option => option.Position))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    public sealed record SubmitAttemptRequest(IReadOnlyList<SubmittedAnswer>? Answers);

    public sealed record SubmittedAnswer(Guid QuestionId, Guid OptionId);

    public sealed record AssessmentResponse(Guid Id, string Title, int PassingScorePercent,
        IReadOnlyCollection<QuestionResponse> Questions, LatestAttemptResponse? LatestAttempt);

    public sealed record QuestionResponse(Guid Id, string Prompt, IReadOnlyCollection<OptionResponse> Options);

    public sealed record OptionResponse(Guid Id, string Text);

    public sealed record LatestAttemptResponse(int ScorePercent, bool Passed, DateTimeOffset SubmittedAtUtc);

    public sealed record AttemptResultResponse(Guid AttemptId, int ScorePercent, bool Passed,
        DateTimeOffset SubmittedAtUtc, int PassingScorePercent, IReadOnlyCollection<AnswerResultResponse> Answers);

    public sealed record AnswerResultResponse(Guid QuestionId, Guid SelectedOptionId, Guid CorrectOptionId, bool IsCorrect);
}
