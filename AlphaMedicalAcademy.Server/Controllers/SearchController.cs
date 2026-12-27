using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/search")]
[Authorize]
public sealed class SearchController(ApplicationDbContext dbContext, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string q,
        [FromQuery] int limit = 8,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            return Ok(new SearchResponse(Array.Empty<SearchResultItem>()));

        if (q.Length > 120)
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Search query cannot exceed 120 characters."
            });

        if (limit < 1 || limit > 50)
            limit = 8;

        var term = q.Trim();
        var terms = term.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // Get student's enrolled course IDs
        var enrolledCourseIds = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.StudentUserId == studentId && e.Status == EnrollmentStatus.Active)
            .Select(e => e.CourseId)
            .ToListAsync(cancellationToken);

        var enrolledCourseIdSet = new HashSet<Guid>(enrolledCourseIds);

        var results = new List<SearchResultItem>();

        // 1. Search enrolled courses
        var courseResults = await SearchCoursesAsync(term, terms, enrolledCourseIdSet, limit, cancellationToken);
        results.AddRange(courseResults);

        if (results.Count >= limit)
        {
            return Ok(new SearchResponse(results.Take(limit).ToList()));
        }

        // 2. Search lessons in enrolled courses
        var lessonResults = await SearchLessonsAsync(term, terms, enrolledCourseIdSet, limit - results.Count, cancellationToken);
        results.AddRange(lessonResults);

        if (results.Count >= limit)
        {
            return Ok(new SearchResponse(results.Take(limit).ToList()));
        }

        // 3. Search course announcements in enrolled courses
        var announcementResults = await SearchAnnouncementsAsync(term, terms, enrolledCourseIdSet, limit - results.Count, cancellationToken);
        results.AddRange(announcementResults);

        if (results.Count >= limit)
        {
            return Ok(new SearchResponse(results.Take(limit).ToList()));
        }

        // 4. Search learning resources in enrolled courses
        var resourceResults = await SearchResourcesAsync(term, terms, enrolledCourseIdSet, limit - results.Count, cancellationToken);
        results.AddRange(resourceResults);

        if (results.Count >= limit)
        {
            return Ok(new SearchResponse(results.Take(limit).ToList()));
        }

        // 5. Search instructors for enrolled courses
        var instructorResults = await SearchInstructorsAsync(term, terms, enrolledCourseIdSet, limit - results.Count, cancellationToken);
        results.AddRange(instructorResults);

        return Ok(new SearchResponse(results.Take(limit).ToList()));
    }

    private async Task<List<SearchResultItem>> SearchCoursesAsync(
        string term, string[] terms, HashSet<Guid> enrolledCourseIds, int limit, CancellationToken cancellationToken)
    {
        var query = dbContext.Courses.AsNoTracking()
            .Where(c => c.Status == CourseStatus.Published && enrolledCourseIds.Contains(c.Id));

        var searchPredicate = BuildSearchPredicate<Course>(terms, c => c.Title, c => c.ShortDescription, c => c.FullDescription,
            c => c.Keywords!, c => c.Department.Name, c => c.Category.Name,
            c => c.Subcategory != null ? c.Subcategory.Name : null,
            c => c.Instructor != null ? c.Instructor.FirstName + " " + c.Instructor.LastName : null);

        query = query.Where(searchPredicate);

        return await query
            .OrderByDescending(c => c.PublishedAtUtc)
            .Take(limit)
            .Select(c => new SearchResultItem(
                c.Id,
                c.Title,
                "Course",
                c.Slug,
                c.ThumbnailUrl,
                $"/student/courses/{c.Id}"))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<SearchResultItem>> SearchLessonsAsync(
        string term, string[] terms, HashSet<Guid> enrolledCourseIds, int limit, CancellationToken cancellationToken)
    {
        var query = dbContext.CourseLessons.AsNoTracking()
            .Where(l => l.Section.Course.Status == CourseStatus.Published && enrolledCourseIds.Contains(l.Section.CourseId));

        var searchPredicate = BuildSearchPredicate<CourseLesson>(terms, l => l.Title, l => l.Description);
        query = query.Where(searchPredicate);

        return await query
            .Include(l => l.Section).ThenInclude(s => s.Course)
            .OrderByDescending(l => l.Section.Course.PublishedAtUtc)
            .Take(limit)
            .Select(l => new SearchResultItem(
                l.Id,
                l.Title,
                "Lesson",
                l.Id.ToString(),
                l.Section.Course.ThumbnailUrl,
                $"/student/courses/{l.Section.CourseId}/learn/{l.Id}"))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<SearchResultItem>> SearchAnnouncementsAsync(
        string term, string[] terms, HashSet<Guid> enrolledCourseIds, int limit, CancellationToken cancellationToken)
    {
        var query = dbContext.Announcements.AsNoTracking()
            .Where(a => a.Course.Status == CourseStatus.Published && enrolledCourseIds.Contains(a.CourseId));

        var searchPredicate = BuildSearchPredicate<Announcement>(terms, a => a.Title, a => a.Content);
        query = query.Where(searchPredicate);

        return await query
            .Include(a => a.Course)
            .OrderByDescending(a => a.PublishedAtUtc)
            .Take(limit)
            .Select(a => new SearchResultItem(
                a.Id,
                a.Title,
                "Announcement",
                a.Id.ToString(),
                a.Course.ThumbnailUrl,
                $"/student/courses/{a.CourseId}/announcements/{a.Id}"))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<SearchResultItem>> SearchResourcesAsync(
        string term, string[] terms, HashSet<Guid> enrolledCourseIds, int limit, CancellationToken cancellationToken)
    {
        var query = dbContext.EducationalResources.AsNoTracking()
            .Where(r => r.Lesson.Section.Course.Status == CourseStatus.Published && enrolledCourseIds.Contains(r.Lesson.Section.CourseId));

        var searchPredicate = BuildSearchPredicate<EducationalResource>(terms, r => r.Title, r => r.Description!);
        query = query.Where(searchPredicate);

        return await query
            .Include(r => r.Lesson).ThenInclude(l => l.Section).ThenInclude(s => s.Course)
            .OrderByDescending(r => r.Lesson.Section.Course.PublishedAtUtc)
            .Take(limit)
            .Select(r => new SearchResultItem(
                r.Id,
                r.Title,
                "Resource",
                r.Id.ToString(),
                r.Lesson.Section.Course.ThumbnailUrl,
                $"/student/courses/{r.Lesson.Section.CourseId}/resources/{r.Id}"))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<SearchResultItem>> SearchInstructorsAsync(
        string term, string[] terms, HashSet<Guid> enrolledCourseIds, int limit, CancellationToken cancellationToken)
    {
        // Find instructors who teach enrolled courses
        var instructorIds = await dbContext.Courses.AsNoTracking()
            .Where(c => c.Status == CourseStatus.Published && enrolledCourseIds.Contains(c.Id))
            .Select(c => c.InstructorUserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (instructorIds.Count == 0) return new List<SearchResultItem>();

        var query = dbContext.Users.AsNoTracking()
            .Where(u => instructorIds.Contains(u.Id));

        var searchPredicate = BuildSearchPredicate<ApplicationUser>(terms,
            u => u.FirstName + " " + u.LastName,
            u => u.Email,
            u => u.Biography!);
        query = query.Where(searchPredicate);

        return await query
            .Take(limit)
            .Select(u => new SearchResultItem(
                u.Id,
                u.FirstName + " " + u.LastName,
                "Instructor",
                u.Id.ToString(),
                u.ProfileImageUrl,
                $"/instructors/{u.Id}"))
            .ToListAsync(cancellationToken);
    }

    private static System.Linq.Expressions.Expression<Func<T, bool>> BuildSearchPredicate<T>(
        string[] terms, params System.Linq.Expressions.Expression<Func<T, string>>[] stringSelectors)
    {
        var parameter = System.Linq.Expressions.Expression.Parameter(typeof(T), "e");
        System.Linq.Expressions.Expression? combined = null;
        var toLowerMethod = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;
        var containsMethod = typeof(string).GetMethod(nameof(string.Contains), new[] { typeof(string) })!;
        var emptyString = System.Linq.Expressions.Expression.Constant(string.Empty);

        foreach (var term in terms)
        {
            var termConstant = System.Linq.Expressions.Expression.Constant(term.ToLowerInvariant());
            System.Linq.Expressions.Expression? termPredicate = null;

            foreach (var selector in stringSelectors)
            {
                // Inline the selector body instead of using Expression.Invoke so EF Core can translate the predicate to SQL.
                var propertyAccess = new ParameterReplacer(selector.Parameters[0], parameter).Visit(selector.Body)!;
                var nonNullValue = System.Linq.Expressions.Expression.Coalesce(propertyAccess, emptyString);
                var toLower = System.Linq.Expressions.Expression.Call(nonNullValue, toLowerMethod);
                var contains = System.Linq.Expressions.Expression.Call(toLower, containsMethod, termConstant);
                termPredicate = termPredicate == null ? contains : System.Linq.Expressions.Expression.OrElse(termPredicate, contains);
            }

            if (termPredicate != null)
                combined = combined == null ? termPredicate : System.Linq.Expressions.Expression.AndAlso(combined, termPredicate);
        }

        return System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(combined ?? System.Linq.Expressions.Expression.Constant(true), parameter);
    }

    private sealed class ParameterReplacer(System.Linq.Expressions.ParameterExpression oldParameter, System.Linq.Expressions.Expression newParameter)
        : System.Linq.Expressions.ExpressionVisitor
    {
        protected override System.Linq.Expressions.Expression VisitParameter(System.Linq.Expressions.ParameterExpression node)
            => node == oldParameter ? newParameter : base.VisitParameter(node);
    }
}

public sealed record SearchResultItem(
    Guid Id,
    string Title,
    string Category,
    string Slug,
    string? ImageUrl,
    string Link);

public sealed record SearchResponse(IReadOnlyList<SearchResultItem> Items);