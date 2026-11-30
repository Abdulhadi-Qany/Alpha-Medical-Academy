using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/learning/courses/{courseId:guid}/results")]
[Authorize]
public sealed class StudentResultsController(
    ApplicationDbContext dbContext,
    IGradeCalculationService gradeService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetResults(Guid courseId, CancellationToken cancellationToken)
    {
        if (!TryGetStudentId(out var studentId)) return Unauthorized();
        if (!await HasAccessAsync(studentId, courseId, cancellationToken)) return NotFound();

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        var row = snapshot.Students.FirstOrDefault(s => s.StudentUserId == studentId);
        if (row is null) return NotFound();

        var config = snapshot.Config;

        // Feedback for assignments and manual assessments.
        var assignmentFeedback = await dbContext.AssignmentSubmissions.AsNoTracking()
            .Where(s => s.StudentUserId == studentId && s.Feedback != null
                && dbContext.CourseAssignments.Any(a => a.Id == s.AssignmentId && a.CourseId == courseId))
            .OrderByDescending(s => s.SubmittedAtUtc)
            .Select(s => new { s.AssignmentId, s.Feedback })
            .ToListAsync(cancellationToken);
        var manualFeedback = await dbContext.ManualAssessmentScores.AsNoTracking()
            .Where(s => s.StudentUserId == studentId && s.Feedback != null
                && dbContext.ManualAssessments.Any(a => a.Id == s.ManualAssessmentId && a.CourseId == courseId))
            .Select(s => new { s.ManualAssessmentId, s.Feedback })
            .ToListAsync(cancellationToken);

        var grade = await dbContext.StudentCourseGrades.AsNoTracking()
            .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == studentId, cancellationToken);

        var assessments = row.Assessments.Select(a =>
        {
            string? feedback = null;
            if (a.SourceType == "Assignment")
                feedback = assignmentFeedback.FirstOrDefault(f => f.AssignmentId == a.SourceId)?.Feedback;
            else if (a.SourceType == "Manual")
                feedback = manualFeedback.FirstOrDefault(f => f.ManualAssessmentId == a.SourceId)?.Feedback;
            return new
            {
                a.CategoryId,
                a.SourceType,
                a.SourceId,
                a.Title,
                a.MaxMarks,
                a.ObtainedMarks,
                a.Percentage,
                a.IsMissing,
                a.IsExempt,
                a.IsLate,
                a.IsRetake,
                Feedback = feedback
            };
        }).ToList();

        var finalPercentage = row.FinalPercentage;
        if (grade is not null && grade.IsManuallyAdjusted)
            finalPercentage = Math.Clamp(finalPercentage + grade.ManualAdjustmentPercent, 0, 100);

        Response.Headers.CacheControl = "no-store";
        return Ok(new
        {
            courseId,
            finalPercentage,
            letterGrade = grade?.LetterGrade ?? row.LetterGrade,
            gpaPoints = grade?.GpaPoints ?? row.GpaPoints,
            passed = grade?.Passed ?? row.Passed,
            completionStatus = (grade?.CompletionStatus ?? row.CompletionStatus).ToString(),
            isManuallyAdjusted = grade?.IsManuallyAdjusted ?? row.IsManuallyAdjusted,
            passingScorePercent = config.PassingScorePercent,
            gradeScale = config.GradeScale.ToString(),
            categoryScores = row.CategoryScores,
            categories = snapshot.Categories.Select(c => new { c.Id, c.Name, Type = c.Type.ToString(), c.Weight }),
            assessments,
            computedAtUtc = grade?.ComputedAtUtc
        });
    }

    private async Task<bool> HasAccessAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken) =>
        await dbContext.Enrollments.AsNoTracking().AnyAsync(e => e.StudentUserId == studentId
            && e.CourseId == courseId && e.Course.Status == CourseStatus.Published, cancellationToken);

    private bool TryGetStudentId(out Guid studentId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out studentId);
}