using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/courses/{courseId:guid}/quizzes")]
[Authorize]
public sealed class InstructorQuizController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid courseId,
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? sectionId,
        [FromQuery] string? lessonId,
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

        var query = dbContext.Quizzes.AsNoTracking()
            .Include(q => q.Section)
            .Include(q => q.Lesson)
            .Include(q => q.QuizQuestions)
            .Where(q => q.CourseId == courseId)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(q => q.Title.Contains(term) || q.Description.Contains(term));
        }

        query = sort switch
        {
            "title" => query.OrderBy(q => q.Title),
            "oldest" => query.OrderBy(q => q.CreatedAtUtc),
            _ => query.OrderByDescending(q => q.CreatedAtUtc),
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(q => MapQuiz(q))
            .ToListAsync(cancellationToken);

        return Ok(new InstructorPagedQuizResponse(items, page, pageSize, totalCount));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var quiz = await dbContext.Quizzes.AsNoTracking()
            .Include(q => q.Section)
            .Include(q => q.Lesson)
            .Include(q => q.QuizQuestions)
                .ThenInclude(qq => qq.QuestionBankQuestion)
                    .ThenInclude(qbq => qbq.Options)
            .SingleOrDefaultAsync(q => q.Id == id && q.CourseId == courseId, cancellationToken);
        if (quiz is null) return NotFound();

        var questions = quiz.QuizQuestions.OrderBy(qq => qq.Position)
            .Select(qq => new InstructorQuizQuestionResponse(
                qq.Id, qq.Position, qq.Marks, qq.NegativeMarks, qq.QuestionBankQuestionId,
                qq.QuestionBankQuestion.Prompt, InstructorEnumMap.TypeLabel(qq.QuestionBankQuestion.Type),
                InstructorEnumMap.DifficultyLabel(qq.QuestionBankQuestion.Difficulty),
                qq.QuestionBankQuestion.Options.OrderBy(o => o.Position)
                    .Select(o => new QuestionBankOptionResponse(o.Id, o.Position, o.Text, o.IsCorrect, o.Explanation, o.ImageUrl, o.MatchText, o.OrderIndex))
                    .ToList()))
            .ToList();

        return Ok(MapQuiz(quiz) with { Questions = questions });
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid courseId, [FromBody] InstructorQuizRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var visibility = InstructorEnumMap.ParseResultVisibility(request.ResultVisibility);
        if (visibility is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid result visibility." });
        var gradingMode = InstructorEnumMap.ParseGradingMode(request.GradingMode);
        if (gradingMode is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid grading mode." });

        var quiz = new Quiz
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
            TimeLimitMinutes = request.TimeLimitMinutes,
            RandomizeQuestions = request.RandomizeQuestions,
            RandomizeAnswers = request.RandomizeAnswers,
            AvailableFromUtc = request.AvailableFromUtc,
            AvailableUntilUtc = request.AvailableUntilUtc,
            ResultVisibility = visibility.Value,
            GradingMode = gradingMode.Value,
            AllowPartialMarks = request.AllowPartialMarks,
            AllowNegativeMarking = request.AllowNegativeMarking,
            NegativeMarkPenaltyPercent = request.NegativeMarkPenaltyPercent,
            RequireAllQuestions = request.RequireAllQuestions,
            ShowCorrectAnswers = request.ShowCorrectAnswers,
            ShowExplanations = request.ShowExplanations,
            CreatedByUserId = userId.Value
        };
        dbContext.Quizzes.Add(quiz);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { quiz.Id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid courseId, Guid id, [FromBody] InstructorQuizRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var quiz = await dbContext.Quizzes.SingleOrDefaultAsync(q => q.Id == id && q.CourseId == courseId, cancellationToken);
        if (quiz is null) return NotFound();

        var visibility = InstructorEnumMap.ParseResultVisibility(request.ResultVisibility);
        if (visibility is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid result visibility." });
        var gradingMode = InstructorEnumMap.ParseGradingMode(request.GradingMode);
        if (gradingMode is null)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid grading mode." });

        quiz.SectionId = request.SectionId;
        quiz.LessonId = request.LessonId;
        quiz.Title = request.Title.Trim();
        quiz.Description = request.Description;
        quiz.Instructions = request.Instructions;
        quiz.PassingScorePercent = request.PassingScorePercent;
        quiz.MaximumAttempts = request.MaximumAttempts;
        quiz.TimeLimitMinutes = request.TimeLimitMinutes;
        quiz.RandomizeQuestions = request.RandomizeQuestions;
        quiz.RandomizeAnswers = request.RandomizeAnswers;
        quiz.AvailableFromUtc = request.AvailableFromUtc;
        quiz.AvailableUntilUtc = request.AvailableUntilUtc;
        quiz.ResultVisibility = visibility.Value;
        quiz.GradingMode = gradingMode.Value;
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
    public async Task<IActionResult> Delete(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var quiz = await dbContext.Quizzes.SingleOrDefaultAsync(q => q.Id == id && q.CourseId == courseId, cancellationToken);
        if (quiz is null) return NotFound();
        dbContext.Quizzes.Remove(quiz);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/questions")]
    public async Task<IActionResult> AddQuestion(Guid courseId, Guid id, [FromBody] InstructorQuizQuestionRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var quiz = await dbContext.Quizzes.Include(q => q.QuizQuestions)
            .SingleOrDefaultAsync(q => q.Id == id && q.CourseId == courseId, cancellationToken);
        if (quiz is null) return NotFound();

        var question = await dbContext.QuestionBankQuestions.AsNoTracking()
            .SingleOrDefaultAsync(q => q.Id == request.QuestionBankQuestionId && q.IsActive && q.IsApproved, cancellationToken);
        if (question is null)
            return NotFound(new ProblemDetails { Status = 404, Title = "Question not found or not approved." });

        if (quiz.QuizQuestions.Any(qq => qq.QuestionBankQuestionId == request.QuestionBankQuestionId))
            return Conflict(new ProblemDetails { Status = 409, Title = "Question already added to this quiz." });

        var maxPosition = quiz.QuizQuestions.Any() ? quiz.QuizQuestions.Max(qq => qq.Position) : 0;
        var quizQuestion = new QuizQuestion
        {
            Id = Guid.NewGuid(),
            QuizId = id,
            QuestionBankQuestionId = request.QuestionBankQuestionId,
            Position = request.Position > 0 ? request.Position : maxPosition + 1,
            Marks = request.Marks > 0 ? request.Marks.Value : question.Marks,
            NegativeMarks = request.NegativeMarks ?? question.NegativeMarks
        };
        dbContext.QuizQuestions.Add(quizQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { quizQuestion.Id });
    }

    [HttpDelete("{id:guid}/questions/{questionId:guid}")]
    public async Task<IActionResult> RemoveQuestion(Guid courseId, Guid id, Guid questionId, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var quizQuestion = await dbContext.QuizQuestions
            .SingleOrDefaultAsync(qq => qq.Id == questionId && qq.QuizId == id, cancellationToken);
        if (quizQuestion is null) return NotFound();
        dbContext.QuizQuestions.Remove(quizQuestion);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}/reorder")]
    public async Task<IActionResult> ReorderQuestion(Guid courseId, Guid id, Guid questionId, [FromBody] int newPosition, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var quizQuestions = await dbContext.QuizQuestions.Where(qq => qq.QuizId == id).OrderBy(qq => qq.Position).ToListAsync(cancellationToken);
        var question = quizQuestions.FirstOrDefault(qq => qq.Id == questionId);
        if (question is null) return NotFound();

        newPosition = Math.Clamp(newPosition, 1, quizQuestions.Count);
        var oldPosition = question.Position;
        question.Position = newPosition;
        if (oldPosition < newPosition)
        {
            foreach (var qq in quizQuestions.Where(q => q.Position > oldPosition && q.Position <= newPosition && q.Id != question.Id)) qq.Position--;
        }
        else if (oldPosition > newPosition)
        {
            foreach (var qq in quizQuestions.Where(q => q.Position >= newPosition && q.Position < oldPosition && q.Id != question.Id)) qq.Position++;
        }
        for (var i = 0; i < quizQuestions.Count; i++) quizQuestions[i].Position = i + 1;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/duplicate")]
    public async Task<IActionResult> Duplicate(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var quiz = await dbContext.Quizzes
            .Include(q => q.QuizQuestions)
            .SingleOrDefaultAsync(q => q.Id == id && q.CourseId == courseId, cancellationToken);
        if (quiz is null) return NotFound();

        var copy = new Quiz
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            SectionId = quiz.SectionId,
            LessonId = quiz.LessonId,
            Title = quiz.Title + " (Copy)",
            Description = quiz.Description,
            Instructions = quiz.Instructions,
            PassingScorePercent = quiz.PassingScorePercent,
            MaximumAttempts = quiz.MaximumAttempts,
            TimeLimitMinutes = quiz.TimeLimitMinutes,
            RandomizeQuestions = quiz.RandomizeQuestions,
            RandomizeAnswers = quiz.RandomizeAnswers,
            AvailableFromUtc = quiz.AvailableFromUtc,
            AvailableUntilUtc = quiz.AvailableUntilUtc,
            ResultVisibility = quiz.ResultVisibility,
            GradingMode = quiz.GradingMode,
            AllowPartialMarks = quiz.AllowPartialMarks,
            AllowNegativeMarking = quiz.AllowNegativeMarking,
            NegativeMarkPenaltyPercent = quiz.NegativeMarkPenaltyPercent,
            RequireAllQuestions = quiz.RequireAllQuestions,
            ShowCorrectAnswers = quiz.ShowCorrectAnswers,
            ShowExplanations = quiz.ShowExplanations,
            CreatedByUserId = userId.Value,
            Status = AssessmentPublicationStatus.Draft
        };
        dbContext.Quizzes.Add(copy);
        foreach (var qq in quiz.QuizQuestions)
        {
            dbContext.QuizQuestions.Add(new QuizQuestion
            {
                Id = Guid.NewGuid(),
                QuizId = copy.Id,
                QuestionBankQuestionId = qq.QuestionBankQuestionId,
                Position = qq.Position,
                Marks = qq.Marks,
                NegativeMarks = qq.NegativeMarks
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { quizId = copy.Id });
    }

    [HttpGet("{id:guid}/analytics")]
    public async Task<IActionResult> Analytics(Guid courseId, Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var attempts = await dbContext.QuizAttempts.AsNoTracking()
            .Where(a => a.QuizId == id)
            .ToListAsync(cancellationToken);
        var total = attempts.Count;
        var submitted = attempts.Where(a => a.Status == QuizAttemptStatus.Submitted || a.Status == QuizAttemptStatus.Graded).ToList();
        var avg = submitted.Count > 0 ? submitted.Average(a => a.ScorePercent) : 0;
        var passed = submitted.Count(a => a.Passed);
        var passRate = submitted.Count > 0 ? (double)passed / submitted.Count * 100 : 0;
        return Ok(new { totalAttempts = total, submittedAttempts = submitted.Count, averageScore = Math.Round(avg, 2), passRate = Math.Round(passRate, 2) });
    }

    [HttpPut("{id:guid}/questions/{questionId:guid}/marks")]
    public async Task<IActionResult> UpdateQuestionMarks(Guid courseId, Guid id, Guid questionId, [FromBody] UpdateQuestionMarksRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await CanManageCourseAsync(courseId, userId.Value, cancellationToken)) return NotFound();

        var quizQuestion = await dbContext.QuizQuestions.SingleOrDefaultAsync(qq => qq.Id == questionId && qq.QuizId == id, cancellationToken);
        if (quizQuestion is null) return NotFound();
        if (request.Marks.HasValue && request.Marks.Value > 0) quizQuestion.Marks = request.Marks.Value;
        if (request.NegativeMarks.HasValue) quizQuestion.NegativeMarks = request.NegativeMarks;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static InstructorQuizResponse MapQuiz(Quiz q) => new(
        q.Id,
        q.Title,
        q.Description,
        q.Instructions,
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
        q.CreatedAtUtc,
        q.UpdatedAtUtc);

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

public sealed record InstructorQuizRequest(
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

public sealed record InstructorQuizQuestionRequest(
    Guid QuestionBankQuestionId,
    int Position,
    decimal? Marks,
    decimal? NegativeMarks);

public sealed record InstructorQuizQuestionResponse(
    Guid Id,
    int Position,
    decimal Marks,
    decimal? NegativeMarks,
    Guid QuestionBankQuestionId,
    string Prompt,
    string Type,
    string Difficulty,
    IReadOnlyCollection<QuestionBankOptionResponse> Options);

public sealed record InstructorQuizResponse(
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

public sealed record InstructorPagedQuizResponse(
    IReadOnlyCollection<InstructorQuizResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);