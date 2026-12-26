using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Instructor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/feedback")]
[Authorize]
public sealed class InstructorFeedbackController(
    ApplicationDbContext dbContext,
    InstructorProfileService profiles,
    InstructorFeedbackService feedback) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] Guid? courseId,
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        try { return Ok(await feedback.GetDashboardAsync(profile.Id, courseId, from, to, cancellationToken)); }
        catch (FeedbackAuthorizationException) { return Forbid(); }
    }

    [HttpGet("reviews")]
    public async Task<IActionResult> Reviews([FromQuery] Guid? courseId, [FromQuery] int? rating,
        [FromQuery] string? search, [FromQuery] string? status, [FromQuery] string? sort,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest();
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await feedback.GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var query = dbContext.CourseReviews.AsNoTracking()
            .Include(r => r.Student).Include(r => r.Course)
            .Where(r => courseIds.Contains(r.CourseId));
        if (rating is >= 1 and <= 5) query = query.Where(r => r.Rating == rating);
        if (Enum.TryParse<CourseReviewStatus>(status, true, out var parsedStatus))
            query = query.Where(r => r.Status == parsedStatus);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => (r.Title != null && r.Title.Contains(term))
                || (r.Comment != null && r.Comment.Contains(term))
                || r.Student.FirstName.Contains(term) || r.Student.LastName.Contains(term)
                || r.Course.Title.Contains(term));
        }
        query = sort switch
        {
            "oldest" => query.OrderBy(r => r.CreatedAtUtc),
            "highest" => query.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAtUtc),
            "lowest" => query.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAtUtc),
            "updated" => query.OrderByDescending(r => r.UpdatedAtUtc),
            "unanswered" => query.Where(r => !dbContext.CourseReviewResponses.Any(x => x.ReviewId == r.Id && x.Status == CourseReviewResponseStatus.Published))
                .OrderByDescending(r => r.CreatedAtUtc),
            _ => query.OrderByDescending(r => r.CreatedAtUtc)
        };
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new InstructorReviewItem(
                r.Id, r.CourseId, r.Course.Title, r.StudentUserId,
                r.IsAnonymous ? "Anonymous Student" : r.Student.FirstName + " " + r.Student.LastName,
                r.IsAnonymous, r.IsVerifiedPurchase, r.Rating, r.Title, r.Comment,
                r.Status.ToString(), r.CreatedAtUtc, r.UpdatedAtUtc,
                dbContext.CourseReviewResponses.Any(x => x.ReviewId == r.Id && x.Status == CourseReviewResponseStatus.Published)))
            .ToListAsync(cancellationToken);
        return Ok(new InstructorReviewPage(items, page, pageSize, total));
    }

    [HttpGet("reviews/{reviewId:guid}")]
    public async Task<IActionResult> Review(Guid reviewId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var review = await dbContext.CourseReviews.AsNoTracking()
            .Include(r => r.Student).Include(r => r.Course)
            .SingleOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review is null) return NotFound();
        if (!await feedback.CanManageCourseAsync(profile.Id, review.CourseId, cancellationToken)) return Forbid();
        var responses = await dbContext.CourseReviewResponses.AsNoTracking()
            .Include(r => r.Instructor).Where(r => r.ReviewId == reviewId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new InstructorReviewResponseItem(
                r.Id, r.Content, r.Visibility.ToString(), r.Status.ToString(),
                r.Instructor.FirstName + " " + r.Instructor.LastName, r.CreatedAtUtc, r.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(new InstructorReviewDetail(
            review.Id, review.CourseId, review.Course.Title,
            review.IsAnonymous ? "Anonymous Student" : review.Student.FirstName + " " + review.Student.LastName,
            review.IsAnonymous, review.IsVerifiedPurchase, review.Rating, review.Title, review.Comment,
            review.Status.ToString(), review.CreatedAtUtc, review.UpdatedAtUtc, responses));
    }

    [HttpPost("reviews/{reviewId:guid}/responses")]
    public async Task<IActionResult> Respond(Guid reviewId, [FromBody] ReviewResponseRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var review = await dbContext.CourseReviews.SingleOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review is null) return NotFound();
        if (!await feedback.CanManageCourseAsync(profile.Id, review.CourseId, cancellationToken)) return Forbid();
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Content) || request.Content.Trim().Length > 8000)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Response content must contain 1 to 8000 characters." });
        if (!Enum.TryParse<CourseReviewResponseVisibility>(request.Visibility, true, out var visibility))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown response visibility." });
        var existing = await dbContext.CourseReviewResponses
            .Where(r => r.ReviewId == reviewId && r.Status != CourseReviewResponseStatus.Withdrawn)
            .OrderByDescending(r => r.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            existing.Content = request.Content.Trim();
            existing.Visibility = visibility;
            existing.Status = request.Publish ? CourseReviewResponseStatus.Published : CourseReviewResponseStatus.Draft;
            existing.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await feedback.AddAuditAsync(actorUserId, nameof(CourseReviewResponse), existing.Id,
                "ResponseUpdated", null, existing.Status.ToString(), cancellationToken);
            return Ok(existing);
        }
        var response = new CourseReviewResponse
        {
            Id = Guid.NewGuid(),
            ReviewId = reviewId,
            InstructorUserId = actorUserId,
            Content = request.Content.Trim(),
            Visibility = visibility,
            Status = request.Publish ? CourseReviewResponseStatus.Published : CourseReviewResponseStatus.Draft
        };
        dbContext.CourseReviewResponses.Add(response);
        await dbContext.SaveChangesAsync(cancellationToken);
        await feedback.AddAuditAsync(actorUserId, nameof(CourseReviewResponse), response.Id,
            "ResponseCreated", null, response.Status.ToString(), cancellationToken);
        if (response.Status == CourseReviewResponseStatus.Published)
        {
            dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = review.StudentUserId,
                Type = "ReviewResponse",
                Title = "Instructor response to your course review",
                Message = "An instructor has responded to your course review.",
                Link = $"/catalog",
                CreatedAtUtc = DateTimeOffset.UtcNow
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return Ok(response);
    }

    [HttpGet("surveys")]
    public async Task<IActionResult> Surveys([FromQuery] Guid? courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await feedback.GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var items = await dbContext.CourseEvaluationSurveys.AsNoTracking()
            .Include(s => s.Course).Include(s => s.Questions).Include(s => s.Responses)
            .Where(s => courseIds.Contains(s.CourseId))
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => new InstructorSurveyItem(
                s.Id, s.CourseId, s.Course.Title, s.Title, s.Description, s.Status.ToString(),
                s.IsAnonymous, s.OpensAtUtc, s.ClosesAtUtc, s.Questions.Count,
                s.Responses.Count(r => r.IsComplete), s.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("surveys")]
    public async Task<IActionResult> CreateSurvey([FromBody] CreateSurveyRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await feedback.CanManageCourseAsync(profile.Id, request.CourseId, cancellationToken)) return Forbid();
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Title) || request.Questions.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Survey title and at least one question are required." });
        var survey = new CourseEvaluationSurvey
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            CreatedByInstructorUserId = actorUserId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Status = request.Publish ? FeedbackSurveyStatus.Published : FeedbackSurveyStatus.Draft,
            IsAnonymous = request.IsAnonymous,
            OpensAtUtc = request.Publish ? DateTimeOffset.UtcNow : request.OpensAtUtc,
            ClosesAtUtc = request.ClosesAtUtc
        };
        dbContext.CourseEvaluationSurveys.Add(survey);
        for (var i = 0; i < request.Questions.Count; i++)
        {
            var question = request.Questions[i];
            if (!Enum.TryParse<FeedbackQuestionType>(question.QuestionType, true, out var questionType))
                return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown survey question type." });
            dbContext.CourseEvaluationQuestions.Add(new CourseEvaluationQuestion
            {
                Id = Guid.NewGuid(),
                SurveyId = survey.Id,
                QuestionText = question.QuestionText.Trim(),
                QuestionType = questionType,
                IsRequired = question.IsRequired,
                DisplayOrder = i,
                ConfigurationJson = question.ConfigurationJson ?? "{}"
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        await feedback.AddAuditAsync(actorUserId, nameof(CourseEvaluationSurvey), survey.Id,
            "SurveyCreated", null, survey.Status.ToString(), cancellationToken);
        return Ok(survey);
    }

    [HttpGet("surveys/{surveyId:guid}/results")]
    public async Task<IActionResult> SurveyResults(Guid surveyId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var survey = await dbContext.CourseEvaluationSurveys.AsNoTracking()
            .Include(s => s.Questions).Include(s => s.Responses).ThenInclude(r => r.Answers)
            .SingleOrDefaultAsync(s => s.Id == surveyId, cancellationToken);
        if (survey is null) return NotFound();
        if (!await feedback.CanManageCourseAsync(profile.Id, survey.CourseId, cancellationToken)) return Forbid();
        var eligible = await dbContext.Enrollments.AsNoTracking()
            .CountAsync(e => e.CourseId == survey.CourseId, cancellationToken);
        var responseCount = survey.Responses.Count(r => r.IsComplete);
        var questions = survey.Questions.OrderBy(q => q.DisplayOrder).Select(q =>
        {
            var answers = survey.Responses.SelectMany(r => r.Answers).Where(a => a.QuestionId == q.Id)
                .Select(a => a.AnswerValue).ToList();
            var distribution = answers.Where(a => int.TryParse(a, out _))
                .GroupBy(a => a).ToDictionary(g => g.Key, g => g.Count());
            return new InstructorSurveyQuestionResult(q.Id, q.QuestionText, q.QuestionType.ToString(),
                answers.Count, distribution, q.QuestionType is FeedbackQuestionType.LongText or FeedbackQuestionType.ShortText
                    ? answers : Array.Empty<string>());
        }).ToList();
        return Ok(new InstructorSurveyResults(
            survey.Id, survey.Title, survey.IsAnonymous, eligible, responseCount,
            eligible == 0 ? null : Math.Round(responseCount * 100d / eligible, 1),
            survey.Responses.OrderBy(r => r.SubmittedAtUtc).Select(r => r.SubmittedAtUtc).ToList(),
            questions));
    }

    [HttpGet("suggestions")]
    public async Task<IActionResult> Suggestions([FromQuery] Guid? courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await feedback.GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var items = await dbContext.CourseSuggestions.AsNoTracking()
            .Include(s => s.Course).Include(s => s.Category)
            .Where(s => courseIds.Contains(s.CourseId))
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => new InstructorSuggestionItem(
                s.Id, s.CourseId, s.Course.Title, s.Title, s.Description,
                s.Category != null ? s.Category.Name : null, s.Status.ToString(),
                s.InternalNote, s.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpPost("suggestions/{suggestionId:guid}/review")]
    public async Task<IActionResult> ReviewSuggestion(Guid suggestionId, [FromBody] SuggestionReviewRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var suggestion = await dbContext.CourseSuggestions.SingleOrDefaultAsync(s => s.Id == suggestionId, cancellationToken);
        if (suggestion is null) return NotFound();
        if (!await feedback.CanManageCourseAsync(profile.Id, suggestion.CourseId, cancellationToken)) return Forbid();
        if (!Enum.TryParse<FeedbackSuggestionStatus>(request.Status, true, out var status))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown suggestion status." });
        var previous = suggestion.Status.ToString();
        suggestion.Status = status;
        suggestion.InternalNote = request.InternalNote?.Trim();
        suggestion.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        if (TryGetUserId(out var actorUserId))
            await feedback.AddAuditAsync(actorUserId, nameof(CourseSuggestion), suggestion.Id,
                "SuggestionStatusChanged", previous, status.ToString(), cancellationToken);
        return Ok(suggestion);
    }

    [HttpGet("improvements")]
    public async Task<IActionResult> Improvements([FromQuery] Guid? courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await feedback.GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        return Ok(await dbContext.CourseImprovementActions.AsNoTracking()
            .Include(a => a.Course).Include(a => a.AssignedTo).Include(a => a.Category)
            .Where(a => courseIds.Contains(a.CourseId))
            .OrderBy(a => a.Status).ThenBy(a => a.DueAtUtc)
            .ToListAsync(cancellationToken));
    }

    [HttpPost("improvements")]
    public async Task<IActionResult> CreateImprovement([FromBody] CreateImprovementRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await feedback.CanManageCourseAsync(profile.Id, request.CourseId, cancellationToken)) return Forbid();
        if (!TryGetUserId(out var actorUserId)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Title)) return BadRequest();
        if (!Enum.TryParse<ImprovementPriority>(request.Priority, true, out var priority))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown priority." });
        var action = new CourseImprovementAction
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            RelatedFeedbackId = request.RelatedFeedbackId,
            CategoryId = request.CategoryId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim() ?? string.Empty,
            Priority = priority,
            Status = ImprovementStatus.Proposed,
            AssignedToUserId = request.AssignedToUserId,
            CreatedByUserId = actorUserId,
            DueAtUtc = request.DueAtUtc
        };
        dbContext.CourseImprovementActions.Add(action);
        await dbContext.SaveChangesAsync(cancellationToken);
        await feedback.AddAuditAsync(actorUserId, nameof(CourseImprovementAction), action.Id,
            "ImprovementCreated", null, action.Status.ToString(), cancellationToken);
        return Ok(action);
    }

    [HttpGet("settings/{courseId:guid}")]
    public async Task<IActionResult> GetSettings(Guid courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await feedback.CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var settings = await dbContext.FeedbackSettings.AsNoTracking()
            .SingleOrDefaultAsync(s => s.CourseId == courseId, cancellationToken);
        return Ok(settings ?? new FeedbackSettings { Id = Guid.Empty, CourseId = courseId });
    }

    [HttpPut("settings/{courseId:guid}")]
    public async Task<IActionResult> UpdateSettings(Guid courseId, [FromBody] FeedbackSettingsUpdate request,
        CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        if (!await feedback.CanManageCourseAsync(profile.Id, courseId, cancellationToken)) return Forbid();
        var settings = await dbContext.FeedbackSettings.SingleOrDefaultAsync(s => s.CourseId == courseId, cancellationToken);
        if (settings is null)
        {
            settings = new FeedbackSettings { Id = Guid.NewGuid(), CourseId = courseId };
            dbContext.FeedbackSettings.Add(settings);
        }
        settings.ReviewsEnabled = request.ReviewsEnabled;
        settings.WrittenFeedbackEnabled = request.WrittenFeedbackEnabled;
        settings.InstructorResponsesEnabled = request.InstructorResponsesEnabled;
        settings.SurveysEnabled = request.SurveysEnabled;
        settings.EditingPeriodDays = Math.Clamp(request.EditingPeriodDays, 0, 365);
        settings.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(settings);
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] Guid? courseId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(cancellationToken);
        if (profile is null) return NotFound("Instructor profile not found.");
        var courseIds = await feedback.GetAuthorizedCourseIdsAsync(profile.Id, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) return Forbid();
            courseIds = [selected];
        }
        var reviews = await dbContext.CourseReviews.AsNoTracking()
            .Include(r => r.Student).Include(r => r.Course)
            .Where(r => courseIds.Contains(r.CourseId))
            .OrderByDescending(r => r.CreatedAtUtc).ToListAsync(cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("ReviewId,Course,DisplayName,Rating,Title,Comment,Status,CreatedAtUtc,VerifiedPurchase");
        foreach (var review in reviews)
        {
            var name = review.IsAnonymous ? "Anonymous Student" : $"{review.Student.FirstName} {review.Student.LastName}";
            builder.AppendLine(string.Join(',',
                Escape(review.Id.ToString()), Escape(review.Course.Title), Escape(name),
                review.Rating.ToString(), Escape(review.Title ?? ""), Escape(review.Comment ?? ""),
                review.Status.ToString(), Escape(review.CreatedAtUtc.ToString("O")),
                review.IsVerifiedPurchase.ToString()));
        }
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
        return File(bytes, "text/csv", $"feedback-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private async Task<InstructorProfile?> GetProfileAsync(CancellationToken cancellationToken)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var userId)
            ? await profiles.GetByUserIdAsync(userId, cancellationToken)
            : null;
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out userId);

    private static string Escape(string value)
    {
        if (value.IndexOfAny([',', '"', '\r', '\n']) < 0) return value;
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    public sealed record ReviewResponseRequest(string Content, string Visibility = "Public", bool Publish = true);
    public sealed record CreateSurveyRequest(Guid CourseId, string Title, string? Description, bool IsAnonymous,
        DateTimeOffset? OpensAtUtc, DateTimeOffset? ClosesAtUtc, bool Publish, IReadOnlyList<SurveyQuestionRequest> Questions);
    public sealed record SurveyQuestionRequest(string QuestionText, string QuestionType, bool IsRequired, string? ConfigurationJson);
    public sealed record SuggestionReviewRequest(string Status, string? InternalNote);
    public sealed record CreateImprovementRequest(Guid CourseId, Guid? RelatedFeedbackId, Guid? CategoryId,
        string Title, string? Description, string Priority, Guid? AssignedToUserId, DateTimeOffset? DueAtUtc);
    public sealed record FeedbackSettingsUpdate(bool ReviewsEnabled, bool WrittenFeedbackEnabled,
        bool InstructorResponsesEnabled, bool SurveysEnabled, int EditingPeriodDays);
    public sealed record InstructorReviewItem(Guid Id, Guid CourseId, string CourseTitle, Guid StudentUserId,
        string StudentName, bool IsAnonymous, bool IsVerifiedPurchase, int Rating, string? Title, string? Comment,
        string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset? UpdatedAtUtc, bool HasResponse);
    public sealed record InstructorReviewPage(IReadOnlyList<InstructorReviewItem> Items, int Page, int PageSize, int TotalCount);
    public sealed record InstructorReviewResponseItem(Guid Id, string Content, string Visibility, string Status,
        string InstructorName, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
    public sealed record InstructorReviewDetail(Guid Id, Guid CourseId, string CourseTitle, string StudentName,
        bool IsAnonymous, bool IsVerifiedPurchase, int Rating, string? Title, string? Comment, string Status,
        DateTimeOffset CreatedAtUtc, DateTimeOffset? UpdatedAtUtc, IReadOnlyList<InstructorReviewResponseItem> Responses);
    public sealed record InstructorSurveyItem(Guid Id, Guid CourseId, string CourseTitle, string Title,
        string Description, string Status, bool IsAnonymous, DateTimeOffset? OpensAtUtc, DateTimeOffset? ClosesAtUtc,
        int QuestionCount, int ResponseCount, DateTimeOffset CreatedAtUtc);
    public sealed record InstructorSurveyQuestionResult(Guid Id, string QuestionText, string QuestionType,
        int AnswerCount, IReadOnlyDictionary<string, int> ChoiceDistribution, IReadOnlyList<string> TextAnswers);
    public sealed record InstructorSurveyResults(Guid Id, string Title, bool IsAnonymous, int EligibleParticipants,
        int Responses, double? ResponseRate, IReadOnlyList<DateTimeOffset> SubmissionTimeline,
        IReadOnlyList<InstructorSurveyQuestionResult> Questions);
    public sealed record InstructorSuggestionItem(Guid Id, Guid CourseId, string CourseTitle, string Title,
        string Description, string? Category, string Status, string? InternalNote, DateTimeOffset CreatedAtUtc);
}
