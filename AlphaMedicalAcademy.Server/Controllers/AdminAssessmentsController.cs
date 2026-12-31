using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/catalog/lessons/{lessonId:guid}/assessment")]
[Authorize(Policy = PermissionCatalog.CoursesManage)]
public sealed class AdminAssessmentsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAssessment(Guid lessonId, CancellationToken cancellationToken)
    {
        var lesson = await FindManageableLessonAsync(lessonId, cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();

        var assessment = await dbContext.LessonAssessments.AsNoTracking()
            .Where(item => item.LessonId == lessonId)
            .Select(item => new AssessmentResponse(item.Id, item.Title, item.PassingScorePercent,
                item.Questions.OrderBy(question => question.Position)
                    .Select(question => new QuestionResponse(question.Id, question.Prompt,
                        question.Options.OrderBy(option => option.Position)
                            .Select(option => new OptionResponse(option.Id, option.Text, option.IsCorrect)).ToArray())).ToArray()))
            .SingleOrDefaultAsync(cancellationToken);
        return assessment is null ? NoContent() : Ok(assessment);
    }

    [HttpPut]
    public async Task<IActionResult> SaveAssessment(Guid lessonId, AssessmentRequest request, CancellationToken cancellationToken)
    {
        var lesson = await FindManageableLessonAsync(lessonId, cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        if (lesson.Section.Course.IsEditLocked || lesson.Section.Course.Status is CourseStatus.Published or CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Assessments can only be changed while a course is a draft or has been returned for revision." });
        if (!IsValid(request, out var validationError))
            return BadRequest(new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = validationError });

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var assessment = await dbContext.LessonAssessments.Include(item => item.Questions)
            .SingleOrDefaultAsync(item => item.LessonId == lessonId, cancellationToken);
        if (assessment is not null)
        {
            if (await dbContext.AssessmentAttempts.AnyAsync(attempt => attempt.AssessmentId == assessment.Id, cancellationToken))
                return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This assessment cannot be changed after a student has submitted an attempt." });

            dbContext.AssessmentQuestions.RemoveRange(assessment.Questions);
            assessment.Title = request.Title.Trim();
            assessment.PassingScorePercent = request.PassingScorePercent;
            assessment.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        else
        {
            assessment = new LessonAssessment
            {
                Id = Guid.NewGuid(),
                LessonId = lessonId,
                Title = request.Title.Trim(),
                PassingScorePercent = request.PassingScorePercent
            };
            dbContext.LessonAssessments.Add(assessment);
        }

        for (var questionIndex = 0; questionIndex < request.Questions.Count; questionIndex++)
        {
            var questionRequest = request.Questions[questionIndex];
            var question = new AssessmentQuestion
            {
                Id = Guid.NewGuid(),
                AssessmentId = assessment.Id,
                Prompt = questionRequest.Prompt.Trim(),
                Position = questionIndex
            };
            question.Options = questionRequest.Options.Select((option, optionIndex) => new AssessmentOption
            {
                Id = Guid.NewGuid(),
                QuestionId = question.Id,
                Text = option.Text.Trim(),
                IsCorrect = option.IsCorrect,
                Position = optionIndex
            }).ToArray();
            dbContext.AssessmentQuestions.Add(question);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteAssessment(Guid lessonId, CancellationToken cancellationToken)
    {
        var lesson = await FindManageableLessonAsync(lessonId, cancellationToken);
        if (lesson is null) return NotFound();
        if (!CanManageCourse(lesson.Section.Course)) return Forbid();
        if (lesson.Section.Course.IsEditLocked || lesson.Section.Course.Status is CourseStatus.Published or CourseStatus.Archived)
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "Assessments can only be changed while a course is a draft or has been returned for revision." });

        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var assessment = await dbContext.LessonAssessments.SingleOrDefaultAsync(item => item.LessonId == lessonId, cancellationToken);
        if (assessment is null) return NotFound();
        if (await dbContext.AssessmentAttempts.AnyAsync(attempt => attempt.AssessmentId == assessment.Id, cancellationToken))
            return Conflict(new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = "This assessment cannot be deleted after a student has submitted an attempt." });

        dbContext.LessonAssessments.Remove(assessment);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private Task<CourseLesson?> FindManageableLessonAsync(Guid lessonId, CancellationToken cancellationToken) =>
        dbContext.CourseLessons.Include(lesson => lesson.Section).ThenInclude(section => section.Course)
            .SingleOrDefaultAsync(lesson => lesson.Id == lessonId, cancellationToken);

    private bool CanManageCourse(Course course) =>
        User.HasClaim(PermissionCatalog.ClaimType, PermissionCatalog.CoursesReview)
        || (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var userId)
            && course.InstructorUserId == userId);

    private static bool IsValid(AssessmentRequest request, out string error)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            error = "Assessment title is required.";
            return false;
        }

        if (request.Questions is null || request.Questions.Count is < 1 or > 30)
        {
            error = "An assessment must contain between 1 and 30 questions.";
            return false;
        }

        foreach (var question in request.Questions)
        {
            if (question is null || string.IsNullOrWhiteSpace(question.Prompt))
            {
                error = "Every question must include a prompt.";
                return false;
            }
            if (question.Options is null || question.Options.Count is < 2 or > 6
                || question.Options.Any(option => option is null || string.IsNullOrWhiteSpace(option.Text)))
            {
                error = "Each question must contain between 2 and 6 non-empty options.";
                return false;
            }
            if (question.Options.Count(option => option.IsCorrect) != 1)
            {
                error = "Each question must have exactly one correct option.";
                return false;
            }
        }

        error = string.Empty;
        return true;
    }

    public sealed record AssessmentRequest(
        [Required, StringLength(180, MinimumLength = 2)] string Title,
        [Range(1, 100)] int PassingScorePercent,
        [Required, MinLength(1), MaxLength(30)] IReadOnlyList<QuestionRequest> Questions);

    public sealed record QuestionRequest(
        [Required, StringLength(1000, MinimumLength = 2)] string Prompt,
        [Required, MinLength(2), MaxLength(6)] IReadOnlyList<OptionRequest> Options);

    public sealed record OptionRequest(
        [Required, StringLength(500, MinimumLength = 1)] string Text,
        bool IsCorrect);

    public sealed record AssessmentResponse(Guid Id, string Title, int PassingScorePercent,
        IReadOnlyCollection<QuestionResponse> Questions);

    public sealed record QuestionResponse(Guid Id, string Prompt, IReadOnlyCollection<OptionResponse> Options);

    public sealed record OptionResponse(Guid Id, string Text, bool IsCorrect);
}
