using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/learning/results")]
[Authorize]
public sealed class StudentOverallResultsController(
    ApplicationDbContext dbContext,
    IGradeCalculationService gradeService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();

        var courseIds = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentUserId == studentId
                && enrollment.Course.Status == CourseStatus.Published)
            .Select(enrollment => enrollment.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var courses = await dbContext.Courses.AsNoTracking()
            .Where(course => courseIds.Contains(course.Id))
            .ToDictionaryAsync(course => course.Id, cancellationToken);

        var results = new List<object>();
        foreach (var courseId in courseIds)
        {
            var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
            var row = snapshot.Students.FirstOrDefault(student => student.StudentUserId == studentId);
            if (row is null || !courses.TryGetValue(courseId, out var course))
                continue;

            var grade = await dbContext.StudentCourseGrades.AsNoTracking()
                .FirstOrDefaultAsync(item => item.CourseId == courseId && item.StudentUserId == studentId, cancellationToken);
            var finalPercentage = grade?.IsManuallyAdjusted == true
                ? Math.Clamp(row.FinalPercentage + grade.ManualAdjustmentPercent, 0, 100)
                : row.FinalPercentage;

            results.Add(new
            {
                courseId,
                courseTitle = course.Title,
                courseSlug = course.Slug,
                finalPercentage,
                letterGrade = grade?.LetterGrade ?? row.LetterGrade,
                gpaPoints = grade?.GpaPoints ?? row.GpaPoints,
                passed = grade?.Passed ?? row.Passed,
                completionStatus = (grade?.CompletionStatus ?? row.CompletionStatus).ToString(),
                isManuallyAdjusted = grade?.IsManuallyAdjusted ?? row.IsManuallyAdjusted,
                passingScorePercent = snapshot.Config.PassingScorePercent,
                categoryScores = row.CategoryScores,
                categories = snapshot.Categories.Select(category => new
                {
                    id = category.Id,
                    name = category.Name,
                    type = category.Type.ToString(),
                    category.Weight
                }),
                assessments = row.Assessments
            });
        }

        Response.Headers.CacheControl = "no-store";
        return Ok(results);
    }

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);
}
