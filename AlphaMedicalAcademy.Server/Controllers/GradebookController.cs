using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/gradebook")]
[Authorize(Policy = PermissionCatalog.CoursesManage)]
public sealed class GradebookController(
    ApplicationDbContext dbContext,
    IGradeCalculationService gradeService,
    INotificationService? notifications = null) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetGradebook(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Ok(ToResponse(snapshot, canManage: true));
    }

    [HttpGet("config")]
    public async Task<IActionResult> GetConfig(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();
        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        return Ok(snapshot.Config);
    }

    [HttpPut("config")]
    public async Task<IActionResult> UpdateConfig(Guid courseId, [FromBody] ConfigRequest request, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        var config = await dbContext.CourseGradingConfigs.FirstOrDefaultAsync(c => c.CourseId == courseId, cancellationToken);
        if (config is null)
        {
            config = new CourseGradingConfig { Id = Guid.NewGuid(), CourseId = courseId };
            dbContext.CourseGradingConfigs.Add(config);
        }
        config.PassingScorePercent = request.PassingScorePercent;
        config.GradeScale = request.GradeScale;
        config.LatePenaltyPercent = request.LatePenaltyPercent;
        config.MissingCountsAsZero = request.MissingCountsAsZero;
        config.AllowExemptions = request.AllowExemptions;
        config.AllowRetakes = request.AllowRetakes;
        config.RetakeUsesBest = request.RetakeUsesBest;
        config.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(config);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(Guid courseId, [FromBody] CategoryRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var category = new GradeCategory
        {
            Id = Guid.NewGuid(), CourseId = courseId, Name = request.Name.Trim(), Type = request.Type,
            Weight = request.Weight, Position = request.Position, IsActive = request.IsActive
        };
        dbContext.GradeCategories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetGradebook), new { courseId }, category);
    }

    [HttpPut("categories/{categoryId:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid courseId, Guid categoryId, [FromBody] CategoryRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var category = await dbContext.GradeCategories.FirstOrDefaultAsync(c => c.Id == categoryId && c.CourseId == courseId, cancellationToken);
        if (category is null) return NotFound();
        category.Name = request.Name.Trim();
        category.Type = request.Type;
        category.Weight = request.Weight;
        category.Position = request.Position;
        category.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(category);
    }

    [HttpDelete("categories/{categoryId:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid courseId, Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var category = await dbContext.GradeCategories.FirstOrDefaultAsync(c => c.Id == categoryId && c.CourseId == courseId, cancellationToken);
        if (category is null) return NotFound();
        dbContext.GradeCategories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("manual-assessments")]
    public async Task<IActionResult> CreateManualAssessment(Guid courseId, [FromBody] ManualAssessmentRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var category = await dbContext.GradeCategories.AnyAsync(c => c.Id == request.CategoryId && c.CourseId == courseId, cancellationToken);
        if (!category) return BadRequest(new ProblemDetails { Status = 400, Title = "Category not found for this course." });
        var assessment = new ManualAssessment
        {
            Id = Guid.NewGuid(), CourseId = courseId, CategoryId = request.CategoryId,
            Title = request.Title.Trim(), MaxMarks = request.MaxMarks, Position = request.Position
        };
        dbContext.ManualAssessments.Add(assessment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetGradebook), new { courseId }, assessment);
    }

    [HttpPut("manual-assessments/{assessmentId:guid}")]
    public async Task<IActionResult> UpdateManualAssessment(Guid courseId, Guid assessmentId, [FromBody] ManualAssessmentRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var assessment = await dbContext.ManualAssessments.FirstOrDefaultAsync(a => a.Id == assessmentId && a.CourseId == courseId, cancellationToken);
        if (assessment is null) return NotFound();
        assessment.Title = request.Title.Trim();
        assessment.MaxMarks = request.MaxMarks;
        assessment.Position = request.Position;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(assessment);
    }

    [HttpDelete("manual-assessments/{assessmentId:guid}")]
    public async Task<IActionResult> DeleteManualAssessment(Guid courseId, Guid assessmentId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var assessment = await dbContext.ManualAssessments.FirstOrDefaultAsync(a => a.Id == assessmentId && a.CourseId == courseId, cancellationToken);
        if (assessment is null) return NotFound();
        dbContext.ManualAssessments.Remove(assessment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("manual-assessments/{assessmentId:guid}/scores/{studentId:guid}")]
    public async Task<IActionResult> UpsertScore(Guid courseId, Guid assessmentId, Guid studentId, [FromBody] ScoreRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var assessment = await dbContext.ManualAssessments.FirstOrDefaultAsync(a => a.Id == assessmentId && a.CourseId == courseId, cancellationToken);
        if (assessment is null) return NotFound();

        var score = await dbContext.ManualAssessmentScores
            .FirstOrDefaultAsync(s => s.ManualAssessmentId == assessmentId && s.StudentUserId == studentId, cancellationToken);
        if (score is null)
        {
            score = new ManualAssessmentScore { Id = Guid.NewGuid(), ManualAssessmentId = assessmentId, StudentUserId = studentId };
            dbContext.ManualAssessmentScores.Add(score);
        }
        score.ObtainedMarks = request.ObtainedMarks;
        score.IsExempt = request.IsExempt;
        score.Feedback = request.Feedback;
        score.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var course = await dbContext.Courses.AsNoTracking().Select(c => c.Title).FirstOrDefaultAsync(cancellationToken);
        if (notifications is not null)
        {
            await notifications.NotifyAsync(studentId, NotificationCategory.Grading,
                $"New grade: {assessment.Title}",
                $"Your score for {assessment.Title} in {course ?? "your course"} has been posted.",
                link: $"/student/results", type: "Grading", dedupeKey: $"grade:{assessmentId}:{studentId}",
                channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
        }
        return Ok(score);
    }

    [HttpPost("grades/{studentId:guid}/adjust")]
    public async Task<IActionResult> AdjustGrade(Guid courseId, Guid studentId, [FromBody] AdjustRequest request, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var adminId)) return Unauthorized();

        // Recompute first so the base is current.
        var computed = await gradeService.ComputeAndPersistAsync(courseId, studentId, cancellationToken);
        var oldPercentage = computed.FinalPercentage;
        var newPercentage = Math.Clamp(oldPercentage + request.AdjustmentPercent, 0, 100);

        computed.ManualAdjustmentPercent = request.AdjustmentPercent;
        computed.IsManuallyAdjusted = request.AdjustmentPercent != 0;
        computed.AdjustmentReason = request.Reason;
        computed.FinalPercentage = newPercentage;
        computed.LetterGrade = GradeCalculationService.LetterFor(newPercentage);
        computed.GpaPoints = GradeCalculationService.GpaFor(newPercentage);
        var config = await dbContext.CourseGradingConfigs.AsNoTracking().FirstAsync(c => c.CourseId == courseId, cancellationToken);
        computed.Passed = newPercentage >= config.PassingScorePercent;
        computed.UpdatedAtUtc = DateTimeOffset.UtcNow;

        dbContext.GradeAdjustmentAudits.Add(new GradeAdjustmentAudit
        {
            Id = Guid.NewGuid(),
            StudentCourseGradeId = computed.Id,
            AdjustedByUserId = adminId,
            OldPercentage = oldPercentage,
            NewPercentage = newPercentage,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Manual adjustment" : request.Reason.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        var courseTitle = await dbContext.Courses.AsNoTracking().Where(c => c.Id == courseId).Select(c => c.Title).FirstOrDefaultAsync(cancellationToken);
        if (notifications is not null)
        {
            await notifications.NotifyAsync(studentId, NotificationCategory.Result,
                "Your course result was updated",
                $"Your result in {courseTitle ?? "your course"} is now {newPercentage:0.#}% ({computed.LetterGrade}).",
                link: "/student/results", type: "Result", dedupeKey: $"result:{computed.Id}",
                channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
        }
        return Ok(new { computed.Id, computed.FinalPercentage, computed.LetterGrade, computed.Passed, computed.IsManuallyAdjusted });
    }

    [HttpGet("grades/{studentId:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var grade = await dbContext.StudentCourseGrades.AsNoTracking()
            .Include(g => g.AuditHistory)
            .FirstOrDefaultAsync(g => g.CourseId == courseId && g.StudentUserId == studentId, cancellationToken);
        if (grade is null) return Ok(Array.Empty<object>());
        var items = grade.AuditHistory
            .OrderBy(a => a.CreatedAtUtc)
            .Select(a => new { a.Id, a.OldPercentage, a.NewPercentage, a.Reason, a.CreatedAtUtc, a.AdjustedByUserId })
            .ToList();
        return Ok(items);
    }

    [HttpPost("grades/recalculate")]
    public async Task<IActionResult> Recalculate(Guid courseId, CancellationToken cancellationToken)
    {
        if (!await CanManageAsync(courseId, cancellationToken)) return Forbid();
        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        foreach (var student in snapshot.Students)
            await gradeService.ComputeAndPersistAsync(courseId, student.StudentUserId, cancellationToken);
        return Ok(new { recalculated = snapshot.Students.Count });
    }

    [HttpGet("report")]
    public async Task<IActionResult> Report(Guid courseId, [FromQuery] string format = "csv", CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound();
        if (!CanManageCourse(course)) return Forbid();

        var snapshot = await gradeService.BuildGradebookAsync(courseId, cancellationToken);
        if (format != "csv")
            return Ok(ToResponse(snapshot, canManage: true));

        var sb = new StringBuilder();
        sb.AppendLine("Student,Email,FinalPercentage,LetterGrade,GpaPoints,Passed,CompletionStatus,ManuallyAdjusted");
        foreach (var row in snapshot.Students)
        {
            sb.AppendLine(string.Join(",",
                Csv(row.FirstName + " " + row.LastName),
                Csv(row.Email),
                row.FinalPercentage,
                row.LetterGrade ?? "",
                row.GpaPoints?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                row.Passed ? "Yes" : "No",
                row.CompletionStatus.ToString(),
                row.IsManuallyAdjusted ? "Yes" : "No"));
        }
        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var fileName = $"gradebook-{courseId:N}.csv";
        return File(bytes, "text/csv", fileName);
    }

    private async Task<bool> CanManageAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var course = await dbContext.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        return course is not null && CanManageCourse(course);
    }

    private bool CanManageCourse(Course course)
    {
        if (User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)) return true;
        if (course.InstructorUserId is not Guid instructorId) return false;
        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId) && instructorId == userId;
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    private static object ToResponse(GradebookSnapshot snapshot, bool canManage) => new
    {
        canManage,
        config = snapshot.Config,
        categories = snapshot.Categories,
        manualAssessments = snapshot.ManualAssessments,
        courseAverage = snapshot.CourseAverage,
        categoryAverages = snapshot.CategoryAverages,
        missingCount = snapshot.MissingCount,
        pendingCount = snapshot.PendingCount,
        students = snapshot.Students.Select(s => new
        {
            s.StudentUserId,
            s.FirstName,
            s.LastName,
            s.Email,
            s.FinalPercentage,
            s.LetterGrade,
            s.GpaPoints,
            s.Passed,
            completionStatus = s.CompletionStatus.ToString(),
            s.IsManuallyAdjusted,
            s.ManualAdjustmentPercent,
            categoryScores = s.CategoryScores,
            assessments = s.Assessments
        })
    };

    public sealed record ConfigRequest(
        [Range(0, 100)] int PassingScorePercent,
        GradeScale GradeScale,
        [Range(0, 100)] decimal LatePenaltyPercent,
        bool MissingCountsAsZero,
        bool AllowExemptions,
        bool AllowRetakes,
        bool RetakeUsesBest);

    public sealed record CategoryRequest(
        [Required, StringLength(120, MinimumLength = 1)] string Name,
        GradeCategoryType Type,
        [Range(0, 100)] decimal Weight,
        int Position,
        bool IsActive = true);

    public sealed record ManualAssessmentRequest(
        [Required, StringLength(180, MinimumLength = 1)] string Title,
        Guid CategoryId,
        [Range(0.01, 10000)] decimal MaxMarks,
        int Position);

    public sealed record ScoreRequest(decimal? ObtainedMarks, bool IsExempt, [StringLength(2000)] string? Feedback);

    public sealed record AdjustRequest([Range(-100, 100)] decimal AdjustmentPercent, [StringLength(1000)] string? Reason);
}