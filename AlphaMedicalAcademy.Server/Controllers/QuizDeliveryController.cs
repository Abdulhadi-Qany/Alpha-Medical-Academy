using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/quizzes")]
[Authorize]
public sealed class QuizDeliveryController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("test")]
    [AllowAnonymous]
    public IActionResult Test() => Ok(new { message = "QuizDeliveryController is working", timestamp = DateTimeOffset.UtcNow });

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;

    [HttpGet("{id:guid}/start")]
    public async Task<IActionResult> StartQuiz(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var quiz = await dbContext.Quizzes.AsNoTracking()
            .Include(q => q.QuizQuestions)
                .ThenInclude(qq => qq.QuestionBankQuestion)
                    .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(q => q.Id == id && q.Course.Status == CourseStatus.Published, cancellationToken);
        if (quiz is null) return NotFound();

        if (!await IsEntitledAsync(studentId, quiz.CourseId, cancellationToken))
            return Forbid();

        var now = DateTimeOffset.UtcNow;
        if (quiz.AvailableFromUtc.HasValue && now < quiz.AvailableFromUtc.Value)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Quiz is not yet available." });
        if (quiz.AvailableUntilUtc.HasValue && now > quiz.AvailableUntilUtc.Value)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Quiz is no longer available." });

        var attemptCount = await dbContext.QuizAttempts
            .CountAsync(a => a.QuizId == id && a.StudentUserId == studentId, cancellationToken);
        if (attemptCount >= quiz.MaximumAttempts)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Maximum attempts reached." });

        var attemptNumber = attemptCount + 1;
        var expiresAt = quiz.TimeLimitMinutes.HasValue ? now.AddMinutes(quiz.TimeLimitMinutes.Value) : (DateTimeOffset?)null;

        var quizQuestions = quiz.QuizQuestions
            .OrderBy(qq => qq.Position)
            .ToList();

        if (quiz.RandomizeQuestions)
            quizQuestions = quizQuestions.OrderBy(_ => Guid.NewGuid()).ToList();

        var deliveryQuestions = new List<QuizDeliveryQuestionResponse>();
        foreach (var qq in quizQuestions)
        {
            var qbq = qq.QuestionBankQuestion;
            var options = qbq.Options
                .OrderBy(o => o.Position)
                .Select(o => new QuizDeliveryOptionResponse(
                    o.Id,
                    o.Position,
                    o.Text,
                    o.ImageUrl,
                    o.MatchText,
                    o.OrderIndex))
                .ToList();

            if (quiz.RandomizeAnswers)
                options = options.OrderBy(_ => Guid.NewGuid()).ToList();

            deliveryQuestions.Add(new QuizDeliveryQuestionResponse(
                qq.Id,
                qq.Position,
                qbq.Type,
                qbq.Prompt,
                qq.Marks,
                options,
                false));
        }

        var attempt = new QuizAttempt
        {
            Id = Guid.NewGuid(),
            QuizId = quiz.Id,
            StudentUserId = GetUserId() ?? Guid.Empty,
            AttemptNumber = attemptNumber,
            StartedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = expiresAt,
            Status = QuizAttemptStatus.InProgress
        };

        dbContext.QuizAttempts.Add(attempt);
        await dbContext.SaveChangesAsync();

        return Ok(new QuizAttemptStartResponse(
            attempt.Id,
            quiz.Id,
            quiz.Title,
            quiz.TimeLimitMinutes ?? 0,
            deliveryQuestions.Count,
            attempt.StartedAtUtc,
            expiresAt,
            deliveryQuestions));
    }

    [HttpGet("{id:guid}/attempt/{attemptId:guid}")]
    public async Task<IActionResult> GetAttempt(Guid id, Guid attemptId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var attempt = await dbContext.QuizAttempts.AsNoTracking()
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.QuizId == id && a.StudentUserId == studentId, cancellationToken);
        if (attempt is null) return NotFound();

        return Ok(new
        {
            attempt.Id,
            attempt.QuizId,
            attempt.AttemptNumber,
            attempt.Status,
            attempt.StartedAtUtc,
            attempt.ExpiresAtUtc,
            attempt.TimeSpentSeconds,
            attempt.ScorePercent,
            attempt.Passed,
            Answers = attempt.Answers.Select(a => new
            {
                a.QuizQuestionId,
                a.SelectedOptionIds,
                a.TextAnswer,
                a.TextResponse,
                a.MatchingPairsJson,
                a.OrderingJson,
                a.CaseResponseJson,
                a.IsMarkedForReview
            })
        });
    }

    [HttpPost("{id:guid}/attempt/{attemptId:guid}/answer")]
    public async Task<IActionResult> SubmitAnswer(Guid id, Guid attemptId, [FromBody] SubmitQuizAnswerRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var attempt = await dbContext.QuizAttempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.QuizId == id && a.StudentUserId == studentId, cancellationToken);
        if (attempt is null) return NotFound();
        if (attempt.Status != QuizAttemptStatus.InProgress) return BadRequest(new ProblemDetails { Status = 400, Title = "Attempt is not in progress." });

        var quizQuestion = await dbContext.QuizQuestions.AsNoTracking()
            .Include(qq => qq.QuestionBankQuestion)
            .SingleOrDefaultAsync(qq => qq.Id == request.QuizQuestionId && qq.QuizId == id, cancellationToken);
        if (quizQuestion is null) return NotFound();
        var answerError = ValidateQuizAnswer(quizQuestion.QuestionBankQuestion.Type, request);
        if (answerError is not null)
            return BadRequest(new ProblemDetails { Status = 400, Title = answerError });

        var existingAnswer = attempt.Answers.FirstOrDefault(a => a.QuizQuestionId == request.QuizQuestionId);
        if (existingAnswer is not null)
        {
            existingAnswer.SelectedOptionIds = (request.SelectedOptionIds ?? []).ToList();
            existingAnswer.TextAnswer = request.TextAnswer;
            existingAnswer.TextResponse = request.TextResponse;
            existingAnswer.MatchingPairsJson = request.MatchingPairsJson;
            existingAnswer.OrderingJson = request.OrderingJson;
            existingAnswer.CaseResponseJson = request.CaseResponseJson;
            existingAnswer.IsMarkedForReview = request.MarkedForReview;
        }
        else
        {
            var answer = new QuizAnswer
            {
                Id = Guid.NewGuid(),
                AttemptId = attemptId,
                QuizQuestionId = request.QuizQuestionId,
                QuestionBankQuestionId = quizQuestion.QuestionBankQuestionId,
                SelectedOptionIds = (request.SelectedOptionIds ?? []).ToList(),
                TextAnswer = request.TextAnswer,
                TextResponse = request.TextResponse,
                MatchingPairsJson = request.MatchingPairsJson,
                OrderingJson = request.OrderingJson,
                CaseResponseJson = request.CaseResponseJson,
                IsMarkedForReview = request.MarkedForReview
            };
            dbContext.QuizAnswers.Add(answer);
        }

        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:guid}/attempt/{attemptId:guid}/submit")]
    public async Task<IActionResult> SubmitQuiz(Guid id, Guid attemptId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var attempt = await dbContext.QuizAttempts
            .Include(a => a.Answers)
                .ThenInclude(a => a.QuizQuestion)
                    .ThenInclude(qq => qq.QuestionBankQuestion)
                        .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.QuizId == id && a.StudentUserId == studentId, cancellationToken);
        if (attempt is null) return NotFound();
        if (attempt.Status != QuizAttemptStatus.InProgress) return BadRequest(new ProblemDetails { Status = 400, Title = "Attempt is not in progress." });

        var quiz = await dbContext.Quizzes.AsNoTracking()
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();

        if (quiz.RequireAllQuestions)
        {
            var answeredCount = attempt.Answers.Count;
            var totalQuestions = await dbContext.QuizQuestions.CountAsync(qq => qq.QuizId == id, cancellationToken);
            if (answeredCount < totalQuestions)
                return BadRequest(new ProblemDetails { Status = 400, Title = $"All {totalQuestions} questions must be answered." });
        }

        var totalMarksAvailable = 0m;
        var totalMarksObtained = 0m;
        var answerResults = new List<QuizAnswerResultResponse>();

        foreach (var answer in attempt.Answers)
        {
            var qq = answer.QuizQuestion;
            var qbq = qq.QuestionBankQuestion;
            var correctOptions = qbq.Options.Where(o => o.IsCorrect).Select(o => o.Id).ToHashSet();
            var selectedOptions = answer.SelectedOptionIds.ToHashSet();

            bool isCorrect;
            decimal marksObtained = 0;
            decimal? negativeMarksApplied = null;

            switch (qbq.Type)
            {
                case QuestionType.SingleChoice:
                    isCorrect = selectedOptions.Count == 1 && correctOptions.SetEquals(selectedOptions);
                    marksObtained = isCorrect ? qq.Marks : 0;
                    if (!isCorrect && qq.NegativeMarks.HasValue) negativeMarksApplied = qq.NegativeMarks.Value;
                    break;
                case QuestionType.MultipleSelect:
                    isCorrect = selectedOptions.Count > 0 && correctOptions.SetEquals(selectedOptions);
                    marksObtained = isCorrect ? qq.Marks : 0;
                    if (!isCorrect && qq.NegativeMarks.HasValue) negativeMarksApplied = qq.NegativeMarks.Value;
                    break;
                case QuestionType.TrueFalse:
                    isCorrect = selectedOptions.Count == 1 && correctOptions.SetEquals(selectedOptions);
                    marksObtained = isCorrect ? qq.Marks : 0;
                    if (!isCorrect && qq.NegativeMarks.HasValue) negativeMarksApplied = qq.NegativeMarks.Value;
                    break;
                case QuestionType.FillInTheBlank:
                    isCorrect = !string.IsNullOrWhiteSpace(answer.TextAnswer) &&
                        qbq.Options.Any(o => o.IsCorrect && o.Text.Equals(answer.TextAnswer, StringComparison.OrdinalIgnoreCase));
                    marksObtained = isCorrect ? qq.Marks : 0;
                    if (!isCorrect && qq.NegativeMarks.HasValue) negativeMarksApplied = qq.NegativeMarks.Value;
                    break;
                case QuestionType.Numerical:
                    isCorrect = decimal.TryParse(answer.TextAnswer, System.Globalization.CultureInfo.InvariantCulture, out var numericAnswer) &&
                        qbq.Options.Any(o => o.IsCorrect && decimal.TryParse(o.Text, System.Globalization.CultureInfo.InvariantCulture, out var accepted) && numericAnswer == accepted);
                    marksObtained = isCorrect ? qq.Marks : 0;
                    if (!isCorrect && qq.NegativeMarks.HasValue) negativeMarksApplied = qq.NegativeMarks.Value;
                    break;
                case QuestionType.Matching:
                    isCorrect = IsMatchingAnswerCorrect(answer.MatchingPairsJson, qbq.Options);
                    marksObtained = isCorrect ? qq.Marks : 0;
                    if (!isCorrect && qq.NegativeMarks.HasValue) negativeMarksApplied = qq.NegativeMarks.Value;
                    break;
                case QuestionType.Ordering:
                    isCorrect = IsOrderingAnswerCorrect(answer.OrderingJson, qbq.Options);
                    marksObtained = isCorrect ? qq.Marks : 0;
                    if (!isCorrect && qq.NegativeMarks.HasValue) negativeMarksApplied = qq.NegativeMarks.Value;
                    break;
                case QuestionType.ShortAnswer:
                case QuestionType.Essay:
                case QuestionType.CaseBased:
                case QuestionType.ImageBased:
                case QuestionType.MultiPart:
                    isCorrect = false;
                    marksObtained = 0;
                    break;
                default:
                    isCorrect = false;
                    marksObtained = 0;
                    break;
            }

            totalMarksAvailable += qq.Marks;
            if (isCorrect) totalMarksObtained += qq.Marks;
            if (negativeMarksApplied.HasValue && quiz.AllowNegativeMarking)
                totalMarksObtained -= negativeMarksApplied.Value;

            var correctOptionIds = correctOptions.ToList();
            answerResults.Add(new QuizAnswerResultResponse(
                qq.Id,
                qq.Position,
                qbq.Type,
                qbq.Prompt,
                answer.SelectedOptionIds.ToList(),
                correctOptionIds,
                answer.TextAnswer,
                answer.TextResponse,
                answer.MatchingPairsJson,
                answer.OrderingJson,
                answer.CaseResponseJson,
                isCorrect,
                marksObtained,
                negativeMarksApplied,
                qbq.Explanation,
                null));
        }

        var scorePercent = totalMarksAvailable > 0 ? (int)Math.Round((double)totalMarksObtained / (double)totalMarksAvailable * 100) : 0;
        var passed = scorePercent >= quiz.PassingScorePercent;

        attempt.Status = quiz.GradingMode == GradingMode.Automatic ? QuizAttemptStatus.Graded : QuizAttemptStatus.Submitted;
        attempt.SubmittedAtUtc = DateTimeOffset.UtcNow;
        attempt.TimeSpentSeconds = (int)(DateTimeOffset.UtcNow - attempt.StartedAtUtc).TotalSeconds;
        attempt.ScorePercent = scorePercent;
        attempt.Passed = passed;
        attempt.TotalMarksObtained = totalMarksObtained;
        attempt.TotalMarksAvailable = totalMarksAvailable;
        if (quiz.GradingMode == GradingMode.Automatic)
        {
            attempt.GradedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync();

        return Ok(new QuizResultResponse(
            attempt.Id,
            scorePercent,
            passed,
            totalMarksObtained,
            totalMarksAvailable,
            attempt.SubmittedAtUtc.Value,
            attempt.TimeSpentSeconds,
            answerResults));
    }

    [HttpGet("my-attempts")]
    public async Task<IActionResult> GetMyAttempts(
        [FromQuery] Guid? quizId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.QuizAttempts.AsNoTracking()
            .Include(a => a.Quiz)
            .Where(a => a.StudentUserId == studentId);

        if (quizId.HasValue) query = query.Where(a => a.QuizId == quizId.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.StartedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new QuizAttemptHistoryResponse(
                a.Id,
                a.QuizId,
                a.Quiz.Title,
                a.AttemptNumber,
                a.Status,
                a.ScorePercent,
                a.Passed,
                a.StartedAtUtc,
                a.SubmittedAtUtc,
                a.GradedAtUtc,
                a.TimeSpentSeconds))
            .ToListAsync(cancellationToken);

        return Ok(new { Items = items, Page = page, PageSize = pageSize, TotalCount = totalCount });
    }

    private static string? ValidateQuizAnswer(QuestionType type, SubmitQuizAnswerRequest request)
    {
        switch (type)
        {
            case QuestionType.SingleChoice:
            case QuestionType.TrueFalse:
                if (request.SelectedOptionIds.Count != 1)
                    return "Choose exactly one option.";
                break;
            case QuestionType.MultipleSelect:
                if (request.SelectedOptionIds.Count == 0)
                    return "Choose at least one option.";
                break;
            case QuestionType.FillInTheBlank:
                if (string.IsNullOrWhiteSpace(request.TextAnswer))
                    return "A fill-in-the-blank answer is required.";
                break;
            case QuestionType.Numerical:
                if (string.IsNullOrWhiteSpace(request.TextAnswer) ||
                    !decimal.TryParse(request.TextAnswer, System.Globalization.CultureInfo.InvariantCulture, out _))
                    return "Enter a valid numerical answer.";
                break;
            case QuestionType.ShortAnswer:
            case QuestionType.Essay:
            case QuestionType.CaseBased:
                if (string.IsNullOrWhiteSpace(request.TextResponse))
                    return "A written answer is required.";
                break;
            case QuestionType.Matching:
                if (!IsValidJsonArray(request.MatchingPairsJson))
                    return "Matching answers must be a valid JSON array.";
                break;
            case QuestionType.Ordering:
                if (!IsValidJsonArray(request.OrderingJson))
                    return "Ordering answers must be a valid JSON array.";
                break;
            case QuestionType.ImageBased:
            case QuestionType.MultiPart:
                if (!IsValidJsonArray(request.CaseResponseJson))
                    return "Part answers must be a valid JSON array.";
                break;
        }
        return null;
    }

    private static bool IsValidJsonArray(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        try
        {
            using var document = JsonDocument.Parse(value);
            return document.RootElement.ValueKind == JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool IsMatchingAnswerCorrect(string? value, ICollection<QuestionBankOption> options)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        try
        {
            using var document = JsonDocument.Parse(value);
            if (document.RootElement.ValueKind != JsonValueKind.Array) return false;
            var accepted = options.Where(option => option.IsCorrect)
                .ToDictionary(option => option.Id.ToString(), option => option.MatchText ?? string.Empty);
            var pairs = document.RootElement.EnumerateArray().ToList();
            if (pairs.Count != accepted.Count) return false;
            foreach (var pair in pairs)
            {
                if (!pair.TryGetProperty("optionId", out var optionIdElement) ||
                    !pair.TryGetProperty("matchText", out var matchElement))
                    return false;
                var optionId = optionIdElement.GetString();
                var matchText = matchElement.GetString();
                if (optionId is null || !accepted.TryGetValue(optionId, out var acceptedText) ||
                    !string.Equals(acceptedText, matchText, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool IsOrderingAnswerCorrect(string? value, ICollection<QuestionBankOption> options)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        try
        {
            using var document = JsonDocument.Parse(value);
            if (document.RootElement.ValueKind != JsonValueKind.Array) return false;
            var submitted = document.RootElement.EnumerateArray()
                .Select(element => element.GetString()).Where(id => id is not null).ToList();
            var accepted = options.OrderBy(option => option.OrderIndex ?? option.Position)
                .Select(option => option.Id.ToString()).ToList();
            return submitted.SequenceEqual(accepted);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    private async Task<bool> IsEntitledAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return await dbContext.Enrollments.AsNoTracking()
            .AnyAsync(e => e.StudentUserId == studentId && e.CourseId == courseId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed)
                && (e.ExpiresAtUtc == null || e.ExpiresAtUtc > now), cancellationToken);
    }
}