using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/exams")]
[Authorize]
public sealed class InstructorExamController(
    ApplicationDbContext dbContext,
    INotificationService notifications) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid courseId,
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? sort = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var query = dbContext.Exams.AsNoTracking()
            .Include(e => e.Section)
            .Include(e => e.Lesson)
            .Include(e => e.ExamQuestions)
            .Where(e => e.CourseId == courseId)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.Title.Contains(term) || e.Description.Contains(term));
        }

        query = sort switch
        {
            "title" => query.OrderBy(e => e.Title),
            "oldest" => query.OrderBy(e => e.CreatedAtUtc),
            _ => query.OrderByDescending(e => e.CreatedAtUtc),
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => MapExam(e))
            .ToListAsync(cancellationToken);

        return Ok(new InstructorPagedExamResponse(items, page, pageSize, totalCount));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var exam = await dbContext.Exams.AsNoTracking()
            .Include(e => e.Section)
            .Include(e => e.Lesson)
            .Include(e => e.ExamQuestions)
                .ThenInclude(eq => eq.QuestionBankQuestion)
                    .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(e => e.Id == id && e.CourseId == courseId, cancellationToken);
        if (exam is null) return NotFound();

        var questions = exam.ExamQuestions.OrderBy(eq => eq.Position)
            .Select(eq => new InstructorQuizQuestionResponse(
                eq.Id, eq.Position, eq.Marks, eq.NegativeMarks, eq.QuestionBankQuestionId,
                eq.QuestionBankQuestion.Prompt, InstructorEnumMap.TypeLabel(eq.QuestionBankQuestion.Type),
                InstructorEnumMap.DifficultyLabel(eq.QuestionBankQuestion.Difficulty),
                eq.QuestionBankQuestion.Options.OrderBy(o => o.Position)
                    .Select(o => new QuestionBankOptionResponse(o.Id, o.Position, o.Text, o.IsCorrect, o.Explanation, o.ImageUrl, o.MatchText, o.OrderIndex))
                    .ToList()))
            .ToList();

        return Ok(MapExam(exam) with { Questions = questions });
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid courseId, [FromBody] InstructorExamRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            SectionId = request.SectionId,
            LessonId = request.LessonId,
            Title = request.Title.Trim(),
            Description = request.Description,
            Instructions = request.Instructions,
            PassingScorePercent = request.PassingScorePercent,
            MaximumAttempts = request.MaximumAttempts,
            TimeLimitMinutes = request.TimeLimitMinutes ?? 0,
            RandomizeQuestions = request.RandomizeQuestions,
            RandomizeAnswers = request.RandomizeAnswers,
            AvailableFromUtc = request.AvailableFromUtc ?? DateTimeOffset.UtcNow,
            AvailableUntilUtc = request.AvailableUntilUtc ?? DateTimeOffset.MaxValue,
            ResultVisibility = ParseVisibility(request.ResultVisibility),
            AllowPartialMarks = request.AllowPartialMarks,
            AllowNegativeMarking = request.AllowNegativeMarking,
            NegativeMarkPenaltyPercent = request.NegativeMarkPenaltyPercent,
            RequireAllQuestions = request.RequireAllQuestions,
            ShowCorrectAnswers = request.ShowCorrectAnswers,
            ShowExplanations = request.ShowExplanations,
            CreatedByUserId = userId.Value
        };
        dbContext.Exams.Add(exam);
        await dbContext.SaveChangesAsync(cancellationToken);

        var course = await dbContext.Courses.AsNoTracking().Where(c => c.Id == courseId).Select(c => c.Title).FirstOrDefaultAsync(cancellationToken);
        var studentIds = await dbContext.Enrollments.AsNoTracking()
            .Where(e => e.CourseId == courseId
                && (e.Status == EnrollmentStatus.Active || e.Status == EnrollmentStatus.Completed))
            .Select(e => e.StudentUserId).Distinct().ToListAsync(cancellationToken);
        foreach (var studentId in studentIds)
        {
            await notifications.NotifyAsync(studentId, NotificationCategory.ExamReminder,
                "New exam available",
                $"{exam.Title} is now available in {course ?? "your course"}.",
                link: $"/student/courses/{courseId}", type: "ExamReminder",
                dedupeKey: $"exam:{exam.Id}", channels: [NotificationChannel.InApp],
                cancellationToken: cancellationToken);
        }

        return Ok(new { exam.Id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid courseId, Guid id, [FromBody] InstructorExamRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var exam = await dbContext.Exams.SingleOrDefaultAsync(e => e.Id == id && e.CourseId == courseId, cancellationToken);
        if (exam is null) return NotFound();

        exam.SectionId = request.SectionId;
        exam.LessonId = request.LessonId;
        exam.Title = request.Title.Trim();
        exam.Description = request.Description;
        exam.Instructions = request.Instructions;
        exam.PassingScorePercent = request.PassingScorePercent;
        exam.MaximumAttempts = request.MaximumAttempts;
        exam.TimeLimitMinutes = request.TimeLimitMinutes ?? 0;
        exam.RandomizeQuestions = request.RandomizeQuestions;
        exam.RandomizeAnswers = request.RandomizeAnswers;
        exam.AvailableFromUtc = request.AvailableFromUtc ?? exam.AvailableFromUtc;
        exam.AvailableUntilUtc = request.AvailableUntilUtc ?? exam.AvailableUntilUtc;
        exam.ResultVisibility = ParseVisibility(request.ResultVisibility);
        exam.AllowPartialMarks = request.AllowPartialMarks;
        exam.AllowNegativeMarking = request.AllowNegativeMarking;
        exam.NegativeMarkPenaltyPercent = request.NegativeMarkPenaltyPercent;
        exam.RequireAllQuestions = request.RequireAllQuestions;
        exam.ShowCorrectAnswers = request.ShowCorrectAnswers;
        exam.ShowExplanations = request.ShowExplanations;
        exam.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var exam = await dbContext.Exams.SingleOrDefaultAsync(e => e.Id == id && e.CourseId == courseId, cancellationToken);
        if (exam is null) return NotFound();
        dbContext.Exams.Remove(exam);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/questions")]
    public async Task<IActionResult> AddQuestion(Guid courseId, Guid id, [FromBody] InstructorQuizQuestionRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var exam = await dbContext.Exams.Include(e => e.ExamQuestions)
            .SingleOrDefaultAsync(e => e.Id == id && e.CourseId == courseId, cancellationToken);
        if (exam is null) return NotFound();

        var question = await dbContext.QuestionBankQuestions.AsNoTracking()
            .SingleOrDefaultAsync(q => q.Id == request.QuestionBankQuestionId && q.IsActive && q.IsApproved, cancellationToken);
        if (question is null)
            return NotFound(new ProblemDetails { Status = 404, Title = "Question not found or not approved." });

        if (exam.ExamQuestions.Any(eq => eq.QuestionBankQuestionId == request.QuestionBankQuestionId))
            return Conflict(new ProblemDetails { Status = 409, Title = "Question already added to this exam." });

        var maxPosition = exam.ExamQuestions.Any() ? exam.ExamQuestions.Max(eq => eq.Position) : 0;
        var examQuestion = new ExamQuestion
        {
            Id = Guid.NewGuid(),
            ExamId = id,
            QuestionBankQuestionId = request.QuestionBankQuestionId,
            Position = request.Position > 0 ? request.Position : maxPosition + 1,
            Marks = request.Marks > 0 ? request.Marks.Value : question.Marks,
            NegativeMarks = request.NegativeMarks ?? question.NegativeMarks
        };
        dbContext.ExamQuestions.Add(examQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { examQuestion.Id });
    }

    [HttpDelete("{id:guid}/questions/{questionId:guid}")]
    public async Task<IActionResult> RemoveQuestion(Guid courseId, Guid id, Guid questionId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var examQuestion = await dbContext.ExamQuestions
            .SingleOrDefaultAsync(eq => eq.Id == questionId && eq.ExamId == id, cancellationToken);
        if (examQuestion is null) return NotFound();
        dbContext.ExamQuestions.Remove(examQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}/reorder")]
    public async Task<IActionResult> ReorderQuestion(Guid courseId, Guid id, Guid questionId, [FromBody] int newPosition, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var examQuestions = await dbContext.ExamQuestions.Where(eq => eq.ExamId == id).OrderBy(eq => eq.Position).ToListAsync(cancellationToken);
        var question = examQuestions.FirstOrDefault(eq => eq.Id == questionId);
        if (question is null) return NotFound();

        newPosition = Math.Clamp(newPosition, 1, examQuestions.Count);
        var oldPosition = question.Position;
        question.Position = newPosition;
        if (oldPosition < newPosition)
        {
            foreach (var eq in examQuestions.Where(e => e.Position > oldPosition && e.Position <= newPosition && e.Id != question.Id)) eq.Position--;
        }
        else if (oldPosition > newPosition)
        {
            foreach (var eq in examQuestions.Where(e => e.Position >= newPosition && e.Position < oldPosition && e.Id != question.Id)) eq.Position++;
        }
        for (var i = 0; i < examQuestions.Count; i++) examQuestions[i].Position = i + 1;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}/marks")]
    public async Task<IActionResult> UpdateQuestionMarks(Guid courseId, Guid id, Guid questionId, [FromBody] UpdateQuestionMarksRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var examQuestion = await dbContext.ExamQuestions.SingleOrDefaultAsync(eq => eq.Id == questionId && eq.ExamId == id, cancellationToken);
        if (examQuestion is null) return NotFound();
        if (request.Marks.HasValue && request.Marks.Value > 0) examQuestion.Marks = request.Marks.Value;
        if (request.NegativeMarks.HasValue) examQuestion.NegativeMarks = request.NegativeMarks;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static ExamResultVisibility ParseVisibility(string? value) => value switch
    {
        "Never" or "Hidden" => ExamResultVisibility.Hidden,
        "AfterSubmission" or "Immediate" => ExamResultVisibility.AfterSubmission,
        "AfterDeadline" => ExamResultVisibility.AfterDeadline,
        "AfterPublication" => ExamResultVisibility.AfterPublication,
        _ => ExamResultVisibility.AfterGrading
    };

    private static InstructorExamResponse MapExam(Exam e) => new(
        e.Id,
        e.Title,
        e.Description,
        e.Instructions,
        e.SectionId,
        e.Section != null ? e.Section.Title : null,
        e.LessonId,
        e.Lesson != null ? e.Lesson.Title : null,
        e.PassingScorePercent,
        e.MaximumAttempts,
        e.TimeLimitMinutes == 0 ? (int?)null : e.TimeLimitMinutes,
        e.RandomizeQuestions,
        e.RandomizeAnswers,
        e.AvailableFromUtc,
        e.AvailableUntilUtc == DateTimeOffset.MaxValue ? (DateTimeOffset?)null : e.AvailableUntilUtc,
        e.ResultVisibility.ToString(),
        "Auto",
        e.AllowPartialMarks,
        e.AllowNegativeMarking,
        e.NegativeMarkPenaltyPercent,
        e.RequireAllQuestions,
        e.ShowCorrectAnswers,
        e.ShowExplanations,
        e.ExamQuestions.Count,
        e.CreatedAtUtc,
        e.UpdatedAtUtc);

    private async Task<bool> CanManageCourseAsync(Guid courseId, Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return false;
        return await dbContext.InstructorCourseAssignments.AnyAsync(
            a => a.InstructorProfileId == profile.Id && a.CourseId == courseId, cancellationToken);
    }

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}

public sealed record InstructorExamRequest(
    string Title,
    string Description,
    string Instructions,
    Guid? SectionId,
    Guid? LessonId,
    int PassingScorePercent,
    int MaximumAttempts,
    int? TimeLimitMinutes,
    bool RandomizeQuestions,
    bool RandomizeAnswers,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableUntilUtc,
    string ResultVisibility,
    string GradingMode,
    bool AllowPartialMarks,
    bool AllowNegativeMarking,
    decimal NegativeMarkPenaltyPercent,
    bool RequireAllQuestions,
    bool ShowCorrectAnswers,
    bool ShowExplanations);

public sealed record InstructorExamResponse(
    Guid Id,
    string Title,
    string Description,
    string Instructions,
    Guid? SectionId,
    string? SectionTitle,
    Guid? LessonId,
    string? LessonTitle,
    int PassingScorePercent,
    int MaximumAttempts,
    int? TimeLimitMinutes,
    bool RandomizeQuestions,
    bool RandomizeAnswers,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableUntilUtc,
    string ResultVisibility,
    string GradingMode,
    bool AllowPartialMarks,
    bool AllowNegativeMarking,
    decimal NegativeMarkPenaltyPercent,
    bool RequireAllQuestions,
    bool ShowCorrectAnswers,
    bool ShowExplanations,
    int QuestionCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc)
{
    public IReadOnlyList<InstructorQuizQuestionResponse> Questions { get; init; } = new List<InstructorQuizQuestionResponse>();
}

public sealed record InstructorPagedExamResponse(
    IReadOnlyCollection<InstructorExamResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);