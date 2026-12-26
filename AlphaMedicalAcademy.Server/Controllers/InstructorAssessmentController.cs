using System.Security.Claims;
using System.Text;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/instructor/assessments")]
[Authorize(Roles = "SuperAdministrator,Administrator,Instructor")]
public sealed class InstructorAssessmentController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var courseIds = await GetManagedCourseIdsAsync(userId.Value, cancellationToken);
        if (courseIds.Count == 0)
            return Ok(new AssessmentDashboard(0, 0, 0, 0, 0, 0, 0, new List<AssessmentSummary>(), new List<QuestionDifficultySummary>()));

        var quizzes = await dbContext.Quizzes.AsNoTracking()
            .Include(q => q.Course).Include(q => q.Section).Include(q => q.Lesson)
            .Include(q => q.QuizQuestions).Include(q => q.Attempts)
            .Where(q => courseIds.Contains(q.CourseId)).ToListAsync(cancellationToken);
        var exams = await dbContext.Exams.AsNoTracking()
            .Include(e => e.Course).Include(e => e.Section).Include(e => e.Lesson)
            .Include(e => e.ExamQuestions).Include(e => e.Attempts)
            .Where(e => courseIds.Contains(e.CourseId)).ToListAsync(cancellationToken);

        var allQuizAttempts = quizzes.SelectMany(q => q.Attempts).ToList();
        var allExamAttempts = exams.SelectMany(e => e.Attempts).ToList();
        var allAttempts = allQuizAttempts.Count + allExamAttempts.Count;
        var scoredQuizAttempts = allQuizAttempts.Where(a => a.Status is QuizAttemptStatus.Graded or QuizAttemptStatus.Submitted).ToList();
        var scoredExamAttempts = allExamAttempts.Where(a => a.Status is ExamAttemptStatus.Graded or ExamAttemptStatus.Submitted).ToList();
        var averageScore = AverageScores(scoredQuizAttempts.Select(a => (double)a.ScorePercent),
            scoredExamAttempts.Select(a => (double)a.ScorePercent));
        var published = quizzes.Count(q => q.Status == AssessmentPublicationStatus.Published) +
            exams.Count(e => e.Status is ExamStatus.Active or ExamStatus.Scheduled);
        var drafts = quizzes.Count(q => q.Status == AssessmentPublicationStatus.Draft) +
            exams.Count(e => e.Status == ExamStatus.Draft);
        var pending = quizzes.Count(q => q.Status == AssessmentPublicationStatus.PendingReview);
        var requiringGrading = scoredQuizAttempts.Count(a => a.Status == QuizAttemptStatus.Submitted) +
            scoredExamAttempts.Count(a => a.Status is ExamAttemptStatus.Submitted or ExamAttemptStatus.AutoSubmitted);

        var summaries = quizzes.Select(q => MapQuizSummary(q)).Concat(exams.Select(MapExamSummary))
            .OrderByDescending(a => a.UpdatedAtUtc).Take(12).ToList();

        var difficultyStats = await dbContext.QuestionBankQuestions.AsNoTracking()
            .GroupBy(q => q.Difficulty)
            .Select(g => new QuestionDifficultySummary(g.Key.ToString(), g.Count())).ToListAsync(cancellationToken);

        return Ok(new AssessmentDashboard(quizzes.Count + exams.Count, published, drafts, pending,
            allAttempts, averageScore, requiringGrading, summaries, difficultyStats));
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? type,
        [FromQuery] string? status,
        [FromQuery] Guid? courseId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var courseIds = await GetManagedCourseIdsAsync(userId.Value, cancellationToken);
        if (courseId.HasValue) courseIds = courseIds.Where(id => id == courseId.Value).ToHashSet();

        var quizzes = await dbContext.Quizzes.AsNoTracking()
            .Include(q => q.Course).Include(q => q.Section).Include(q => q.Lesson)
            .Include(q => q.QuizQuestions).Include(q => q.Attempts)
            .Where(q => courseIds.Contains(q.CourseId)).ToListAsync(cancellationToken);
        var exams = await dbContext.Exams.AsNoTracking()
            .Include(e => e.Course).Include(e => e.Section).Include(e => e.Lesson)
            .Include(e => e.ExamQuestions).Include(e => e.Attempts)
            .Where(e => courseIds.Contains(e.CourseId)).ToListAsync(cancellationToken);

        var items = new List<AssessmentSummary>();
        if (type is null || type.Equals("Quiz", StringComparison.OrdinalIgnoreCase) ||
            type.Equals("Assessment", StringComparison.OrdinalIgnoreCase))
            items.AddRange(quizzes.Select(MapQuizSummary));
        if (type is null || type.Equals("Exam", StringComparison.OrdinalIgnoreCase) ||
            type.Equals("Assessment", StringComparison.OrdinalIgnoreCase))
            items.AddRange(exams.Select(MapExamSummary));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items.Where(item =>
                item.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                item.CourseTitle.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(status))
            items = items.Where(item => item.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();

        var total = items.Count;
        var paged = items.OrderByDescending(item => item.UpdatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Ok(new AssessmentPage(paged, page, pageSize, total));
    }

    [HttpPost("quizzes/{id:guid}/publish")]
    public async Task<IActionResult> PublishQuiz(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var quiz = await dbContext.Quizzes.Include(q => q.QuizQuestions)
            .Include(q => q.Course).ThenInclude(c => c.Instructors)
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();
        if (!await CanManageCourseAsync(quiz.CourseId, userId.Value, cancellationToken)) return Forbid();
        if (quiz.QuizQuestions.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "An assessment must contain at least one approved question." });
        quiz.Status = AssessmentPublicationStatus.Published;
        quiz.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { quiz.Id, status = quiz.Status.ToString() });
    }

    [HttpPost("quizzes/{id:guid}/unpublish")]
    public async Task<IActionResult> UnpublishQuiz(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var quiz = await dbContext.Quizzes.SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();
        if (!await CanManageCourseAsync(quiz.CourseId, userId.Value, cancellationToken)) return Forbid();
        quiz.Status = AssessmentPublicationStatus.Unpublished;
        quiz.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { quiz.Id, status = quiz.Status.ToString() });
    }

    [HttpPost("exams/{id:guid}/publish")]
    public async Task<IActionResult> PublishExam(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var exam = await dbContext.Exams.Include(e => e.ExamQuestions)
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();
        if (!await CanManageCourseAsync(exam.CourseId, userId.Value, cancellationToken)) return Forbid();
        if (exam.ExamQuestions.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "An assessment must contain at least one approved question." });
        exam.Status = ExamStatus.Active;
        exam.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { exam.Id, status = exam.Status.ToString() });
    }

    [HttpPost("exams/{id:guid}/unpublish")]
    public async Task<IActionResult> UnpublishExam(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var exam = await dbContext.Exams.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();
        if (!await CanManageCourseAsync(exam.CourseId, userId.Value, cancellationToken)) return Forbid();
        exam.Status = ExamStatus.Archived;
        exam.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { exam.Id, status = exam.Status.ToString() });
    }

    [HttpGet("{kind}/{id:guid}/analytics")]
    public async Task<IActionResult> GetAnalytics(string kind, Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (kind.Equals("quiz", StringComparison.OrdinalIgnoreCase))
        {
            var quiz = await dbContext.Quizzes.Include(q => q.QuizQuestions).ThenInclude(qq => qq.QuestionBankQuestion)
                .Include(q => q.Attempts).ThenInclude(a => a.Answers)
                .Include(q => q.Course).SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
            if (quiz is null) return NotFound();
            if (!await CanManageCourseAsync(quiz.CourseId, userId.Value, cancellationToken)) return Forbid();
            var attempts = quiz.Attempts.ToList();
            var questionStats = quiz.QuizQuestions.Select(qq =>
            {
                var answers = attempts.SelectMany(a => a.Answers).Where(a => a.QuizQuestionId == qq.Id).ToList();
                var total = answers.Count;
                var correct = answers.Count(a => a.IsCorrect);
                return new AssessmentQuestionAnalytics(qq.Id, qq.QuestionBankQuestion.Prompt,
                    total, correct, total == 0 ? 0 : Math.Round(correct * 100d / total, 1));
            }).ToList();
            return Ok(BuildAnalytics(attempts.Select(a => (double)a.ScorePercent).ToList(), attempts.Count,
                attempts.Count(a => a.Status == QuizAttemptStatus.Graded),
                quiz.QuizQuestions.Sum(q => q.Marks), questionStats));
        }
        if (kind.Equals("exam", StringComparison.OrdinalIgnoreCase))
        {
            var exam = await dbContext.Exams.Include(e => e.ExamQuestions).ThenInclude(eq => eq.QuestionBankQuestion)
                .Include(e => e.Attempts).ThenInclude(a => a.Answers)
                .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (exam is null) return NotFound();
            if (!await CanManageCourseAsync(exam.CourseId, userId.Value, cancellationToken)) return Forbid();
            var attempts = exam.Attempts.ToList();
            var questionStats = exam.ExamQuestions.Select(eq =>
            {
                var answers = attempts.SelectMany(a => a.Answers).Where(a => a.ExamQuestionId == eq.Id).ToList();
                var total = answers.Count;
                var correct = answers.Count(a => a.IsCorrect);
                return new AssessmentQuestionAnalytics(eq.Id, eq.QuestionBankQuestion.Prompt,
                    total, correct, total == 0 ? 0 : Math.Round(correct * 100d / total, 1));
            }).ToList();
            return Ok(BuildAnalytics(attempts.Select(a => (double)a.ScorePercent).ToList(), attempts.Count,
                attempts.Count(a => a.Status == ExamAttemptStatus.Graded),
                exam.ExamQuestions.Sum(q => q.Marks), questionStats));
        }
        return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown assessment kind." });
    }

    [HttpGet("{kind}/{id:guid}/export")]
    public async Task<IActionResult> Export(string kind, Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var rows = new List<string[]>
        {
            new[] { "Student", "Attempt", "Status", "ScorePercent", "Passed", "SubmittedAtUtc" }
        };
        if (kind.Equals("quiz", StringComparison.OrdinalIgnoreCase))
        {
            var quiz = await dbContext.Quizzes.Include(q => q.Attempts).ThenInclude(a => a.Student)
                .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
            if (quiz is null) return NotFound();
            if (!await CanManageCourseAsync(quiz.CourseId, userId.Value, cancellationToken)) return Forbid();
            foreach (var attempt in quiz.Attempts)
                rows.Add([attempt.Student.FirstName + " " + attempt.Student.LastName, attempt.AttemptNumber.ToString(),
                    attempt.Status.ToString(), attempt.ScorePercent.ToString(), attempt.Passed.ToString(),
                    attempt.SubmittedAtUtc?.ToString("O") ?? ""]);
        }
        else if (kind.Equals("exam", StringComparison.OrdinalIgnoreCase))
        {
            var exam = await dbContext.Exams.Include(e => e.Attempts).ThenInclude(a => a.Student)
                .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
            if (exam is null) return NotFound();
            if (!await CanManageCourseAsync(exam.CourseId, userId.Value, cancellationToken)) return Forbid();
            foreach (var attempt in exam.Attempts)
                rows.Add([attempt.Student.FirstName + " " + attempt.Student.LastName, attempt.AttemptNumber.ToString(),
                    attempt.Status.ToString(), attempt.ScorePercent.ToString(), attempt.Passed.ToString(),
                    attempt.SubmittedAtUtc?.ToString("O") ?? ""]);
        }
        else return BadRequest(new ProblemDetails { Status = 400, Title = "Unknown assessment kind." });

        var csv = new StringBuilder();
        foreach (var row in rows)
            csv.AppendLine(string.Join(",", row.Select(Csv)));
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"{kind}-assessment-report.csv");
    }

    [HttpGet("quizzes/{id:guid}/attempts")]
    public async Task<IActionResult> GetQuizAttempts(Guid id,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var quiz = await dbContext.Quizzes.Include(q => q.Attempts).ThenInclude(a => a.Student)
            .Include(q => q.Attempts).ThenInclude(a => a.Answers).ThenInclude(a => a.QuizQuestion)
            .ThenInclude(qq => qq.QuestionBankQuestion)
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();
        if (!await CanManageCourseAsync(quiz.CourseId, userId.Value, cancellationToken)) return Forbid();
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var attempts = quiz.Attempts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<QuizAttemptStatus>(status, true, out var parsedStatus))
            attempts = attempts.Where(a => a.Status == parsedStatus);
        var ordered = attempts.OrderByDescending(a => a.StartedAtUtc).ToList();
        var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(a =>
            new AssessmentAttemptSummary(a.Id, a.StudentUserId,
                $"{a.Student.FirstName} {a.Student.LastName}".Trim(), a.Student.Email,
                a.AttemptNumber, a.Status.ToString(), a.ScorePercent, a.Passed,
                a.TotalMarksObtained, a.TotalMarksAvailable, a.StartedAtUtc,
                a.SubmittedAtUtc, a.GradedAtUtc, a.TimeSpentSeconds,
                a.Answers.Count(answer => answer.GradedAtUtc is null),
                a.Answers.Select(answer => new AssessmentAnswerSummary(
                    answer.Id, answer.QuizQuestionId, answer.QuizQuestion.QuestionBankQuestion.Prompt,
                    answer.QuizQuestion.QuestionBankQuestion.Type.ToString(),
                    answer.SelectedOptionIds.ToList(), answer.TextAnswer, answer.TextResponse,
                    answer.MatchingPairsJson, answer.OrderingJson, answer.CaseResponseJson,
                    answer.IsAutoGraded, answer.IsCorrect, answer.MarksObtained,
                    answer.NegativeMarksApplied, answer.GradingNotes)).ToList())).ToList();
        return Ok(new AssessmentAttemptPage(items, page, pageSize, ordered.Count));
    }

    [HttpPut("quizzes/{id:guid}/attempts/{attemptId:guid}/grade")]
    public async Task<IActionResult> GradeQuizAttempt(Guid id, Guid attemptId,
        GradeQuizAttemptRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var quiz = await dbContext.Quizzes.SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();
        if (!await CanManageCourseAsync(quiz.CourseId, userId.Value, cancellationToken)) return Forbid();
        var attempt = await dbContext.QuizAttempts.Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.QuizId == id, cancellationToken);
        if (attempt is null) return NotFound();
        if (attempt.Status is not (QuizAttemptStatus.Submitted or QuizAttemptStatus.Graded))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Quiz attempt has not been submitted." });

        foreach (var grade in request.Answers)
        {
            var answer = attempt.Answers.FirstOrDefault(a => a.Id == grade.AnswerId);
            if (answer is null) continue;
            answer.MarksObtained = grade.MarksObtained;
            answer.GradingNotes = grade.GradingNotes;
            answer.IsAutoGraded = false;
            answer.IsCorrect = grade.MarksObtained > 0;
            answer.GradedAtUtc = DateTimeOffset.UtcNow;
            answer.GradedByUserId = userId;
        }

        var available = await dbContext.QuizQuestions.Where(q => q.QuizId == id).SumAsync(q => q.Marks, cancellationToken);
        attempt.TotalMarksObtained = attempt.Answers.Sum(a => a.MarksObtained) -
            attempt.Answers.Sum(a => a.NegativeMarksApplied ?? 0);
        attempt.TotalMarksAvailable = available;
        attempt.ScorePercent = available > 0
            ? (int)Math.Round((double)attempt.TotalMarksObtained / (double)available * 100)
            : 0;
        attempt.Passed = attempt.ScorePercent >= quiz.PassingScorePercent;
        attempt.Status = QuizAttemptStatus.Graded;
        attempt.GradedAtUtc = DateTimeOffset.UtcNow;
        attempt.GradedByUserId = userId;
        attempt.GradingNotes = request.GradingNotes;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new AssessmentGradeResponse(attempt.Id, attempt.ScorePercent, attempt.Passed,
            attempt.TotalMarksObtained, attempt.TotalMarksAvailable, attempt.Status.ToString()));
    }

    [HttpGet("quizzes/{id:guid}/pools")]
    public async Task<IActionResult> GetQuizPools(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var quiz = await dbContext.Quizzes.SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();
        if (!await CanManageCourseAsync(quiz.CourseId, userId.Value, cancellationToken)) return Forbid();
        var pools = await dbContext.AssessmentQuestionPools.AsNoTracking()
            .Include(pool => pool.Items)
            .Where(pool => pool.Kind == AssessmentPoolKind.Quiz && pool.AssessmentId == id)
            .OrderBy(pool => pool.Position)
            .Select(pool => new AssessmentPoolResponse(pool.Id, pool.Name, pool.Description,
                pool.SelectCount, pool.Position, pool.Items.Count))
            .ToListAsync(cancellationToken);
        return Ok(pools);
    }

    [HttpPost("quizzes/{id:guid}/pools")]
    public async Task<IActionResult> CreateQuizPool(Guid id, CreateAssessmentPoolRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var quiz = await dbContext.Quizzes.Include(q => q.QuizQuestions)
            .SingleOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (quiz is null) return NotFound();
        if (!await CanManageCourseAsync(quiz.CourseId, userId.Value, cancellationToken)) return Forbid();
        if (request.QuestionIds.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "At least one question is required." });
        if (request.SelectCount < 1 || request.SelectCount > request.QuestionIds.Count)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Select count must be between 1 and the pool question count." });

        var maxPosition = await dbContext.AssessmentQuestionPools
            .Where(pool => pool.Kind == AssessmentPoolKind.Quiz && pool.AssessmentId == id)
            .MaxAsync(pool => (int?)pool.Position, cancellationToken) ?? 0;
        var pool = new AssessmentQuestionPool
        {
            Id = Guid.NewGuid(),
            Kind = AssessmentPoolKind.Quiz,
            AssessmentId = id,
            Name = request.Name.Trim(),
            Description = request.Description,
            SelectCount = request.SelectCount,
            Position = maxPosition + 1
        };
        dbContext.AssessmentQuestionPools.Add(pool);
        var position = 1;
        foreach (var questionId in request.QuestionIds.Distinct())
        {
            if (!await dbContext.QuestionBankQuestions.AnyAsync(q => q.Id == questionId && q.IsApproved,
                cancellationToken))
                return BadRequest(new ProblemDetails { Status = 400, Title = "One or more pool questions are missing or not approved." });
            dbContext.AssessmentQuestionPoolItems.Add(new AssessmentQuestionPoolItem
            {
                Id = Guid.NewGuid(),
                PoolId = pool.Id,
                QuestionBankQuestionId = questionId,
                MarksOverride = request.MarksOverrides?.GetValueOrDefault(questionId),
                Position = position++
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { pool.Id });
    }

    [HttpGet("exams/{id:guid}/attempts")]
    public async Task<IActionResult> GetExamAttempts(Guid id,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var exam = await dbContext.Exams.Include(e => e.Attempts).ThenInclude(a => a.Student)
            .Include(e => e.Attempts).ThenInclude(a => a.Answers).ThenInclude(a => a.ExamQuestion)
            .ThenInclude(eq => eq.QuestionBankQuestion)
            .SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();
        if (!await CanManageCourseAsync(exam.CourseId, userId.Value, cancellationToken)) return Forbid();
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });
        var attempts = exam.Attempts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<ExamAttemptStatus>(status, true, out var parsedStatus))
            attempts = attempts.Where(a => a.Status == parsedStatus);
        var ordered = attempts.OrderByDescending(a => a.StartedAtUtc).ToList();
        var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).Select(a =>
            new AssessmentAttemptSummary(a.Id, a.StudentUserId,
                $"{a.Student.FirstName} {a.Student.LastName}".Trim(), a.Student.Email,
                a.AttemptNumber, a.Status.ToString(), a.ScorePercent, a.Passed,
                a.TotalMarksObtained, a.TotalMarksAvailable, a.StartedAtUtc,
                a.SubmittedAtUtc, a.GradedAtUtc, a.TimeSpentSeconds,
                a.Answers.Count(answer => answer.GradedAtUtc is null),
                a.Answers.Select(answer => new AssessmentAnswerSummary(
                    answer.Id, answer.ExamQuestionId, answer.ExamQuestion.QuestionBankQuestion.Prompt,
                    answer.ExamQuestion.QuestionBankQuestion.Type.ToString(),
                    answer.SelectedOptionIds.ToList(), answer.TextAnswer, answer.TextResponse,
                    answer.MatchingPairsJson, answer.OrderingJson, answer.CaseResponseJson,
                    answer.IsAutoGraded, answer.IsCorrect, answer.MarksObtained,
                    answer.NegativeMarksApplied, answer.GradingNotes)).ToList())).ToList();
        return Ok(new AssessmentAttemptPage(items, page, pageSize, ordered.Count));
    }

    [HttpGet("exams/{id:guid}/pools")]
    public async Task<IActionResult> GetExamPools(Guid id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var exam = await dbContext.Exams.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();
        if (!await CanManageCourseAsync(exam.CourseId, userId.Value, cancellationToken)) return Forbid();
        var pools = await dbContext.AssessmentQuestionPools.AsNoTracking()
            .Include(pool => pool.Items)
            .Where(pool => pool.Kind == AssessmentPoolKind.Exam && pool.AssessmentId == id)
            .OrderBy(pool => pool.Position)
            .Select(pool => new AssessmentPoolResponse(pool.Id, pool.Name, pool.Description,
                pool.SelectCount, pool.Position, pool.Items.Count))
            .ToListAsync(cancellationToken);
        return Ok(pools);
    }

    [HttpPost("exams/{id:guid}/pools")]
    public async Task<IActionResult> CreateExamPool(Guid id, CreateAssessmentPoolRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var exam = await dbContext.Exams.SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();
        if (!await CanManageCourseAsync(exam.CourseId, userId.Value, cancellationToken)) return Forbid();
        if (request.QuestionIds.Count == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "At least one question is required." });
        if (request.SelectCount < 1 || request.SelectCount > request.QuestionIds.Count)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Select count must be between 1 and the pool question count." });
        var maxPosition = await dbContext.AssessmentQuestionPools
            .Where(pool => pool.Kind == AssessmentPoolKind.Exam && pool.AssessmentId == id)
            .MaxAsync(pool => (int?)pool.Position, cancellationToken) ?? 0;
        var pool = new AssessmentQuestionPool
        {
            Id = Guid.NewGuid(), Kind = AssessmentPoolKind.Exam, AssessmentId = id,
            Name = request.Name.Trim(), Description = request.Description,
            SelectCount = request.SelectCount, Position = maxPosition + 1
        };
        dbContext.AssessmentQuestionPools.Add(pool);
        var position = 1;
        foreach (var questionId in request.QuestionIds.Distinct())
        {
            if (!await dbContext.QuestionBankQuestions.AnyAsync(q => q.Id == questionId && q.IsApproved,
                cancellationToken))
                return BadRequest(new ProblemDetails { Status = 400, Title = "One or more pool questions are missing or not approved." });
            dbContext.AssessmentQuestionPoolItems.Add(new AssessmentQuestionPoolItem
            {
                Id = Guid.NewGuid(), PoolId = pool.Id, QuestionBankQuestionId = questionId,
                MarksOverride = request.MarksOverrides?.GetValueOrDefault(questionId), Position = position++
            });
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(new { pool.Id });
    }

    private static AssessmentAnalytics BuildAnalytics(List<double> scores, int totalAttempts,
        int gradedAttempts, decimal totalMarks, IReadOnlyCollection<AssessmentQuestionAnalytics> questions)
    {
        var average = scores.Count == 0 ? 0 : Math.Round(scores.Average(), 1);
        var passRate = scores.Count == 0 ? 0 : Math.Round(scores.Count(score => score >= 70) * 100d / scores.Count, 1);
        return new AssessmentAnalytics(totalAttempts, gradedAttempts, average, passRate,
            totalMarks, questions);
    }

    private static double AverageScores(IEnumerable<double> first, IEnumerable<double> second)
    {
        var scores = first.Concat(second).ToList();
        return scores.Count == 0 ? 0 : Math.Round(scores.Average(), 1);
    }

    private static string Csv(string value)
    {
        var escaped = value.Replace("\"", "\"\"");
        return escaped.Contains(',') || escaped.Contains('"') || escaped.Contains('\n')
            ? "\"" + escaped + "\"" : escaped;
    }

    private AssessmentSummary MapQuizSummary(Quiz quiz) => new(
        quiz.Id, "Quiz", quiz.Title, quiz.CourseId, quiz.Course.Title,
        quiz.SectionId, quiz.Section?.Title, quiz.LessonId, quiz.Lesson?.Title,
        quiz.QuizQuestions.Count, quiz.QuizQuestions.Sum(q => q.Marks),
        quiz.PassingScorePercent, quiz.TimeLimitMinutes, quiz.MaximumAttempts,
        quiz.Status.ToString(), quiz.AvailableFromUtc, quiz.AvailableUntilUtc,
        quiz.Attempts.Count, quiz.Attempts.Count == 0 ? 0 : Math.Round(quiz.Attempts.Average(a => (double)a.ScorePercent), 1),
        quiz.Attempts.Count(a => a.Status is QuizAttemptStatus.Submitted or QuizAttemptStatus.Graded),
        quiz.CreatedAtUtc, quiz.UpdatedAtUtc);

    private AssessmentSummary MapExamSummary(Exam exam) => new(
        exam.Id, "Exam", exam.Title, exam.CourseId, exam.Course.Title,
        exam.SectionId, exam.Section?.Title, exam.LessonId, exam.Lesson?.Title,
        exam.ExamQuestions.Count, exam.ExamQuestions.Sum(q => q.Marks),
        exam.PassingScorePercent, exam.TimeLimitMinutes == 0 ? null : exam.TimeLimitMinutes,
        exam.MaximumAttempts, exam.Status.ToString(), exam.AvailableFromUtc,
        exam.AvailableUntilUtc == DateTimeOffset.MaxValue ? null : exam.AvailableUntilUtc,
        exam.Attempts.Count, exam.Attempts.Count == 0 ? 0 : Math.Round(exam.Attempts.Average(a => (double)a.ScorePercent), 1),
        exam.Attempts.Count(a => a.Status is ExamAttemptStatus.Submitted or ExamAttemptStatus.AutoSubmitted),
        exam.CreatedAtUtc, exam.UpdatedAtUtc);

    private async Task<HashSet<Guid>> GetManagedCourseIdsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await dbContext.InstructorProfiles.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile is null) return new HashSet<Guid>();
        return await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => a.InstructorProfileId == profile.Id)
            .Select(a => a.CourseId).ToHashSetAsync(cancellationToken);
    }

    private async Task<bool> CanManageCourseAsync(Guid courseId, Guid userId, CancellationToken cancellationToken)
    {
        var ids = await GetManagedCourseIdsAsync(userId, cancellationToken);
        return ids.Contains(courseId);
    }

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;

    public sealed record AssessmentSummary(Guid Id, string Type, string Title, Guid CourseId, string CourseTitle,
        Guid? SectionId, string? SectionTitle, Guid? LessonId, string? LessonTitle,
        int QuestionCount, decimal TotalMarks, int PassingScorePercent, int? TimeLimitMinutes,
        int MaximumAttempts, string Status, DateTimeOffset? AvailableFromUtc, DateTimeOffset? AvailableUntilUtc,
        int AttemptCount, double AverageScore, int RequiringGrading, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

    public sealed record AssessmentPage(IReadOnlyCollection<AssessmentSummary> Items, int Page, int PageSize, int TotalCount);
    public sealed record AssessmentDashboard(int TotalAssessments, int PublishedAssessments, int DraftAssessments,
        int PendingReviews, int TotalAttempts, double AverageScore, int RequiringGrading,
        IReadOnlyCollection<AssessmentSummary> Recent, IReadOnlyCollection<QuestionDifficultySummary> DifficultyStats);
    public sealed record QuestionDifficultySummary(string Difficulty, int Count);
    public sealed record AssessmentQuestionAnalytics(Guid QuestionId, string Prompt, int ResponseCount,
        int CorrectCount, double CorrectPercent);
    public sealed record AssessmentAnalytics(int TotalAttempts, int GradedAttempts, double AverageScore,
        double PassRate, decimal TotalMarks, IReadOnlyCollection<AssessmentQuestionAnalytics> Questions);
    public sealed record AssessmentAttemptSummary(Guid Id, Guid StudentUserId, string StudentName,
        string StudentEmail, int AttemptNumber, string Status, int ScorePercent, bool Passed,
        decimal TotalMarksObtained, decimal TotalMarksAvailable, DateTimeOffset StartedAtUtc,
        DateTimeOffset? SubmittedAtUtc, DateTimeOffset? GradedAtUtc, int TimeSpentSeconds,
        int UngradedAnswerCount, IReadOnlyCollection<AssessmentAnswerSummary> Answers);
    public sealed record AssessmentAnswerSummary(Guid Id, Guid QuestionId, string Prompt, string Type,
        IReadOnlyCollection<Guid> SelectedOptionIds, string? TextAnswer, string? TextResponse,
        string? MatchingPairsJson, string? OrderingJson, string? CaseResponseJson,
        bool IsAutoGraded, bool IsCorrect, decimal MarksObtained,
        decimal? NegativeMarksApplied, string? GradingNotes);
    public sealed record AssessmentAttemptPage(IReadOnlyCollection<AssessmentAttemptSummary> Items,
        int Page, int PageSize, int TotalCount);
    public sealed record GradeQuizAnswerRequest(Guid AnswerId, decimal MarksObtained, string? GradingNotes);
    public sealed record GradeQuizAttemptRequest(IReadOnlyCollection<GradeQuizAnswerRequest> Answers,
        string? GradingNotes);
    public sealed record AssessmentGradeResponse(Guid AttemptId, int ScorePercent, bool Passed,
        decimal TotalMarksObtained, decimal TotalMarksAvailable, string Status);
    public sealed record AssessmentPoolResponse(Guid Id, string Name, string? Description,
        int SelectCount, int Position, int QuestionCount);
    public sealed record CreateAssessmentPoolRequest(string Name, string? Description, int SelectCount,
        IReadOnlyCollection<Guid> QuestionIds, IReadOnlyDictionary<Guid, decimal>? MarksOverrides);
}
