using System.Security.Claims;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/exams")]
[Authorize(Roles = "SuperAdministrator,Administrator,AcademicManager")]
public sealed class ExamResultsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("{id:guid}/attempts")]
    public async Task<IActionResult> ListAttempts(
        Guid id,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Invalid pagination." });

        var query = dbContext.ExamAttempts.AsNoTracking()
            .Include(a => a.Student)
            .Where(a => a.ExamId == id)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ExamAttemptStatus>(status, out var statusValue))
            query = query.Where(a => a.Status == statusValue);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.StartedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AdminExamAttemptResponse(
                a.Id,
                a.StudentUserId,
                a.Student.FirstName + " " + a.Student.LastName,
                a.Student.Email,
                a.AttemptNumber,
                a.Status.ToString(),
                a.ScorePercent,
                a.Passed,
                a.TotalMarksObtained,
                a.TotalMarksAvailable,
                a.StartedAtUtc,
                a.SubmittedAtUtc,
                a.GradedAtUtc,
                a.TimeSpentSeconds))
            .ToListAsync(cancellationToken);

        return Ok(new { Items = items, Page = page, PageSize = pageSize, TotalCount = totalCount });
    }

    [HttpPut("{id:guid}/attempts/{attemptId:guid}/grade")]
    public async Task<IActionResult> GradeAttempt(Guid id, Guid attemptId, [FromBody] GradeExamRequest request, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var attempt = await dbContext.ExamAttempts
            .Include(a => a.Answers)
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamId == id, cancellationToken);
        if (attempt is null) return NotFound();
        if (attempt.Status is not (ExamAttemptStatus.Submitted or ExamAttemptStatus.Graded or ExamAttemptStatus.AutoSubmitted))
            return BadRequest(new ProblemDetails { Status = 400, Title = "Attempt has not been submitted yet." });

        var exam = await dbContext.Exams.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (exam is null) return NotFound();

        if (request.Answers is not null)
        {
            foreach (var graded in request.Answers)
            {
                var answer = attempt.Answers.FirstOrDefault(a => a.Id == graded.ExamAnswerId);
                if (answer is null) continue;
                answer.MarksObtained = graded.MarksObtained;
                answer.GradingNotes = graded.GradingNotes;
                answer.IsAutoGraded = false;
                answer.IsCorrect = graded.MarksObtained > 0;
                answer.GradedAtUtc = DateTimeOffset.UtcNow;
                answer.GradedByUserId = userId;
            }
        }

        attempt.TotalMarksObtained = attempt.Answers.Sum(a => a.MarksObtained) - attempt.Answers.Sum(a => a.NegativeMarksApplied ?? 0);
        attempt.TotalMarksAvailable = await dbContext.ExamQuestions.Where(eq => eq.ExamId == id).SumAsync(eq => eq.Marks, cancellationToken);
        attempt.ScorePercent = attempt.TotalMarksAvailable > 0
            ? (int)Math.Round((double)attempt.TotalMarksObtained / (double)attempt.TotalMarksAvailable * 100)
            : 0;
        attempt.Passed = attempt.ScorePercent >= exam.PassingScorePercent;
        attempt.Status = ExamAttemptStatus.Graded;
        attempt.GradedAtUtc = DateTimeOffset.UtcNow;
        attempt.GradedByUserId = userId;
        attempt.GradingNotes = request.GradingNotes;

        dbContext.ExamAuditEvents.Add(new ExamAuditEvent
        {
            Id = Guid.NewGuid(),
            AttemptId = attemptId,
            EventType = ExamAuditEventType.AttemptGraded,
            TimestampUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            attempt.Id,
            attempt.ScorePercent,
            attempt.Passed,
            attempt.TotalMarksObtained,
            attempt.TotalMarksAvailable,
            attempt.Status
        });
    }

    [HttpGet("{id:guid}/attempts/{attemptId:guid}/events")]
    public async Task<IActionResult> ListEvents(Guid id, Guid attemptId, CancellationToken cancellationToken)
    {
        var attempt = await dbContext.ExamAttempts.AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == attemptId && a.ExamId == id, cancellationToken);
        if (attempt is null) return NotFound();

        var events = await dbContext.ExamAuditEvents.AsNoTracking()
            .Where(e => e.AttemptId == attemptId)
            .OrderBy(e => e.TimestampUtc)
            .Select(e => new
            {
                e.Id,
                e.EventType,
                e.TimestampUtc,
                e.DetailsJson,
                e.IpAddress
            })
            .ToListAsync(cancellationToken);

        return Ok(events);
    }

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
}

public sealed record AdminExamAttemptResponse(
    Guid Id,
    Guid StudentUserId,
    string StudentName,
    string StudentEmail,
    int AttemptNumber,
    string Status,
    int ScorePercent,
    bool Passed,
    decimal TotalMarksObtained,
    decimal TotalMarksAvailable,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? SubmittedAtUtc,
    DateTimeOffset? GradedAtUtc,
    int TimeSpentSeconds);