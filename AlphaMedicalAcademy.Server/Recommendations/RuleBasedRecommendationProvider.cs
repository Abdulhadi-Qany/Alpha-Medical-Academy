using System.Linq.Expressions;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Discovery;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Recommendations;

/// <summary>
/// Explainable, rule-based recommendation engine. Each recommendation carries a numeric score and
/// human-readable reasons so the ranking is transparent. Signals used:
/// <list type="bullet">
/// <item>Student interests (departments / categories / subcategories of previous enrollments).</item>
/// <item>Previous enrollments (courses already taken are excluded).</item>
/// <item>Course categories (same category as enrolled courses).</item>
/// <item>Course popularity (enrollment count).</item>
/// <item>Course ratings (average review score).</item>
/// <item>Similar learning pathways (courses unlocked by, or leading to, enrolled courses).</item>
/// </list>
/// </summary>
public sealed class RuleBasedRecommendationProvider(ApplicationDbContext dbContext) : IRecommendationProvider
{
    private const double DepartmentWeight = 3.0;
    private const double CategoryWeight = 2.0;
    private const double SubcategoryWeight = 1.0;
    private const double PathwayWeight = 4.0;
    private const double RatingWeight = 0.5;
    private const double PopularityWeight = 0.02;
    private const int PopularityCeiling = 100;

    public async Task<PagedRecommendationResponse> GetRecommendationsAsync(
        Guid studentId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var enrolledCourseIds = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentUserId == studentId)
            .Select(enrollment => enrollment.CourseId)
            .ToHashSetAsync(cancellationToken);

        var enrolledCourses = await dbContext.Courses.AsNoTracking()
            .Where(course => enrolledCourseIds.Contains(course.Id))
            .Select(course => new { course.DepartmentId, course.CategoryId, course.SubcategoryId })
            .ToListAsync(cancellationToken);

        var interestDepartments = enrolledCourses.Select(course => course.DepartmentId).ToHashSet();
        var interestCategories = enrolledCourses.Select(course => course.CategoryId).ToHashSet();
        var interestSubcategories = enrolledCourses
            .Where(course => course.SubcategoryId.HasValue)
            .Select(course => course.SubcategoryId!.Value)
            .ToHashSet();

        // Learning pathways: courses that are unlocked by (require) a course the student has taken.
        var pathwayCourseIds = await dbContext.CoursePrerequisites.AsNoTracking()
            .Where(prerequisite => prerequisite.RequiredCourseId != null
                && enrolledCourseIds.Contains(prerequisite.RequiredCourseId.Value))
            .Select(prerequisite => prerequisite.CourseId)
            .ToHashSetAsync(cancellationToken);

        var candidates = await dbContext.Courses.AsNoTracking()
            .Where(course => course.Status == CourseStatus.Published && !enrolledCourseIds.Contains(course.Id))
            .Select(_discoveryProjection)
            .ToListAsync(cancellationToken);

        var scored = candidates
            .Select(course => Score(course, interestDepartments, interestCategories, interestSubcategories, pathwayCourseIds))
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => candidate.Course.CreatedAtUtc)
            .ThenBy(candidate => candidate.Course.Id)
            .ToList();

        var totalCount = scored.Count;
        var pageItems = scored
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(candidate => ToResponse(candidate.Course, candidate.Score, candidate.Reasons))
            .ToList();

        return new PagedRecommendationResponse(pageItems, page, pageSize, totalCount);
    }

    private static ScoredCandidate Score(
        CourseDiscoveryResponse course,
        IReadOnlySet<Guid> interestDepartments,
        IReadOnlySet<Guid> interestCategories,
        IReadOnlySet<Guid> interestSubcategories,
        IReadOnlySet<Guid> pathwayCourseIds)
    {
        var score = 0.0;
        var reasons = new List<string>();

        if (interestDepartments.Contains(course.DepartmentId))
        {
            score += DepartmentWeight;
            reasons.Add($"Matches your interest in {course.Department}");
        }

        if (interestCategories.Contains(course.CategoryId))
        {
            score += CategoryWeight;
            reasons.Add($"Related to the {course.Category} courses you have taken");
        }

        if (course.SubcategoryId.HasValue && interestSubcategories.Contains(course.SubcategoryId.Value))
        {
            score += SubcategoryWeight;
            reasons.Add("Continues a learning pathway you are following");
        }

        if (pathwayCourseIds.Contains(course.Id))
        {
            score += PathwayWeight;
            reasons.Add("Unlocks after a course you have completed");
        }

        if (course.AverageRating > 0)
        {
            score += Math.Min(course.AverageRating, 5) * RatingWeight;
            if (course.AverageRating >= 4)
            {
                reasons.Add($"Highly rated ({course.AverageRating:0.0} / 5)");
            }
        }

        if (course.EnrollmentCount > 0)
        {
            score += Math.Min(course.EnrollmentCount, PopularityCeiling) * PopularityWeight;
            if (course.EnrollmentCount >= 50)
            {
                reasons.Add($"Popular with {course.EnrollmentCount} learners");
            }
        }

        if (reasons.Count == 0)
        {
            reasons.Add("Recommended for you");
        }

        return new ScoredCandidate(course, score, reasons);
    }

    private static RecommendedCourseResponse ToResponse(CourseDiscoveryResponse course, double score, IReadOnlyList<string> reasons) =>
        new(
            course.Id,
            course.Title,
            course.Slug,
            course.ShortDescription,
            course.ThumbnailUrl,
            course.DepartmentId,
            course.Department,
            course.DepartmentSlug,
            course.CategoryId,
            course.Category,
            course.CategorySlug,
            course.SubcategoryId,
            course.Subcategory,
            course.SubcategorySlug,
            course.Difficulty,
            course.Language,
            course.DurationMinutes,
            course.Price,
            course.DiscountPrice,
            course.CertificateAvailable,
            course.InstructorName,
            course.EnrollmentCount,
            course.AverageRating,
            course.ReviewCount,
            course.CreatedAtUtc,
            course.PublishedAtUtc,
            score,
            reasons);

    private readonly Expression<Func<Course, CourseDiscoveryResponse>> _discoveryProjection =
        course => new CourseDiscoveryResponse(
            course.Id,
            course.Title,
            course.Slug,
            course.ShortDescription,
            course.ThumbnailUrl,
            course.DepartmentId,
            course.Department.Name,
            course.Department.Slug,
            course.CategoryId,
            course.Category.Name,
            course.Category.Slug,
            course.SubcategoryId,
            course.Subcategory != null ? course.Subcategory.Name : null,
            course.Subcategory != null ? course.Subcategory.Slug : null,
            course.Difficulty.ToString(),
            course.Language,
            course.DurationMinutes,
            course.Price,
            course.DiscountPrice,
            course.CertificateAvailable,
            course.Instructor != null ? course.Instructor.FirstName + " " + course.Instructor.LastName : null,
            dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id),
            dbContext.CourseReviews.Where(review => review.CourseId == course.Id)
                .Average(review => (double?)review.Rating) ?? 0,
            dbContext.CourseReviews.Count(review => review.CourseId == course.Id),
            course.CreatedAtUtc,
            course.PublishedAtUtc);

    private sealed record ScoredCandidate(CourseDiscoveryResponse Course, double Score, IReadOnlyList<string> Reasons);
}