using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/quizzes")]
[Authorize(Roles = "SuperAdministrator")]
public sealed class QuizManagementController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics(CancellationToken cancellationToken)
    {
        var total = await dbContext.Quizzes.AsNoTracking().CountAsync(cancellationToken);
        var totalAttempts = await dbContext.QuizAttempts.AsNoTracking().CountAsync(cancellationToken);
        var graded = await dbContext.QuizAttempts.AsNoTracking()
            .Where(a => a.Status == QuizAttemptStatus.Graded || a.Status == QuizAttemptStatus.Submitted)
            .ToListAsync(cancellationToken);
        var avgScore = graded.Count > 0 ? graded.Average(a => a.ScorePercent) : 0;
        var now = DateTimeOffset.UtcNow;
        var available = await dbContext.Quizzes.AsNoTracking()
            .CountAsync(q => (q.AvailableFromUtc == null || q.AvailableFromUtc <= now) && (q.AvailableUntilUtc == null || q.AvailableUntilUtc >= now), cancellationToken);
        return Ok(new { total, available, totalAttempts, averageScore = Math.Round(avgScore, 1) });
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? sectionId,
        [FromQuery] Guid? lessonId,
        [FromQuery] string? status,
        [FromQuery] string? sort = "recent",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100) return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.Quizzes.AsNoTracking()
            .Include(q => q.Course)
            .Include(q => q.Section)
            .Include(q => q.Lesson)
            .Include(q => q.CreatedBy)
            .Include(q => q.QuizQuestions)
            .AsQueryable();

        if (courseId.HasValue) query = query.Where(q => q.CourseId == courseId.Value);
        if (sectionId.HasValue) query = query.Where(q => q.SectionId == sectionId.Value);
        if (lessonId.HasValue) query = query.Where(q => q.LessonId == lessonId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(q => q.Title.Contains(term) || q.Description.Contains(term));
        }

        query = sort switch
        {
            "title" => query.OrderBy(q => q.Title),
            "oldest" => query.OrderBy(q => q.CreatedAtUtc),
            "alphabetical" => query.OrderBy(q => q.Title),
            _ => query.OrderByDescending(q => q.CreatedAtUtc),
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(q => new QuizResponse(
                q.Id,
                q.Title,
                q.Description,
                q.Instructions,
                q.CourseId,
                q.Course.Title,
                q.SectionId,
                q.Section != null ? q.Section.Title : null,
                q.LessonId,
                q.Lesson != null ? q.Lesson.Title : null,
                q.PassingScorePercent,
                q.MaximumAttempts,
                q.TimeLimitMinutes,
                q.RandomizeQuestions,
                q.RandomizeAnswers,
                q.AvailableFromUtc,
                q.AvailableUntilUtc,
                q.ResultVisibility.ToString(),
                q.GradingMode.ToString(),
                q.AllowPartialMarks,
                q.AllowNegativeMarking,
                q.NegativeMarkPenaltyPercent,
                q.RequireAllQuestions,
                q.ShowCorrectAnswers,
                q.ShowExplanations,
                q.QuizQuestions.Count,
                new List<QuizQuestionResponse>(),
                q.CreatedAtUtc,
                q.UpdatedAtUtc,
                q.CreatedBy.FirstName + " " + q.CreatedBy.LastName))
            .ToListAsync(cancellationToken);

        return Ok(new PagedQuizResponse(items, page, pageSize, totalCount));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var quiz = await dbContext.Quizzes.AsNoTracking()
            .Include(q => q.Course)
            .Include(q => q.Section)
            .Include(q => q.Lesson)
            .Include(q => q.CreatedBy)
            .Include(q => q.QuizQuestions)
                .ThenInclude(qq => qq.QuestionBankQuestion)
                    .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);

        if (quiz is null) return NotFound();

        var questions = quiz.QuizQuestions
            .OrderBy(qq => qq.Position)
            .Select(qq => new QuizQuestionResponse(
                qq.Id,
                qq.Position,
                qq.Marks,
                qq.NegativeMarks,
                qq.QuestionBankQuestionId,
                qq.QuestionBankQuestion.Prompt,
                qq.QuestionBankQuestion.Type,
                qq.QuestionBankQuestion.Difficulty,
                qq.QuestionBankQuestion.Options
                    .OrderBy(o => o.Position)
                    .Select(o => new QuestionBankOptionResponse(
                        o.Id, o.Position, o.Text, o.IsCorrect, o.Explanation, o.ImageUrl, o.MatchText, o.OrderIndex))
                    .ToList()))
            .ToList();

        return Ok(new QuizResponse(
            quiz.Id,
            quiz.Title,
            quiz.Description,
            quiz.Instructions,
            quiz.CourseId,
            quiz.Course.Title,
            quiz.SectionId,
            quiz.Section?.Title,
            quiz.LessonId,
            quiz.Lesson?.Title,
            quiz.PassingScorePercent,
            quiz.MaximumAttempts,
            quiz.TimeLimitMinutes,
            quiz.RandomizeQuestions,
            quiz.RandomizeAnswers,
            quiz.AvailableFromUtc,
            quiz.AvailableUntilUtc,
            quiz.ResultVisibility.ToString(),
            quiz.GradingMode.ToString(),
            quiz.AllowPartialMarks,
            quiz.AllowNegativeMarking,
            quiz.NegativeMarkPenaltyPercent,
            quiz.RequireAllQuestions,
            quiz.ShowCorrectAnswers,
            quiz.ShowExplanations,
            quiz.QuizQuestions.Count,
            questions,
            quiz.CreatedAtUtc,
            quiz.UpdatedAtUtc,
            quiz.CreatedBy.FirstName + " " + quiz.CreatedBy.LastName));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] QuizRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var course = await dbContext.Courses.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == request.CourseId && c.Status == CourseStatus.Published, cancellationToken);
        if (course is null) return NotFound(new ProblemDetails { Status = 404, Title = "Course not found or not published." });

        if (request.SectionId.HasValue)
        {
            var section = await dbContext.CourseSections.AsNoTracking()
                .SingleOrDefaultAsync(s => s.Id == request.SectionId.Value && s.CourseId == request.CourseId, cancellationToken);
            if (section is null) return NotFound(new ProblemDetails { Status = 404, Title = "Section not found in this course." });
        }

        if (request.LessonId.HasValue)
        {
            var lesson = await dbContext.CourseLessons.AsNoTracking()
                .SingleOrDefaultAsync(l => l.Id == request.LessonId.Value && l.Section.CourseId == request.CourseId, cancellationToken);
            if (lesson is null) return NotFound(new ProblemDetails { Status = 404, Title = "Lesson not found in this course." });
        }

        if (!Enum.TryParse<ResultVisibility>(request.ResultVisibility, true, out var resultVisibility))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid result visibility." });
        if (!Enum.TryParse<GradingMode>(request.GradingMode, true, out var gradingMode))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid grading mode." });
        if (request.PassingScorePercent < 0 || request.PassingScorePercent > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Passing score must be between 0 and 100." });
        if (request.MaximumAttempts < 1)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Maximum attempts must be at least 1." });
        if (request.TimeLimitMinutes.HasValue && request.TimeLimitMinutes < 1)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Time limit must be at least 1 minute." });
        if (request.NegativeMarkPenaltyPercent < 0 || request.NegativeMarkPenaltyPercent > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Negative mark penalty must be between 0 and 100." });

        var quiz = new Quiz
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId,
            SectionId = request.SectionId,
            LessonId = request.LessonId,
            Title = request.Title,
            Description = request.Description,
            Instructions = request.Instructions,
            PassingScorePercent = request.PassingScorePercent,
            MaximumAttempts = request.MaximumAttempts,
            TimeLimitMinutes = request.TimeLimitMinutes,
            RandomizeQuestions = request.RandomizeQuestions,
            RandomizeAnswers = request.RandomizeAnswers,
            AvailableFromUtc = request.AvailableFromUtc,
            AvailableUntilUtc = request.AvailableUntilUtc,
            ResultVisibility = resultVisibility,
            GradingMode = gradingMode,
            AllowPartialMarks = request.AllowPartialMarks,
            AllowNegativeMarking = request.AllowNegativeMarking,
            NegativeMarkPenaltyPercent = request.NegativeMarkPenaltyPercent,
            RequireAllQuestions = request.RequireAllQuestions,
            ShowCorrectAnswers = request.ShowCorrectAnswers,
            ShowExplanations = request.ShowExplanations,
            CreatedByUserId = userId.Value,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Quizzes.Add(quiz);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = quiz.Id }, new { quiz.Id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] QuizRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var quiz = await dbContext.Quizzes
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();

        if (!Enum.TryParse<ResultVisibility>(request.ResultVisibility, true, out var resultVisibility))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid result visibility." });
        if (!Enum.TryParse<GradingMode>(request.GradingMode, true, out var gradingMode))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid grading mode." });
        if (request.PassingScorePercent < 0 || request.PassingScorePercent > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Passing score must be between 0 and 100." });
        if (request.MaximumAttempts < 1)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Maximum attempts must be at least 1." });
        if (request.TimeLimitMinutes.HasValue && request.TimeLimitMinutes < 1)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Time limit must be at least 1 minute." });
        if (request.NegativeMarkPenaltyPercent < 0 || request.NegativeMarkPenaltyPercent > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Negative mark penalty must be between 0 and 100." });

        quiz.Title = request.Title;
        quiz.Description = request.Description;
        quiz.Instructions = request.Instructions;
        quiz.PassingScorePercent = request.PassingScorePercent;
        quiz.MaximumAttempts = request.MaximumAttempts;
        quiz.TimeLimitMinutes = request.TimeLimitMinutes;
        quiz.RandomizeQuestions = request.RandomizeQuestions;
        quiz.RandomizeAnswers = request.RandomizeAnswers;
        quiz.AvailableFromUtc = request.AvailableFromUtc;
        quiz.AvailableUntilUtc = request.AvailableUntilUtc;
        quiz.ResultVisibility = resultVisibility;
        quiz.GradingMode = gradingMode;
        quiz.AllowPartialMarks = request.AllowPartialMarks;
        quiz.AllowNegativeMarking = request.AllowNegativeMarking;
        quiz.NegativeMarkPenaltyPercent = request.NegativeMarkPenaltyPercent;
        quiz.RequireAllQuestions = request.RequireAllQuestions;
        quiz.ShowCorrectAnswers = request.ShowCorrectAnswers;
        quiz.ShowExplanations = request.ShowExplanations;
        quiz.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var quiz = await dbContext.Quizzes
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();

        dbContext.Quizzes.Remove(quiz);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/questions")]
    public async Task<IActionResult> AddQuestion(Guid id, [FromBody] QuizQuestionRequest request, CancellationToken cancellationToken)
    {
        var quiz = await dbContext.Quizzes
            .Include(q => q.QuizQuestions)
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();

        var question = await dbContext.QuestionBankQuestions.AsNoTracking()
            .SingleOrDefaultAsync(q => q.Id == request.QuestionBankQuestionId && q.IsActive && q.IsApproved, cancellationToken);
        if (question is null) return NotFound(new ProblemDetails { Status = 404, Title = "Question not found or not approved." });

        if (quiz.QuizQuestions.Any(qq => qq.QuestionBankQuestionId == request.QuestionBankQuestionId))
            return Conflict(new ProblemDetails { Status = 409, Title = "Question already added to this quiz." });

        var maxPosition = quiz.QuizQuestions.Any() ? quiz.QuizQuestions.Max(qq => qq.Position) : 0;

        var quizQuestion = new QuizQuestion
        {
            Id = Guid.NewGuid(),
            QuizId = id,
            QuestionBankQuestionId = request.QuestionBankQuestionId,
            Position = request.Position > 0 ? request.Position : maxPosition + 1,
            Marks = request.Marks > 0 ? request.Marks : question.Marks,
            NegativeMarks = request.NegativeMarks ?? question.NegativeMarks
        };

        dbContext.QuizQuestions.Add(quizQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id }, new { quizQuestion.Id });
    }

    [HttpDelete("{id:guid}/questions/{questionId:guid}")]
    public async Task<IActionResult> RemoveQuestion(Guid id, Guid questionId, CancellationToken cancellationToken)
    {
        var quizQuestion = await dbContext.QuizQuestions
            .SingleOrDefaultAsync(qq => qq.QuizId == id && qq.QuestionBankQuestionId == questionId);
        if (quizQuestion is null) return NotFound();

        dbContext.QuizQuestions.Remove(quizQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}/reorder")]
    public async Task<IActionResult> ReorderQuestion(Guid id, Guid questionId, [FromBody] int newPosition, CancellationToken cancellationToken)
    {
        var quizQuestions = await dbContext.QuizQuestions
            .Where(qq => qq.QuizId == id)
            .OrderBy(qq => qq.Position)
            .ToListAsync(cancellationToken);

        var question = quizQuestions.FirstOrDefault(qq => qq.QuestionBankQuestionId == questionId);
        if (question is null) return NotFound();

        if (newPosition < 1) newPosition = 1;
        if (newPosition > quizQuestions.Count) newPosition = quizQuestions.Count;

        var oldPosition = question.Position;
        question.Position = newPosition;

        if (oldPosition < newPosition)
        {
            foreach (var qq in quizQuestions.Where(q => q.Position > oldPosition && q.Position <= newPosition && q.Id != question.Id))
                qq.Position--;
        }
        else if (oldPosition > newPosition)
        {
            foreach (var qq in quizQuestions.Where(q => q.Position >= newPosition && q.Position < oldPosition && q.Id != question.Id))
                qq.Position++;
        }

        for (int i = 0; i < quizQuestions.Count; i++)
            quizQuestions[i].Position = i + 1;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}/marks")]
    public async Task<IActionResult> UpdateQuestionMarks(Guid id, Guid questionId, [FromBody] UpdateQuestionMarksRequest request, CancellationToken cancellationToken)
    {
        var quizQuestion = await dbContext.QuizQuestions
            .SingleOrDefaultAsync(qq => qq.QuizId == id && qq.QuestionBankQuestionId == questionId);
        if (quizQuestion is null) return NotFound();

        if (request.Marks.HasValue && request.Marks.Value > 0) quizQuestion.Marks = request.Marks.Value;
        if (request.NegativeMarks.HasValue) quizQuestion.NegativeMarks = request.NegativeMarks;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}

public sealed record UpdateQuestionMarksRequest(decimal? Marks = null, decimal? NegativeMarks = null);