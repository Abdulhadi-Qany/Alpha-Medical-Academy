using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/exams")]
[Authorize]
public sealed class ExamDeliveryController(ApplicationDbContext dbContext, IHubContext<DashboardHub> dashboardHub) : ControllerBase
{
    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);

    [HttpGet("{id:guid}/info")]
    public async Task<IActionResult> GetInfo(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var exam = await dbContext.Exams.AsNoTracking()
            .Include(e => e.ExamQuestions)
            .SingleOrDefaultAsync(e => e.Id == id && e.Course.Status == CourseStatus.Published, cancellationToken);
        if (exam is null) return NotFound();

        if (!await IsEntitledAsync(studentId, exam.CourseId, cancellationToken))
            return Forbid();

        var attemptsUsed = await dbContext.ExamAttempts
            .CountAsync(a => a.ExamId == id && a.StudentUserId == studentId, cancellationToken);

        return Ok(new ExamInfoResponse(
            exam.Id,
            exam.Title,
            exam.Description,
            exam.Instructions,
            exam.TimeLimitMinutes,
            exam.ExamQuestions.Count,
            exam.ExamQuestions.Sum(eq => eq.Marks),
            exam.MaximumAttempts,
            attemptsUsed,
            exam.EnableProctoring,
            exam.RequireFullScreen,
            exam.PreventCopyPaste,
            exam.PreventRightClick,
            exam.MaxTabSwitches,
            exam.AvailableFromUtc,
            exam.AvailableUntilUtc));
    }

    [HttpGet("{id:guid}/start")]
    public async Task<IActionResult> StartExam(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var exam = await dbContext.Exams.AsNoTracking()
            .Include(e => e.ExamQuestions)
                .ThenInclude(eq => eq.QuestionBankQuestion)
                    .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(e => e.Id == id && e.Course.Status == CourseStatus.Published, cancellationToken);
        if (exam is null) return NotFound();

        if (!await IsEntitledAsync(studentId, exam.CourseId, cancellationToken))
            return Forbid();

        var now = DateTimeOffset.UtcNow;
        if (now < exam.AvailableFromUtc)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Exam is not yet available." });
        if (now > exam.AvailableUntilUtc)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Exam is no longer available." });

        var existing = await dbContext.ExamAttempts
            .Include(a => a.Answers)
            .Where(a => a.ExamId == id && a.StudentUserId == studentId)
            .OrderByDescending(a => a.AttemptNumber)
            .ToListAsync(cancellationToken);

        var inProgress = existing.FirstOrDefault(a => a.Status == ExamAttemptStatus.InProgress);
        if (inProgress is not null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "An attempt is already in progress." });

        var attemptCount = existing.Count;
        if (attemptCount >= exam.MaximumAttempts)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Maximum attempts reached." });

        var attemptNumber = attemptCount + 1;
        var expiresAt = exam.TimeLimitMinutes > 0 ? now.AddMinutes(exam.TimeLimitMinutes) : (DateTimeOffset?)null;

        var examQuestions = exam.ExamQuestions.OrderBy(eq => eq.Position).ToList();
        if (exam.RandomizeQuestions)
            examQuestions = examQuestions.OrderBy(_ => Guid.NewGuid()).ToList();

        var deliveryQuestions = new List<ExamDeliveryQuestionResponse>();
        foreach (var eq in examQuestions)
        {
            var qbq = eq.QuestionBankQuestion;
            var options = qbq.Options
                .OrderBy(o => o.Position)
                .Select(o => new QuizDeliveryOptionResponse(o.Id, o.Position, o.Text, o.ImageUrl, o.MatchText, o.OrderIndex))
                .ToList();

            if (exam.RandomizeAnswers)
                options = options.OrderBy(_ => Guid.NewGuid()).ToList();

            deliveryQuestions.Add(new ExamDeliveryQuestionResponse(
                eq.Id,
                eq.Position,
                qbq.Type,
                qbq.Prompt,
                eq.Marks,
                options,
                false));
        }

        var attempt = new ExamAttempt
        {
            Id = Guid.NewGuid(),
            ExamId = exam.Id,
            StudentUserId = studentId,
            AttemptNumber = attemptNumber,
            StartedAtUtc = now,
            ExpiresAtUtc = expiresAt,
            Status = ExamAttemptStatus.InProgress
        };

        dbContext.ExamAttempts.Add(attempt);
        dbContext.ExamAuditEvents.Add(new ExamAuditEvent
        {
            Id = Guid.NewGuid(),
            AttemptId = attempt.Id,
            EventType = ExamAuditEventType.AttemptStarted,
            TimestampUtc = now,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new ExamAttemptStartResponse(
            attempt.Id,
            exam.Id,
            exam.Title,
            exam.TimeLimitMinutes,
            deliveryQuestions.Count,
            attempt.StartedAtUtc,
            expiresAt,
            deliveryQuestions));
    }

    [HttpGet("{id:guid}/attempt/{attemptId:guid}")]
    public async Task<IActionResult> GetAttempt(Guid id, Guid attemptId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var attempt = await dbContext.ExamAttempts.AsNoTracking()
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamId == id && a.StudentUserId == studentId, cancellationToken);
        if (attempt is null) return NotFound();

        return Ok(new
        {
            attempt.Id,
            attempt.ExamId,
            attempt.AttemptNumber,
            attempt.Status,
            attempt.StartedAtUtc,
            attempt.ExpiresAtUtc,
            attempt.TimeSpentSeconds,
            attempt.ScorePercent,
            attempt.Passed,
            Answers = attempt.Answers.Select(a => new
            {
                a.ExamQuestionId,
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
    public async Task<IActionResult> SubmitAnswer(Guid id, Guid attemptId, [FromBody] SubmitExamAnswerRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var attempt = await dbContext.ExamAttempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamId == id && a.StudentUserId == studentId, cancellationToken);
        if (attempt is null) return NotFound();
        if (attempt.Status != ExamAttemptStatus.InProgress)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Attempt is not in progress." });

        var examQuestion = await dbContext.ExamQuestions.AsNoTracking()
            .Include(eq => eq.QuestionBankQuestion)
            .SingleOrDefaultAsync(eq => eq.Id == request.ExamQuestionId && eq.ExamId == id, cancellationToken);
        if (examQuestion is null) return NotFound();
        var answerError = ValidateExamAnswer(examQuestion.QuestionBankQuestion.Type, request);
        if (answerError is not null)
            return BadRequest(new ProblemDetails { Status = 400, Title = answerError });

        var existingAnswer = attempt.Answers.FirstOrDefault(a => a.ExamQuestionId == request.ExamQuestionId);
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
            var answer = new ExamAnswer
            {
                Id = Guid.NewGuid(),
                AttemptId = attemptId,
                ExamQuestionId = request.ExamQuestionId,
                QuestionBankQuestionId = examQuestion.QuestionBankQuestionId,
                Type = (ExamAnswerType)examQuestion.QuestionBankQuestion.Type,
                SelectedOptionIds = (request.SelectedOptionIds ?? []).ToList(),
                TextAnswer = request.TextAnswer,
                TextResponse = request.TextResponse,
                MatchingPairsJson = request.MatchingPairsJson,
                OrderingJson = request.OrderingJson,
                CaseResponseJson = request.CaseResponseJson,
                IsMarkedForReview = request.MarkedForReview
            };
            dbContext.ExamAnswers.Add(answer);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/attempt/{attemptId:guid}/event")]
    public async Task<IActionResult> RecordEvent(Guid id, Guid attemptId, [FromBody] RecordExamEventRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var attempt = await dbContext.ExamAttempts.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamId == id && a.StudentUserId == studentId, cancellationToken);
        if (attempt is null) return NotFound();

        if (!Enum.TryParse<ExamAuditEventType>(request.EventType, out var eventType))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid event type." });

        dbContext.ExamAuditEvents.Add(new ExamAuditEvent
        {
            Id = Guid.NewGuid(),
            AttemptId = attemptId,
            EventType = eventType,
            TimestampUtc = DateTimeOffset.UtcNow,
            DetailsJson = request.DetailsJson,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/attempt/{attemptId:guid}/submit")]
    public async Task<IActionResult> SubmitExam(Guid id, Guid attemptId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var attempt = await dbContext.ExamAttempts
            .Include(a => a.Answers)
                .ThenInclude(a => a.ExamQuestion)
                    .ThenInclude(eq => eq.QuestionBankQuestion)
                        .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamId == id && a.StudentUserId == studentId, cancellationToken);
        if (attempt is null) return NotFound();

        // Duplicate submission prevention: a graded/submitted attempt returns its stored result.
        if (attempt.Status is ExamAttemptStatus.Submitted or ExamAttemptStatus.Graded or ExamAttemptStatus.AutoSubmitted)
            return Conflict(new ProblemDetails { Status = 409, Title = "Attempt has already been submitted." });

        var exam = await dbContext.Exams.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();

        var now = DateTimeOffset.UtcNow;
        var autoSubmitted = attempt.ExpiresAtUtc.HasValue && now > attempt.ExpiresAtUtc.Value;

        if (exam.RequireAllQuestions)
        {
            var answeredCount = attempt.Answers.Count;
            var totalQuestions = await dbContext.ExamQuestions.CountAsync(eq => eq.ExamId == id, cancellationToken);
            if (answeredCount < totalQuestions && !autoSubmitted)
                return BadRequest(new ProblemDetails { Status = 400, Title = $"All {totalQuestions} questions must be answered." });
        }

        var (scorePercent, passed, totalMarksObtained, totalMarksAvailable, answerResults) = GradeAttempt(exam, attempt);

        attempt.Status = autoSubmitted ? ExamAttemptStatus.AutoSubmitted
            : (exam.ResultVisibility == ExamResultVisibility.Hidden ? ExamAttemptStatus.Submitted : ExamAttemptStatus.Graded);
        attempt.SubmittedAtUtc = now;
        attempt.TimeSpentSeconds = attempt.ExpiresAtUtc.HasValue
            ? (int)Math.Min((now - attempt.StartedAtUtc).TotalSeconds, (attempt.ExpiresAtUtc.Value - attempt.StartedAtUtc).TotalSeconds)
            : (int)(now - attempt.StartedAtUtc).TotalSeconds;
        attempt.ScorePercent = scorePercent;
        attempt.Passed = passed;
        attempt.TotalMarksObtained = totalMarksObtained;
        attempt.TotalMarksAvailable = totalMarksAvailable;
        if (attempt.Status == ExamAttemptStatus.Graded) attempt.GradedAtUtc = now;

        dbContext.ExamAuditEvents.Add(new ExamAuditEvent
        {
            Id = Guid.NewGuid(),
            AttemptId = attemptId,
            EventType = autoSubmitted ? ExamAuditEventType.AttemptAutoSubmitted : ExamAuditEventType.AttemptSubmitted,
            TimestampUtc = now
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
            "dashboardUpdated",
            new { type = "assessmentCompleted", examId = id, attemptId, scorePercent, passed, studentId },
            cancellationToken);

        return Ok(new ExamResultResponse(
            attempt.Id,
            scorePercent,
            passed,
            totalMarksObtained,
            totalMarksAvailable,
            attempt.SubmittedAtUtc.Value,
            attempt.TimeSpentSeconds,
            answerResults));
    }

    [HttpGet("{id:guid}/attempt/{attemptId:guid}/result")]
    public async Task<IActionResult> GetResult(Guid id, Guid attemptId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var attempt = await dbContext.ExamAttempts.AsNoTracking()
            .Include(a => a.Answers)
                .ThenInclude(a => a.ExamQuestion)
                    .ThenInclude(eq => eq.QuestionBankQuestion)
                        .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamId == id && a.StudentUserId == studentId, cancellationToken);
        if (attempt is null) return NotFound();

        var exam = await dbContext.Exams.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();

        var now = DateTimeOffset.UtcNow;
        var canView = exam.ResultVisibility switch
        {
            ExamResultVisibility.Hidden => false,
            ExamResultVisibility.AfterSubmission => attempt.SubmittedAtUtc.HasValue,
            ExamResultVisibility.AfterDeadline => now > exam.AvailableUntilUtc,
            ExamResultVisibility.AfterGrading => attempt.Status == ExamAttemptStatus.Graded,
            ExamResultVisibility.AfterPublication => attempt.Status == ExamAttemptStatus.Graded,
            _ => false
        };

        if (!canView)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Results are not yet available." });

        var results = attempt.Answers.Select(answer =>
        {
            var eq = answer.ExamQuestion;
            var qbq = eq.QuestionBankQuestion;
            var correctOptions = exam.ShowCorrectAnswers
                ? qbq.Options.Where(o => o.IsCorrect).Select(o => o.Id).ToList()
                : new List<Guid>();
            return new ExamAnswerResultResponse(
                eq.Id,
                eq.Position,
                qbq.Type,
                qbq.Prompt,
                answer.SelectedOptionIds.ToList(),
                correctOptions,
                answer.TextAnswer,
                answer.TextResponse,
                answer.MatchingPairsJson,
                answer.OrderingJson,
                answer.CaseResponseJson,
                answer.IsCorrect,
                answer.MarksObtained,
                answer.NegativeMarksApplied,
                exam.ShowExplanations ? qbq.Explanation : null,
                answer.GradingNotes);
        }).ToList();

        return Ok(new ExamResultResponse(
            attempt.Id,
            attempt.ScorePercent,
            attempt.Passed,
            attempt.TotalMarksObtained,
            attempt.TotalMarksAvailable,
            attempt.SubmittedAtUtc ?? now,
            attempt.TimeSpentSeconds,
            results));
    }

    [HttpGet("my-attempts")]
    public async Task<IActionResult> GetMyAttempts(
        [FromQuery] Guid? examId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.ExamAttempts.AsNoTracking()
            .Include(a => a.Exam)
            .Where(a => a.StudentUserId == studentId);

        if (examId.HasValue) query = query.Where(a => a.ExamId == examId.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.StartedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new ExamAttemptHistoryResponse(
                a.Id,
                a.ExamId,
                a.Exam.Title,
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

    private static (int ScorePercent, bool Passed, decimal TotalMarksObtained, decimal TotalMarksAvailable, List<ExamAnswerResultResponse> Results) GradeAttempt(Exam exam, ExamAttempt attempt)
    {
        var totalMarksAvailable = 0m;
        var totalMarksObtained = 0m;
        var results = new List<ExamAnswerResultResponse>();

        foreach (var answer in attempt.Answers)
        {
            var eq = answer.ExamQuestion;
            var qbq = eq.QuestionBankQuestion;
            var correctOptions = qbq.Options.Where(o => o.IsCorrect).Select(o => o.Id).ToHashSet();
            var selectedOptions = answer.SelectedOptionIds.ToHashSet();

            var isCorrect = false;
            var marksObtained = 0m;
            decimal? negativeMarksApplied = null;

            switch (qbq.Type)
            {
                case QuestionType.SingleChoice:
                case QuestionType.TrueFalse:
                    isCorrect = selectedOptions.Count == 1 && correctOptions.SetEquals(selectedOptions);
                    break;
                case QuestionType.MultipleSelect:
                    isCorrect = selectedOptions.Count > 0 && correctOptions.SetEquals(selectedOptions);
                    break;
                case QuestionType.FillInTheBlank:
                    isCorrect = !string.IsNullOrWhiteSpace(answer.TextAnswer) &&
                        qbq.Options.Any(o => o.IsCorrect && o.Text.Equals(answer.TextAnswer, StringComparison.OrdinalIgnoreCase));
                    break;
                case QuestionType.Numerical:
                    isCorrect = decimal.TryParse(answer.TextAnswer, System.Globalization.CultureInfo.InvariantCulture, out var numericAnswer) &&
                        qbq.Options.Any(o => o.IsCorrect && decimal.TryParse(o.Text, System.Globalization.CultureInfo.InvariantCulture, out var accepted) && numericAnswer == accepted);
                    break;
                case QuestionType.Matching:
                    isCorrect = IsMatchingAnswerCorrect(answer.MatchingPairsJson, qbq.Options);
                    break;
                case QuestionType.Ordering:
                    isCorrect = IsOrderingAnswerCorrect(answer.OrderingJson, qbq.Options);
                    break;
                default:
                    isCorrect = false;
                    break;
            }

            if (isCorrect) marksObtained = eq.Marks;
            else if (eq.NegativeMarks.HasValue) negativeMarksApplied = eq.NegativeMarks.Value;

            totalMarksAvailable += eq.Marks;
            totalMarksObtained += marksObtained;
            if (negativeMarksApplied.HasValue && exam.AllowNegativeMarking)
                totalMarksObtained -= negativeMarksApplied.Value;

            answer.IsCorrect = isCorrect;
            answer.IsAutoGraded = true;
            answer.MarksObtained = marksObtained;
            answer.NegativeMarksApplied = negativeMarksApplied;
            answer.GradedAtUtc = DateTimeOffset.UtcNow;

            results.Add(new ExamAnswerResultResponse(
                eq.Id,
                eq.Position,
                qbq.Type,
                qbq.Prompt,
                answer.SelectedOptionIds.ToList(),
                correctOptions.ToList(),
                answer.TextAnswer,
                answer.TextResponse,
                answer.MatchingPairsJson,
                answer.OrderingJson,
                answer.CaseResponseJson,
                isCorrect,
                marksObtained,
                negativeMarksApplied,
                exam.ShowExplanations ? qbq.Explanation : null,
                null));
        }

        var scorePercent = totalMarksAvailable > 0
            ? (int)Math.Round((double)totalMarksObtained / (double)totalMarksAvailable * 100)
            : 0;
        var passed = scorePercent >= exam.PassingScorePercent;

        return (scorePercent, passed, totalMarksObtained, totalMarksAvailable, results);
    }

    private static string? ValidateExamAnswer(QuestionType type, SubmitExamAnswerRequest request)
    {
        switch (type)
        {
            case QuestionType.SingleChoice:
            case QuestionType.TrueFalse:
                if (request.SelectedOptionIds.Count != 1) return "Choose exactly one option.";
                break;
            case QuestionType.MultipleSelect:
                if (request.SelectedOptionIds.Count == 0) return "Choose at least one option.";
                break;
            case QuestionType.FillInTheBlank:
                if (string.IsNullOrWhiteSpace(request.TextAnswer)) return "A fill-in-the-blank answer is required.";
                break;
            case QuestionType.Numerical:
                if (string.IsNullOrWhiteSpace(request.TextAnswer) ||
                    !decimal.TryParse(request.TextAnswer, System.Globalization.CultureInfo.InvariantCulture, out _))
                    return "Enter a valid numerical answer.";
                break;
            case QuestionType.ShortAnswer:
            case QuestionType.Essay:
            case QuestionType.CaseBased:
                if (string.IsNullOrWhiteSpace(request.TextResponse)) return "A written answer is required.";
                break;
            case QuestionType.Matching:
                if (!IsValidJsonArray(request.MatchingPairsJson)) return "Matching answers must be a valid JSON array.";
                break;
            case QuestionType.Ordering:
                if (!IsValidJsonArray(request.OrderingJson)) return "Ordering answers must be a valid JSON array.";
                break;
            case QuestionType.ImageBased:
            case QuestionType.MultiPart:
                if (!IsValidJsonArray(request.CaseResponseJson)) return "Part answers must be a valid JSON array.";
                break;
        }
        return null;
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

    private async Task<bool> IsEntitledAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return await dbContext.Enrollments.AsNoTracking()
            .AnyAsync(e => e.StudentUserId == studentId && e.CourseId == courseId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed)
                && (e.ExpiresAtUtc == null || e.ExpiresAtUtc > now), cancellationToken);
    }
}

public sealed record RecordExamEventRequest(string EventType, string? DetailsJson);