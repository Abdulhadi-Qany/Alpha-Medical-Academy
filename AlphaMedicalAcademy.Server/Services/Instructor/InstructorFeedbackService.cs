using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorFeedbackService(ApplicationDbContext dbContext)
{
    public async Task<bool> CanManageCourseAsync(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .AnyAsync(a => a.InstructorProfileId == instructorProfileId && a.CourseId == courseId
                && (a.CanManageStudents || a.CanManageContent), cancellationToken);
    }

    public async Task<List<Guid>> GetAuthorizedCourseIdsAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == instructorProfileId
                && (a.CanManageStudents || a.CanManageContent))
            .Select(a => a.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<FeedbackDashboardDto> GetDashboardAsync(
        Guid instructorProfileId, Guid? courseId, DateTimeOffset? from, DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var courseIds = await GetAuthorizedCourseIdsAsync(instructorProfileId, cancellationToken);
        if (courseId is Guid selected)
        {
            if (!courseIds.Contains(selected)) throw new FeedbackAuthorizationException();
            courseIds = [selected];
        }

        var query = dbContext.CourseReviews.AsNoTracking()
            .Where(r => courseIds.Contains(r.CourseId) && r.Status == CourseReviewStatus.Published);
        if (from.HasValue) query = query.Where(r => r.CreatedAtUtc >= from.Value);
        if (to.HasValue) query = query.Where(r => r.CreatedAtUtc <= to.Value);

        var reviews = await query.ToListAsync(cancellationToken);
        var total = reviews.Count;
        var average = total == 0 ? (double?)null : Math.Round(reviews.Average(r => r.Rating), 2);
        var positive = total == 0 ? (double?)null : Math.Round(reviews.Count(r => r.Rating >= 4) * 100d / total, 1);
        var negative = total == 0 ? (double?)null : Math.Round(reviews.Count(r => r.Rating <= 2) * 100d / total, 1);
        var unanswered = await dbContext.CourseReviews.AsNoTracking()
            .CountAsync(r => courseIds.Contains(r.CourseId)
                && r.Status == CourseReviewStatus.Published
                && !dbContext.CourseReviewResponses.Any(response => response.ReviewId == r.Id
                    && response.Status == CourseReviewResponseStatus.Published), cancellationToken);
        var responseTimes = await dbContext.CourseReviewResponses.AsNoTracking()
            .Where(response => response.Status == CourseReviewResponseStatus.Published
                && courseIds.Contains(response.Review.CourseId))
            .Select(response => new { ResponseAt = response.CreatedAtUtc, ReviewAt = response.Review.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        var averageResponse = responseTimes.Count == 0
            ? (double?)null
            : Math.Round(responseTimes.Average(x => (x.ResponseAt - x.ReviewAt).TotalMinutes), 1);

        var distribution = Enumerable.Range(1, 5).ToDictionary(
            rating => rating,
            rating => reviews.Count(r => r.Rating == rating));

        var surveys = dbContext.CourseEvaluationSurveys.AsNoTracking()
            .Where(s => courseIds.Contains(s.CourseId));
        var eligible = await dbContext.Enrollments.AsNoTracking()
            .CountAsync(e => courseIds.Contains(e.CourseId), cancellationToken);
        var responseCount = await dbContext.CourseEvaluationResponses.AsNoTracking()
            .CountAsync(r => surveys.Any(s => s.Id == r.SurveyId), cancellationToken);
        var surveyResponseRate = eligible == 0 ? (double?)null : Math.Round(responseCount * 100d / eligible, 1);

        var newReviews = reviews.Count(r => r.CreatedAtUtc >= DateTimeOffset.UtcNow.AddDays(-7));
        return new FeedbackDashboardDto(total, average, newReviews, unanswered, averageResponse,
            positive, negative, surveyResponseRate, distribution,
            reviews.Count(r => r.CreatedAtUtc >= DateTimeOffset.UtcNow.AddDays(-7)));
    }

    public async Task AddAuditAsync(Guid actorUserId, string entityType, Guid entityId,
        string action, string? previousState, string? newState, CancellationToken cancellationToken)
    {
        dbContext.FeedbackAuditLogs.Add(new FeedbackAuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId,
            EntityType = entityType,
            EntityId = entityId,
            ActionType = action,
            PreviousState = previousState,
            NewState = newState
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class FeedbackAuthorizationException : Exception;

public sealed record FeedbackDashboardDto(
    int TotalReviews,
    double? AverageRating,
    int NewReviews,
    int UnansweredReviews,
    double? AverageResponseTimeMinutes,
    double? PositivePercentage,
    double? NegativePercentage,
    double? SurveyResponseRate,
    IReadOnlyDictionary<int, int> RatingDistribution,
    int ReviewsLast7Days);
