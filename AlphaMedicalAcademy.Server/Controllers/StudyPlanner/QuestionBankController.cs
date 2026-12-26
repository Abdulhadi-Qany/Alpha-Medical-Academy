using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using StudyPlannerEntities = AlphaMedicalAcademy.Server.Data.StudyPlanner;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers.StudyPlanner;

[ApiController]
[Route("api/v1/student/question-bank")]
[Authorize]
public sealed class QuestionBankController(ApplicationDbContext dbContext, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetItems(
        [FromQuery] Guid? courseId,
        [FromQuery] bool dueOnly = false,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var query = dbContext.QuestionBankItems.AsNoTracking()
            .Where(q => q.StudentUserId == studentId);

        if (courseId.HasValue)
            query = query.Where(q => q.CourseId == courseId.Value);

        if (dueOnly)
            query = query.Where(q => q.Reviews.Any(r => r.NextReviewAtUtc <= DateTimeOffset.UtcNow));

        var items = await query
            .Include(q => q.Course)
            .Include(q => q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).Take(1))
            .OrderByDescending(q => q.UpdatedAtUtc)
            .Select(q => new QuestionBankItemResponse(
                q.Id,
                q.CourseId,
                q.Course != null ? q.Course.Title : null,
                q.Question,
                q.Answer,
                q.Explanation,
                q.Difficulty.ToString(),
                q.Tags,
                q.Source,
                q.CreatedAtUtc,
                q.UpdatedAtUtc,
                q.Reviews.Select(r => new QuestionReviewResponse(
                    r.Id,
                    r.QuestionBankItemId,
                    r.Quality,
                    r.IntervalDays,
                    r.EaseFactor,
                    r.ReviewedAtUtc,
                    r.NextReviewAtUtc,
                    r.RepetitionCount,
                    r.Lapses)).ToList(),
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.NextReviewAtUtc
                    : null,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.IntervalDays
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.EaseFactor
                    : 2.5,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.RepetitionCount
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.Lapses
                    : 0))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetItem(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var item = await dbContext.QuestionBankItems.AsNoTracking()
            .Where(q => q.Id == id && q.StudentUserId == studentId)
            .Include(q => q.Course)
            .Include(q => q.Reviews.OrderByDescending(r => r.ReviewedAtUtc))
            .Select(q => new QuestionBankItemResponse(
                q.Id,
                q.CourseId,
                q.Course != null ? q.Course.Title : null,
                q.Question,
                q.Answer,
                q.Explanation,
                q.Difficulty.ToString(),
                q.Tags,
                q.Source,
                q.CreatedAtUtc,
                q.UpdatedAtUtc,
                q.Reviews.Select(r => new QuestionReviewResponse(
                    r.Id,
                    r.QuestionBankItemId,
                    r.Quality,
                    r.IntervalDays,
                    r.EaseFactor,
                    r.ReviewedAtUtc,
                    r.NextReviewAtUtc,
                    r.RepetitionCount,
                    r.Lapses)).ToList(),
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.NextReviewAtUtc
                    : null,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.IntervalDays
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.EaseFactor
                    : 2.5,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.RepetitionCount
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.Lapses
                    : 0))
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> CreateItem([FromBody] CreateQuestionBankItemRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Question)) return BadRequest(new { error = "Question is required." });
        if (!Enum.TryParse<StudyPlannerEntities.QuestionDifficulty>(request.Difficulty ?? "Medium", true, out var difficulty)) difficulty = StudyPlannerEntities.QuestionDifficulty.Medium;

        var item = new StudyPlannerEntities.QuestionBankItem
        {
            StudentUserId = studentId,
            CourseId = request.CourseId,
            Question = request.Question.Trim(),
            Answer = request.Answer?.Trim(),
            Explanation = request.Explanation?.Trim(),
            Difficulty = difficulty,
            Tags = request.Tags?.Trim(),
            Source = request.Source?.Trim()
        };

        dbContext.QuestionBankItems.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = await dbContext.QuestionBankItems.AsNoTracking()
            .Where(q => q.Id == item.Id)
            .Include(q => q.Course)
            .Select(q => new QuestionBankItemResponse(
                q.Id,
                q.CourseId,
                q.Course != null ? q.Course.Title : null,
                q.Question,
                q.Answer,
                q.Explanation,
                q.Difficulty.ToString(),
                q.Tags,
                q.Source,
                q.CreatedAtUtc,
                q.UpdatedAtUtc,
                new List<QuestionReviewResponse>(),
                null,
                0,
                2.5,
                0,
                0))
            .FirstAsync(cancellationToken);

        return CreatedAtAction(nameof(GetItem), new { id = item.Id }, response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateItem(Guid id, [FromBody] UpdateQuestionBankItemRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var item = await dbContext.QuestionBankItems.FirstOrDefaultAsync(q => q.Id == id && q.StudentUserId == studentId, cancellationToken);
        if (item is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.Question))
            item.Question = request.Question.Trim();

        if (request.CourseId.HasValue)
            item.CourseId = request.CourseId.Value;

        if (request.Answer != null)
            item.Answer = request.Answer.Trim();

        if (request.Explanation != null)
            item.Explanation = request.Explanation.Trim();

        if (!string.IsNullOrWhiteSpace(request.Difficulty) && Enum.TryParse<StudyPlannerEntities.QuestionDifficulty>(request.Difficulty, true, out var difficulty))
            item.Difficulty = difficulty;

        if (request.Tags != null)
            item.Tags = request.Tags.Trim();

        if (request.Source != null)
            item.Source = request.Source.Trim();

        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = await dbContext.QuestionBankItems.AsNoTracking()
            .Where(q => q.Id == id)
            .Include(q => q.Course)
            .Include(q => q.Reviews.OrderByDescending(r => r.ReviewedAtUtc))
            .Select(q => new QuestionBankItemResponse(
                q.Id,
                q.CourseId,
                q.Course != null ? q.Course.Title : null,
                q.Question,
                q.Answer,
                q.Explanation,
                q.Difficulty.ToString(),
                q.Tags,
                q.Source,
                q.CreatedAtUtc,
                q.UpdatedAtUtc,
                q.Reviews.Select(r => new QuestionReviewResponse(
                    r.Id,
                    r.QuestionBankItemId,
                    r.Quality,
                    r.IntervalDays,
                    r.EaseFactor,
                    r.ReviewedAtUtc,
                    r.NextReviewAtUtc,
                    r.RepetitionCount,
                    r.Lapses)).ToList(),
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.NextReviewAtUtc
                    : null,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.IntervalDays
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.EaseFactor
                    : 2.5,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.RepetitionCount
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.Lapses
                    : 0))
            .FirstAsync(cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteItem(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var item = await dbContext.QuestionBankItems.FirstOrDefaultAsync(q => q.Id == id && q.StudentUserId == studentId, cancellationToken);
        if (item is null) return NotFound();

        dbContext.QuestionBankItems.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/review")]
    public async Task<IActionResult> ReviewItem(Guid id, [FromBody] ReviewRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var item = await dbContext.QuestionBankItems
            .Include(q => q.Reviews)
            .FirstOrDefaultAsync(q => q.Id == id && q.StudentUserId == studentId, cancellationToken);

        if (item is null) return NotFound();

        if (request.Quality < 0 || request.Quality > 5) return BadRequest(new { error = "Quality must be between 0 and 5." });

        var lastReview = item.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault();
        var easeFactor = lastReview?.EaseFactor ?? 2.5;
        var intervalDays = 1;
        var repetitionCount = 0;
        var lapses = 0;

        if (lastReview != null)
        {
            easeFactor = lastReview.EaseFactor;
            repetitionCount = lastReview.RepetitionCount;
            lapses = lastReview.Lapses;
        }

        // SM2 Algorithm
        if (request.Quality >= 3)
        {
            if (repetitionCount == 0)
                intervalDays = 1;
            else if (repetitionCount == 1)
                intervalDays = 6;
            else
                intervalDays = (int)Math.Round(lastReview!.IntervalDays * easeFactor);

            repetitionCount++;
        }
        else
        {
            intervalDays = 1;
            repetitionCount = 0;
            lapses++;
        }

        // Update ease factor
        easeFactor = Math.Max(1.3, easeFactor + (0.1 - (5 - request.Quality) * (0.08 + (5 - request.Quality) * 0.02)));

        var now = DateTimeOffset.UtcNow;
        var nextReview = now.AddDays(intervalDays);

        var review = new StudyPlannerEntities.QuestionReview
        {
            QuestionBankItemId = id,
            Quality = request.Quality,
            IntervalDays = intervalDays,
            EaseFactor = easeFactor,
            ReviewedAtUtc = now,
            NextReviewAtUtc = nextReview,
            RepetitionCount = repetitionCount,
            Lapses = lapses
        };

        dbContext.QuestionReviews.Add(review);
        item.UpdatedAtUtc = now;
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = await dbContext.QuestionBankItems.AsNoTracking()
            .Where(q => q.Id == id)
            .Include(q => q.Course)
            .Include(q => q.Reviews.OrderByDescending(r => r.ReviewedAtUtc))
            .Select(q => new QuestionBankItemResponse(
                q.Id,
                q.CourseId,
                q.Course != null ? q.Course.Title : null,
                q.Question,
                q.Answer,
                q.Explanation,
                q.Difficulty.ToString(),
                q.Tags,
                q.Source,
                q.CreatedAtUtc,
                q.UpdatedAtUtc,
                q.Reviews.Select(r => new QuestionReviewResponse(
                    r.Id,
                    r.QuestionBankItemId,
                    r.Quality,
                    r.IntervalDays,
                    r.EaseFactor,
                    r.ReviewedAtUtc,
                    r.NextReviewAtUtc,
                    r.RepetitionCount,
                    r.Lapses)).ToList(),
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.NextReviewAtUtc
                    : null,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.IntervalDays
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.EaseFactor
                    : 2.5,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.RepetitionCount
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.Lapses
                    : 0))
            .FirstAsync(cancellationToken);

        return Ok(response);
    }

    [HttpGet("due")]
    public async Task<IActionResult> GetDueQuestions([FromQuery] int limit = 20, CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var now = DateTimeOffset.UtcNow;
        var items = await dbContext.QuestionBankItems.AsNoTracking()
            .Where(q => q.StudentUserId == studentId
                && q.Reviews.Any(r => r.NextReviewAtUtc <= now))
            .Include(q => q.Course)
            .Include(q => q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).Take(1))
            .OrderBy(q => q.Reviews.Min(r => r.NextReviewAtUtc))
            .Take(limit)
            .Select(q => new QuestionBankItemResponse(
                q.Id,
                q.CourseId,
                q.Course != null ? q.Course.Title : null,
                q.Question,
                q.Answer,
                q.Explanation,
                q.Difficulty.ToString(),
                q.Tags,
                q.Source,
                q.CreatedAtUtc,
                q.UpdatedAtUtc,
                q.Reviews.Select(r => new QuestionReviewResponse(
                    r.Id,
                    r.QuestionBankItemId,
                    r.Quality,
                    r.IntervalDays,
                    r.EaseFactor,
                    r.ReviewedAtUtc,
                    r.NextReviewAtUtc,
                    r.RepetitionCount,
                    r.Lapses)).ToList(),
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.NextReviewAtUtc
                    : null,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.IntervalDays
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.EaseFactor
                    : 2.5,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.RepetitionCount
                    : 0,
                q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).FirstOrDefault() != null
                    ? q.Reviews.OrderByDescending(r => r.ReviewedAtUtc).First()!.Lapses
                    : 0))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var settings = await dbContext.SpacedRepetitionSettings.AsNoTracking()
            .Where(s => s.StudentUserId == studentId)
            .Select(s => new SpacedRepetitionSettingsResponse(
                s.Id,
                s.Algorithm.ToString(),
                s.InitialEaseFactor,
                s.MinIntervalDays,
                s.MaxIntervalDays,
                s.EasyBonus,
                s.HardPenalty,
                s.NewCardsPerDay,
                s.MaxReviewsPerDay,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (settings is null)
        {
            // Return defaults
            return Ok(new SpacedRepetitionSettingsResponse(
                Guid.Empty,
                "SM2",
                2.5,
                1,
                365,
                1.3,
                1.2,
                20,
                100,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow));
        }

        return Ok(settings);
    }

    [HttpPut("settings")]
    public async Task<IActionResult> UpdateSettings([FromBody] UpdateSpacedRepetitionSettingsRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var settings = await dbContext.SpacedRepetitionSettings.FirstOrDefaultAsync(s => s.StudentUserId == studentId, cancellationToken);

        if (settings is null)
        {
            if (!Enum.TryParse<StudyPlannerEntities.SpacedRepetitionAlgorithm>(request.Algorithm ?? "SM2", true, out var algorithm)) algorithm = StudyPlannerEntities.SpacedRepetitionAlgorithm.SM2;

            settings = new StudyPlannerEntities.SpacedRepetitionSettings
            {
                StudentUserId = studentId,
                Algorithm = algorithm,
                InitialEaseFactor = request.InitialEaseFactor ?? 2.5,
                MinIntervalDays = request.MinIntervalDays ?? 1,
                MaxIntervalDays = request.MaxIntervalDays ?? 365,
                EasyBonus = request.EasyBonus ?? 1.3,
                HardPenalty = request.HardPenalty ?? 1.2,
                NewCardsPerDay = request.NewCardsPerDay ?? 20,
                MaxReviewsPerDay = request.MaxReviewsPerDay ?? 100
            };

            dbContext.SpacedRepetitionSettings.Add(settings);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(request.Algorithm) && Enum.TryParse<StudyPlannerEntities.SpacedRepetitionAlgorithm>(request.Algorithm, true, out var algorithm))
                settings.Algorithm = algorithm;

            if (request.InitialEaseFactor.HasValue)
                settings.InitialEaseFactor = request.InitialEaseFactor.Value;

            if (request.MinIntervalDays.HasValue)
                settings.MinIntervalDays = request.MinIntervalDays.Value;

            if (request.MaxIntervalDays.HasValue)
                settings.MaxIntervalDays = request.MaxIntervalDays.Value;

            if (request.EasyBonus.HasValue)
                settings.EasyBonus = request.EasyBonus.Value;

            if (request.HardPenalty.HasValue)
                settings.HardPenalty = request.HardPenalty.Value;

            if (request.NewCardsPerDay.HasValue)
                settings.NewCardsPerDay = request.NewCardsPerDay.Value;

            if (request.MaxReviewsPerDay.HasValue)
                settings.MaxReviewsPerDay = request.MaxReviewsPerDay.Value;

            settings.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new SpacedRepetitionSettingsResponse(
            settings.Id,
            settings.Algorithm.ToString(),
            settings.InitialEaseFactor,
            settings.MinIntervalDays,
            settings.MaxIntervalDays,
            settings.EasyBonus,
            settings.HardPenalty,
            settings.NewCardsPerDay,
            settings.MaxReviewsPerDay,
            settings.CreatedAtUtc,
            settings.UpdatedAtUtc);

        return Ok(response);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var now = DateTimeOffset.UtcNow;
        var todayStart = now.Date;
        var todayEnd = todayStart.AddDays(1);

        var totalQuestions = await dbContext.QuestionBankItems.CountAsync(q => q.StudentUserId == studentId, cancellationToken);
        var dueQuestions = await dbContext.QuestionBankItems.CountAsync(q => q.StudentUserId == studentId && q.Reviews.Any(r => r.NextReviewAtUtc <= now), cancellationToken);
        var reviewedToday = await dbContext.QuestionReviews.CountAsync(r => r.QuestionBankItem.StudentUserId == studentId && r.ReviewedAtUtc >= todayStart && r.ReviewedAtUtc < todayEnd, cancellationToken);
        var totalReviews = await dbContext.QuestionReviews.CountAsync(r => r.QuestionBankItem.StudentUserId == studentId, cancellationToken);

        var avgEaseFactor = await dbContext.QuestionReviews
            .Where(r => r.QuestionBankItem.StudentUserId == studentId)
            .GroupBy(r => r.QuestionBankItemId)
            .Select(g => g.OrderByDescending(r => r.ReviewedAtUtc).First().EaseFactor)
            .DefaultIfEmpty(2.5)
            .AverageAsync(cancellationToken);

        return Ok(new QuestionBankStatsResponse(
            totalQuestions,
            dueQuestions,
            reviewedToday,
            avgEaseFactor,
            totalReviews));
    }
}

public sealed record QuestionBankItemResponse(
    Guid Id,
    Guid? CourseId,
    string? CourseTitle,
    string Question,
    string? Answer,
    string? Explanation,
    string Difficulty,
    string? Tags,
    string? Source,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    IReadOnlyList<QuestionReviewResponse> Reviews,
    DateTimeOffset? NextReviewAtUtc,
    int IntervalDays,
    double EaseFactor,
    int RepetitionCount,
    int Lapses);

public sealed record QuestionReviewResponse(
    Guid Id,
    Guid QuestionBankItemId,
    int Quality,
    int IntervalDays,
    double EaseFactor,
    DateTimeOffset ReviewedAtUtc,
    DateTimeOffset NextReviewAtUtc,
    int RepetitionCount,
    int Lapses);

public sealed record CreateQuestionBankItemRequest(
    Guid? CourseId,
    string Question,
    string? Answer,
    string? Explanation,
    string? Difficulty,
    string? Tags,
    string? Source);

public sealed record UpdateQuestionBankItemRequest(
    string? Question,
    Guid? CourseId,
    string? Answer,
    string? Explanation,
    string? Difficulty,
    string? Tags,
    string? Source);

public sealed record ReviewRequest(int Quality);

public sealed record SpacedRepetitionSettingsResponse(
    Guid Id,
    string Algorithm,
    double InitialEaseFactor,
    int MinIntervalDays,
    int MaxIntervalDays,
    double EasyBonus,
    double HardPenalty,
    int NewCardsPerDay,
    int MaxReviewsPerDay,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record UpdateSpacedRepetitionSettingsRequest(
    string? Algorithm,
    double? InitialEaseFactor,
    int? MinIntervalDays,
    int? MaxIntervalDays,
    double? EasyBonus,
    double? HardPenalty,
    int? NewCardsPerDay,
    int? MaxReviewsPerDay);

public sealed record QuestionBankStatsResponse(
    int TotalQuestions,
    int DueQuestions,
    int ReviewedToday,
    double AverageEaseFactor,
    int TotalReviews);