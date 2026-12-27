using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/exams")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class ExamManagementController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics(CancellationToken cancellationToken)
    {
        var total = await dbContext.Exams.AsNoTracking().CountAsync(cancellationToken);
        var draft = await dbContext.Exams.AsNoTracking().CountAsync(e => e.Status == ExamStatus.Draft, cancellationToken);
        var scheduled = await dbContext.Exams.AsNoTracking().CountAsync(e => e.Status == ExamStatus.Scheduled, cancellationToken);
        var active = await dbContext.Exams.AsNoTracking().CountAsync(e => e.Status == ExamStatus.Active, cancellationToken);
        var completed = await dbContext.Exams.AsNoTracking().CountAsync(e => e.Status == ExamStatus.Completed, cancellationToken);
        var archived = await dbContext.Exams.AsNoTracking().CountAsync(e => e.Status == ExamStatus.Archived, cancellationToken);
        var attempts = await dbContext.ExamAttempts.AsNoTracking().CountAsync(cancellationToken);
        return Ok(new { total, draft, scheduled, active, completed, archived, attempts });
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] Guid? courseId,
        [FromQuery] string? status,
        [FromQuery] string? sort = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.Exams.AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.Section)
            .Include(e => e.Lesson)
            .Include(e => e.CreatedBy)
            .Include(e => e.ExamQuestions)
            .AsQueryable();

        if (courseId.HasValue) query = query.Where(e => e.CourseId == courseId.Value);
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ExamStatus>(status, out var statusValue))
            query = query.Where(e => e.Status == statusValue);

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
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new ExamResponse(
                e.Id,
                e.CourseId,
                e.Course.Title,
                e.SectionId,
                e.Section != null ? e.Section.Title : null,
                e.LessonId,
                e.Lesson != null ? e.Lesson.Title : null,
                e.Title,
                e.Description,
                e.Instructions,
                e.PassingScorePercent,
                e.MaximumAttempts,
                e.TimeLimitMinutes,
                e.RandomizeQuestions,
                e.RandomizeAnswers,
                e.AvailableFromUtc,
                e.AvailableUntilUtc,
                e.ResultVisibility.ToString(),
                e.AllowPartialMarks,
                e.AllowNegativeMarking,
                e.NegativeMarkPenaltyPercent,
                e.RequireAllQuestions,
                e.ShowCorrectAnswers,
                e.ShowExplanations,
                e.EnableProctoring,
                e.ProctoringProvider,
                e.ProctoringConfigJson,
                e.RequireFullScreen,
                e.PreventCopyPaste,
                e.PreventRightClick,
                e.MaxTabSwitches,
                e.Status.ToString(),
                e.ExamQuestions.Count,
                new List<ExamQuestionResponse>(),
                e.CreatedAtUtc,
                e.UpdatedAtUtc,
                e.CreatedBy.FirstName + " " + e.CreatedBy.LastName))
            .ToListAsync(cancellationToken);

        return Ok(new PagedExamResponse(items, page, pageSize, totalCount));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var exam = await dbContext.Exams.AsNoTracking()
            .Include(e => e.Course)
            .Include(e => e.Section)
            .Include(e => e.Lesson)
            .Include(e => e.CreatedBy)
            .Include(e => e.ExamQuestions)
                .ThenInclude(eq => eq.QuestionBankQuestion)
                    .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

        if (exam is null) return NotFound();

        var questions = exam.ExamQuestions
            .OrderBy(eq => eq.Position)
            .Select(eq => new ExamQuestionResponse(
                eq.Id,
                eq.Position,
                eq.Marks,
                eq.NegativeMarks,
                eq.QuestionBankQuestionId,
                eq.QuestionBankQuestion.Prompt,
                eq.QuestionBankQuestion.Type,
                eq.QuestionBankQuestion.Difficulty,
                eq.QuestionBankQuestion.Options
                    .OrderBy(o => o.Position)
                    .Select(o => new QuestionBankOptionResponse(
                        o.Id, o.Position, o.Text, o.IsCorrect, o.Explanation, o.ImageUrl, o.MatchText, o.OrderIndex))
                    .ToList()))
            .ToList();

        return Ok(new ExamResponse(
            exam.Id,
            exam.CourseId,
            exam.Course.Title,
            exam.SectionId,
            exam.Section?.Title,
            exam.LessonId,
            exam.Lesson?.Title,
            exam.Title,
            exam.Description,
            exam.Instructions,
            exam.PassingScorePercent,
            exam.MaximumAttempts,
            exam.TimeLimitMinutes,
            exam.RandomizeQuestions,
            exam.RandomizeAnswers,
            exam.AvailableFromUtc,
            exam.AvailableUntilUtc,
            exam.ResultVisibility.ToString(),
            exam.AllowPartialMarks,
            exam.AllowNegativeMarking,
            exam.NegativeMarkPenaltyPercent,
            exam.RequireAllQuestions,
            exam.ShowCorrectAnswers,
            exam.ShowExplanations,
            exam.EnableProctoring,
            exam.ProctoringProvider,
            exam.ProctoringConfigJson,
            exam.RequireFullScreen,
            exam.PreventCopyPaste,
            exam.PreventRightClick,
            exam.MaxTabSwitches,
            exam.Status.ToString(),
            exam.ExamQuestions.Count,
            questions,
            exam.CreatedAtUtc,
            exam.UpdatedAtUtc,
            exam.CreatedBy.FirstName + " " + exam.CreatedBy.LastName));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ExamRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var course = await dbContext.Courses.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == request.CourseId && c.Status == CourseStatus.Published, cancellationToken);
        if (course is null)
            return NotFound(new ProblemDetails { Status = 404, Title = "Course not found or not published." });

        if (request.SectionId.HasValue)
        {
            var section = await dbContext.CourseSections.AsNoTracking()
                .SingleOrDefaultAsync(s => s.Id == request.SectionId.Value && s.CourseId == request.CourseId, cancellationToken);
            if (section is null)
                return NotFound(new ProblemDetails { Status = 404, Title = "Section not found in this course." });
        }

        if (!Enum.TryParse<ExamResultVisibility>(request.ResultVisibility, out var visibility))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid result visibility." });

        var status = ExamStatus.Draft;
        if (!string.IsNullOrWhiteSpace(request.Status) && !Enum.TryParse(request.Status, out status))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid status." });

        var exam = new Exam
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            SectionId = request.SectionId,
            LessonId = request.LessonId,
            Title = request.Title.Trim(),
            Description = request.Description,
            Instructions = request.Instructions,
            PassingScorePercent = request.PassingScorePercent,
            MaximumAttempts = request.MaximumAttempts,
            TimeLimitMinutes = request.TimeLimitMinutes,
            RandomizeQuestions = request.RandomizeQuestions,
            RandomizeAnswers = request.RandomizeAnswers,
            AvailableFromUtc = request.AvailableFromUtc ?? DateTimeOffset.UtcNow,
            AvailableUntilUtc = request.AvailableUntilUtc ?? DateTimeOffset.MaxValue,
            ResultVisibility = visibility,
            AllowPartialMarks = request.AllowPartialMarks,
            AllowNegativeMarking = request.AllowNegativeMarking,
            NegativeMarkPenaltyPercent = request.NegativeMarkPenaltyPercent,
            RequireAllQuestions = request.RequireAllQuestions,
            ShowCorrectAnswers = request.ShowCorrectAnswers,
            ShowExplanations = request.ShowExplanations,
            EnableProctoring = request.EnableProctoring,
            ProctoringProvider = request.ProctoringProvider,
            ProctoringConfigJson = request.ProctoringConfigJson,
            RequireFullScreen = request.RequireFullScreen,
            PreventCopyPaste = request.PreventCopyPaste,
            PreventRightClick = request.PreventRightClick,
            MaxTabSwitches = request.MaxTabSwitches,
            Status = status,
            CreatedByUserId = userId.Value
        };

        dbContext.Exams.Add(exam);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = exam.Id }, new { exam.Id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ExamRequest request, CancellationToken cancellationToken)
    {
        var exam = await dbContext.Exams.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();

        if (!Enum.TryParse<ExamResultVisibility>(request.ResultVisibility, out var visibility))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid result visibility." });

        exam.CourseId = request.CourseId;
        exam.SectionId = request.SectionId;
        exam.LessonId = request.LessonId;
        exam.Title = request.Title.Trim();
        exam.Description = request.Description;
        exam.Instructions = request.Instructions;
        exam.PassingScorePercent = request.PassingScorePercent;
        exam.MaximumAttempts = request.MaximumAttempts;
        exam.TimeLimitMinutes = request.TimeLimitMinutes;
        exam.RandomizeQuestions = request.RandomizeQuestions;
        exam.RandomizeAnswers = request.RandomizeAnswers;
        exam.AvailableFromUtc = request.AvailableFromUtc ?? exam.AvailableFromUtc;
        exam.AvailableUntilUtc = request.AvailableUntilUtc ?? exam.AvailableUntilUtc;
        exam.ResultVisibility = visibility;
        exam.AllowPartialMarks = request.AllowPartialMarks;
        exam.AllowNegativeMarking = request.AllowNegativeMarking;
        exam.NegativeMarkPenaltyPercent = request.NegativeMarkPenaltyPercent;
        exam.RequireAllQuestions = request.RequireAllQuestions;
        exam.ShowCorrectAnswers = request.ShowCorrectAnswers;
        exam.ShowExplanations = request.ShowExplanations;
        exam.EnableProctoring = request.EnableProctoring;
        exam.ProctoringProvider = request.ProctoringProvider;
        exam.ProctoringConfigJson = request.ProctoringConfigJson;
        exam.RequireFullScreen = request.RequireFullScreen;
        exam.PreventCopyPaste = request.PreventCopyPaste;
        exam.PreventRightClick = request.PreventRightClick;
        exam.MaxTabSwitches = request.MaxTabSwitches;
        if (!string.IsNullOrWhiteSpace(request.Status) && Enum.TryParse<ExamStatus>(request.Status, out var status))
            exam.Status = status;
        exam.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var exam = await dbContext.Exams.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();

        dbContext.Exams.Remove(exam);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/questions")]
    public async Task<IActionResult> AddQuestion(Guid id, [FromBody] ExamQuestionRequest request, CancellationToken cancellationToken)
    {
        var exam = await dbContext.Exams
            .Include(e => e.ExamQuestions)
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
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
            Marks = request.Marks > 0 ? request.Marks : question.Marks,
            NegativeMarks = request.NegativeMarks ?? question.NegativeMarks
        };

        dbContext.ExamQuestions.Add(examQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id }, new { examQuestion.Id });
    }

    [HttpDelete("{id:guid}/questions/{questionId:guid}")]
    public async Task<IActionResult> RemoveQuestion(Guid id, Guid questionId, CancellationToken cancellationToken)
    {
        var examQuestion = await dbContext.ExamQuestions
            .SingleOrDefaultAsync(eq => eq.ExamId == id && eq.QuestionBankQuestionId == questionId, cancellationToken);
        if (examQuestion is null) return NotFound();

        dbContext.ExamQuestions.Remove(examQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}/reorder")]
    public async Task<IActionResult> ReorderQuestion(Guid id, Guid questionId, [FromBody] int newPosition, CancellationToken cancellationToken)
    {
        var examQuestions = await dbContext.ExamQuestions
            .Where(eq => eq.ExamId == id)
            .ToListAsync(cancellationToken);
        if (examQuestions.Count == 0) return NotFound();

        var question = examQuestions.FirstOrDefault(eq => eq.QuestionBankQuestionId == questionId);
        if (question is null) return NotFound();

        if (newPosition < 1) newPosition = 1;
        if (newPosition > examQuestions.Count) newPosition = examQuestions.Count;

        var oldPosition = question.Position;
        question.Position = newPosition;

        if (oldPosition < newPosition)
        {
            foreach (var eq in examQuestions.Where(e => e.Position > oldPosition && e.Position <= newPosition && e.Id != question.Id))
                eq.Position--;
        }
        else if (oldPosition > newPosition)
        {
            foreach (var eq in examQuestions.Where(e => e.Position >= newPosition && e.Position < oldPosition && e.Id != question.Id))
                eq.Position++;
        }

        for (var i = 0; i < examQuestions.Count; i++)
            examQuestions[i].Position = i + 1;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}/marks")]
    public async Task<IActionResult> UpdateQuestionMarks(Guid id, Guid questionId, [FromBody] UpdateExamQuestionMarksRequest request, CancellationToken cancellationToken)
    {
        var examQuestion = await dbContext.ExamQuestions
            .SingleOrDefaultAsync(eq => eq.ExamId == id && eq.QuestionBankQuestionId == questionId, cancellationToken);
        if (examQuestion is null) return NotFound();

        if (request.Marks.HasValue && request.Marks.Value > 0) examQuestion.Marks = request.Marks.Value;
        if (request.NegativeMarks.HasValue) examQuestion.NegativeMarks = request.NegativeMarks;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}