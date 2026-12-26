using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Data.StudyPlanner;
using AlphaMedicalAcademy.Server.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers.StudyPlanner;

[ApiController]
[Route("api/v1/student/study-planner")]
[Authorize]
public sealed class StudyPlannerController(ApplicationDbContext dbContext, ICurrentUserService currentUser, IHubContext<DashboardHub> dashboardHub) : ControllerBase
{
    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions(
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var query = dbContext.StudySessions.AsNoTracking()
            .Where(s => s.StudentUserId == studentId);

        if (startDate.HasValue)
            query = query.Where(s => s.StartAtUtc >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(s => s.EndAtUtc <= endDate.Value);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<StudySessionStatus>(status, true, out var statusEnum))
            query = query.Where(s => s.Status == statusEnum);

        var sessions = await query
            .Include(s => s.Course)
            .OrderBy(s => s.StartAtUtc)
            .Select(s => new StudySessionResponse(
                s.Id,
                s.Title,
                s.CourseId,
                s.Course != null ? s.Course.Title : null,
                s.StartAtUtc,
                s.EndAtUtc,
                s.DurationMinutes,
                s.Type.ToString(),
                s.Status.ToString(),
                s.Notes,
                s.CompletedAtUtc,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(sessions);
    }

    [HttpGet("sessions/{id:guid}")]
    public async Task<IActionResult> GetSession(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var session = await dbContext.StudySessions.AsNoTracking()
            .Where(s => s.Id == id && s.StudentUserId == studentId)
            .Include(s => s.Course)
            .Select(s => new StudySessionResponse(
                s.Id,
                s.Title,
                s.CourseId,
                s.Course != null ? s.Course.Title : null,
                s.StartAtUtc,
                s.EndAtUtc,
                s.DurationMinutes,
                s.Type.ToString(),
                s.Status.ToString(),
                s.Notes,
                s.CompletedAtUtc,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null) return NotFound();
        return Ok(session);
    }

    [HttpPost("sessions")]
    public async Task<IActionResult> CreateSession([FromBody] CreateStudySessionRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Title)) return BadRequest(new { error = "Title is required." });
        if (request.StartAtUtc >= request.EndAtUtc) return BadRequest(new { error = "End time must be after start time." });
        if (!Enum.TryParse<StudySessionType>(request.Type, true, out var type)) return BadRequest(new { error = "Invalid session type." });

        var duration = (int)Math.Round((request.EndAtUtc - request.StartAtUtc).TotalMinutes);

        var session = new StudySession
        {
            StudentUserId = studentId,
            CourseId = request.CourseId,
            Title = request.Title.Trim(),
            StartAtUtc = request.StartAtUtc,
            EndAtUtc = request.EndAtUtc,
            DurationMinutes = duration,
            Type = type,
            Status = StudySessionStatus.Planned,
            Notes = request.Notes?.Trim()
        };

        dbContext.StudySessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        await BroadcastStudySessionChanged(studentId, cancellationToken);

        var response = await dbContext.StudySessions.AsNoTracking()
            .Where(s => s.Id == session.Id)
            .Include(s => s.Course)
            .Select(s => new StudySessionResponse(
                s.Id,
                s.Title,
                s.CourseId,
                s.Course != null ? s.Course.Title : null,
                s.StartAtUtc,
                s.EndAtUtc,
                s.DurationMinutes,
                s.Type.ToString(),
                s.Status.ToString(),
                s.Notes,
                s.CompletedAtUtc,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .FirstAsync(cancellationToken);

        return CreatedAtAction(nameof(GetSession), new { id = session.Id }, response);
    }

    [HttpPut("sessions/{id:guid}")]
    public async Task<IActionResult> UpdateSession(Guid id, [FromBody] UpdateStudySessionRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var session = await dbContext.StudySessions.FirstOrDefaultAsync(s => s.Id == id && s.StudentUserId == studentId, cancellationToken);
        if (session is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.Title))
            session.Title = request.Title.Trim();

        if (request.CourseId.HasValue)
            session.CourseId = request.CourseId.Value;

        if (request.StartAtUtc.HasValue)
            session.StartAtUtc = request.StartAtUtc.Value;

        if (request.EndAtUtc.HasValue)
            session.EndAtUtc = request.EndAtUtc.Value;

        if (request.StartAtUtc.HasValue || request.EndAtUtc.HasValue)
        {
            if (session.StartAtUtc >= session.EndAtUtc) return BadRequest(new { error = "End time must be after start time." });
            session.DurationMinutes = (int)Math.Round((session.EndAtUtc - session.StartAtUtc).TotalMinutes);
        }

        if (!string.IsNullOrWhiteSpace(request.Type) && Enum.TryParse<StudySessionType>(request.Type, true, out var type))
            session.Type = type;

        if (request.Notes != null)
            session.Notes = request.Notes.Trim();

        if (!string.IsNullOrWhiteSpace(request.Status) && Enum.TryParse<StudySessionStatus>(request.Status, true, out var status))
            session.Status = status;

        session.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        await BroadcastStudySessionChanged(studentId, cancellationToken);

        var response = await dbContext.StudySessions.AsNoTracking()
            .Where(s => s.Id == id)
            .Include(s => s.Course)
            .Select(s => new StudySessionResponse(
                s.Id,
                s.Title,
                s.CourseId,
                s.Course != null ? s.Course.Title : null,
                s.StartAtUtc,
                s.EndAtUtc,
                s.DurationMinutes,
                s.Type.ToString(),
                s.Status.ToString(),
                s.Notes,
                s.CompletedAtUtc,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .FirstAsync(cancellationToken);

        return Ok(response);
    }

    [HttpDelete("sessions/{id:guid}")]
    public async Task<IActionResult> DeleteSession(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var session = await dbContext.StudySessions.FirstOrDefaultAsync(s => s.Id == id && s.StudentUserId == studentId, cancellationToken);
        if (session is null) return NotFound();

        dbContext.StudySessions.Remove(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        await BroadcastStudySessionChanged(studentId, cancellationToken);
        return NoContent();
    }

    [HttpPost("sessions/{id:guid}/complete")]
    public async Task<IActionResult> CompleteSession(Guid id, [FromBody] CompleteSessionRequest? request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var session = await dbContext.StudySessions.FirstOrDefaultAsync(s => s.Id == id && s.StudentUserId == studentId, cancellationToken);
        if (session is null) return NotFound();

        session.Status = StudySessionStatus.Completed;
        session.CompletedAtUtc = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(request?.Notes))
            session.Notes = (session.Notes ?? "") + "\n\nCompletion notes: " + request.Notes.Trim();

        session.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        await BroadcastStudySessionChanged(studentId, cancellationToken);

        var response = await dbContext.StudySessions.AsNoTracking()
            .Where(s => s.Id == id)
            .Include(s => s.Course)
            .Select(s => new StudySessionResponse(
                s.Id,
                s.Title,
                s.CourseId,
                s.Course != null ? s.Course.Title : null,
                s.StartAtUtc,
                s.EndAtUtc,
                s.DurationMinutes,
                s.Type.ToString(),
                s.Status.ToString(),
                s.Notes,
                s.CompletedAtUtc,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .FirstAsync(cancellationToken);

        return Ok(response);
    }

    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var plans = await dbContext.StudyPlans.AsNoTracking()
            .Where(p => p.StudentUserId == studentId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new StudyPlanResponse(
                p.Id,
                p.Name,
                p.Description,
                p.StartDate,
                p.EndDate,
                p.TargetMinutesPerWeek,
                p.CreatedAtUtc,
                p.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(plans);
    }

    [HttpGet("plans/{id:guid}")]
    public async Task<IActionResult> GetPlan(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var plan = await dbContext.StudyPlans.AsNoTracking()
            .Where(p => p.Id == id && p.StudentUserId == studentId)
            .Select(p => new StudyPlanResponse(
                p.Id,
                p.Name,
                p.Description,
                p.StartDate,
                p.EndDate,
                p.TargetMinutesPerWeek,
                p.CreatedAtUtc,
                p.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (plan is null) return NotFound();
        return Ok(plan);
    }

    [HttpPost("plans")]
    public async Task<IActionResult> CreatePlan([FromBody] CreateStudyPlanRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Name)) return BadRequest(new { error = "Name is required." });
        if (request.StartDate >= request.EndDate) return BadRequest(new { error = "End date must be after start date." });
        if (request.TargetMinutesPerWeek < 15 || request.TargetMinutesPerWeek > 10080) return BadRequest(new { error = "Target must be between 15 and 10080 minutes per week." });

        var plan = new StudyPlan
        {
            StudentUserId = studentId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            TargetMinutesPerWeek = request.TargetMinutesPerWeek
        };

        dbContext.StudyPlans.Add(plan);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new StudyPlanResponse(
            plan.Id,
            plan.Name,
            plan.Description,
            plan.StartDate,
            plan.EndDate,
            plan.TargetMinutesPerWeek,
            plan.CreatedAtUtc,
            plan.UpdatedAtUtc);

        return CreatedAtAction(nameof(GetPlan), new { id = plan.Id }, response);
    }

    [HttpPut("plans/{id:guid}")]
    public async Task<IActionResult> UpdatePlan(Guid id, [FromBody] UpdateStudyPlanRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var plan = await dbContext.StudyPlans.FirstOrDefaultAsync(p => p.Id == id && p.StudentUserId == studentId, cancellationToken);
        if (plan is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(request.Name))
            plan.Name = request.Name.Trim();

        if (request.Description != null)
            plan.Description = request.Description.Trim();

        if (request.StartDate.HasValue)
            plan.StartDate = request.StartDate.Value;

        if (request.EndDate.HasValue)
            plan.EndDate = request.EndDate.Value;

        if (request.StartDate.HasValue || request.EndDate.HasValue)
        {
            if (plan.StartDate >= plan.EndDate) return BadRequest(new { error = "End date must be after start date." });
        }

        if (request.TargetMinutesPerWeek.HasValue)
        {
            if (request.TargetMinutesPerWeek < 15 || request.TargetMinutesPerWeek > 10080) return BadRequest(new { error = "Target must be between 15 and 10080 minutes per week." });
            plan.TargetMinutesPerWeek = request.TargetMinutesPerWeek.Value;
        }

        plan.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new StudyPlanResponse(
            plan.Id,
            plan.Name,
            plan.Description,
            plan.StartDate,
            plan.EndDate,
            plan.TargetMinutesPerWeek,
            plan.CreatedAtUtc,
            plan.UpdatedAtUtc);

        return Ok(response);
    }

    [HttpDelete("plans/{id:guid}")]
    public async Task<IActionResult> DeletePlan(Guid id, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var plan = await dbContext.StudyPlans.FirstOrDefaultAsync(p => p.Id == id && p.StudentUserId == studentId, cancellationToken);
        if (plan is null) return NotFound();

        dbContext.StudyPlans.Remove(plan);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("schedule/weekly")]    public async Task<IActionResult> GetWeeklySchedule([FromQuery] DateTimeOffset weekStart, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var weekEnd = weekStart.AddDays(7);

        var sessions = await dbContext.StudySessions.AsNoTracking()
            .Where(s => s.StudentUserId == studentId
                && s.StartAtUtc >= weekStart
                && s.StartAtUtc < weekEnd)
            .Include(s => s.Course)
            .OrderBy(s => s.StartAtUtc)
            .Select(s => new StudySessionResponse(
                s.Id,
                s.Title,
                s.CourseId,
                s.Course != null ? s.Course.Title : null,
                s.StartAtUtc,
                s.EndAtUtc,
                s.DurationMinutes,
                s.Type.ToString(),
                s.Status.ToString(),
                s.Notes,
                s.CompletedAtUtc,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        var sessionsByDay = sessions
            .GroupBy(s => (int)s.StartAtUtc.DayOfWeek)
            .ToDictionary(g => g.Key, g => g.ToList());

        var totalPlanned = sessions.Sum(s => s.DurationMinutes);
        var totalCompleted = sessions.Where(s => s.Status == "Completed").Sum(s => s.DurationMinutes);

        return Ok(new WeeklyScheduleResponse(
            weekStart,
            weekEnd,
            totalPlanned,
            totalCompleted,
            sessionsByDay));
    }

    [HttpGet("analytics")]
    public async Task<IActionResult> GetAnalytics(CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var sessions = await dbContext.StudySessions.AsNoTracking()
            .Where(s => s.StudentUserId == studentId)
            .ToListAsync(cancellationToken);

        var totalSessions = sessions.Count;
        var totalPlannedMinutes = sessions.Sum(s => s.DurationMinutes);
        var totalCompletedMinutes = sessions.Where(s => s.Status == StudySessionStatus.Completed).Sum(s => s.DurationMinutes);
        var completionRate = totalPlannedMinutes > 0 ? (double)totalCompletedMinutes / totalPlannedMinutes : 0;
        var averageSessionLength = totalSessions > 0 ? totalPlannedMinutes / (double)totalSessions : 0;

        var sessionsByType = sessions
            .GroupBy(s => s.Type)
            .ToDictionary(g => g.Key.ToString(), g => g.Count());

        var minutesByCourse = sessions
            .Where(s => s.CourseId.HasValue)
            .GroupBy(s => s.CourseId!.Value)
            .Select(g => new { CourseId = g.Key, Minutes = g.Sum(s => s.DurationMinutes) })
            .ToDictionary(x => x.CourseId.ToString(), x => x.Minutes);

        // Calculate streaks
        var completedDates = sessions
            .Where(s => s.Status == StudySessionStatus.Completed && s.CompletedAtUtc.HasValue)
            .Select(s => s.CompletedAtUtc!.Value.Date)
            .Distinct()
            .OrderByDescending(d => d)
            .ToList();

        var currentStreak = 0;
        var longestStreak = 0;
        var cursor = DateTimeOffset.UtcNow.Date;

        if (completedDates.Contains(cursor))
        {
            currentStreak = 1;
            cursor = cursor.AddDays(-1);
        }
        else if (completedDates.Contains(cursor.AddDays(-1)))
        {
            currentStreak = 0;
            cursor = cursor.AddDays(-1);
        }
        else
        {
            cursor = cursor.AddDays(-1);
        }

        while (completedDates.Contains(cursor))
        {
            currentStreak++;
            cursor = cursor.AddDays(-1);
        }

        // Longest streak
        var tempStreak = 0;
        var prevDate = (DateTimeOffset?)null;
        foreach (var date in completedDates.OrderBy(d => d))
        {
            if (prevDate.HasValue && date == prevDate.Value.AddDays(1))
            {
                tempStreak++;
            }
            else
            {
                tempStreak = 1;
            }
            longestStreak = Math.Max(longestStreak, tempStreak);
            prevDate = date;
        }

        return Ok(new StudyAnalyticsResponse(
            totalSessions,
            totalPlannedMinutes,
            totalCompletedMinutes,
            completionRate,
            averageSessionLength,
            longestStreak,
            currentStreak,
            sessionsByType,
            minutesByCourse));
    }

    [HttpPost("plans/{id:guid}/generate-schedule")]
    public async Task<IActionResult> GenerateSmartSchedule(Guid id, [FromBody] SmartSchedulePreferences request, CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var plan = await dbContext.StudyPlans.FirstOrDefaultAsync(p => p.Id == id && p.StudentUserId == studentId, cancellationToken);
        if (plan is null) return NotFound();

        if (request.PreferredDays.Count == 0) return BadRequest(new { error = "At least one preferred day must be selected." });
        var startTime = TimeSpan.Parse(request.PreferredStartTime);
        var endTime = TimeSpan.Parse(request.PreferredEndTime);
        if (startTime >= endTime) return BadRequest(new { error = "End time must be after start time." });
        if (request.MaxSessionMinutes < request.MinSessionMinutes) return BadRequest(new { error = "Max session minutes must be >= min session minutes." });

        var generatedSessions = new List<StudySession>();
        var currentDate = plan.StartDate > DateTimeOffset.UtcNow.Date ? plan.StartDate : DateTimeOffset.UtcNow.Date;
        var weekCount = 0;
        var maxWeeks = (plan.EndDate - currentDate).Days / 7 + 1;
        var targetMinutesPerWeek = plan.TargetMinutesPerWeek;

        while (currentDate <= plan.EndDate && weekCount < maxWeeks)
        {
            var weekStart = currentDate;
            var weekEnd = weekStart.AddDays(7);
            var remainingMinutes = targetMinutesPerWeek;

            foreach (var dayOfWeek in request.PreferredDays.OrderBy(d => d))
            {
                if (remainingMinutes <= 0) break;

                var sessionDate = weekStart.AddDays(((dayOfWeek - (int)weekStart.DayOfWeek + 7) % 7));
                if (sessionDate > plan.EndDate || sessionDate < DateTimeOffset.UtcNow.Date) continue;

                var sessionMinutes = Math.Min(request.MaxSessionMinutes, remainingMinutes);
                if (sessionMinutes < request.MinSessionMinutes) sessionMinutes = request.MinSessionMinutes;
                if (sessionMinutes > remainingMinutes) sessionMinutes = remainingMinutes;

                var sessionStartTime = TimeSpan.Parse(request.PreferredStartTime);
                var sessionEndTime = sessionStartTime.Add(TimeSpan.FromMinutes(sessionMinutes + request.BreakMinutes));

                var session = new StudySession
                {
                    StudentUserId = studentId,
                    CourseId = null,
                    Title = $"Study Session ({plan.Name})",
                    StartAtUtc = sessionDate.Date + sessionStartTime,
                    EndAtUtc = sessionDate.Date + sessionEndTime,
                    DurationMinutes = sessionMinutes,
                    Type = StudySessionType.Study,
                    Status = StudySessionStatus.Planned,
                    Notes = $"Auto-generated from plan: {plan.Name}"
                };

                dbContext.StudySessions.Add(session);
                generatedSessions.Add(session);
                remainingMinutes -= sessionMinutes;
            }

            currentDate = currentDate.AddDays(7);
            weekCount++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        await BroadcastStudySessionChanged(studentId, cancellationToken);

        var response = generatedSessions
            .Select(s => new StudySessionResponse(
                s.Id,
                s.Title,
                s.CourseId,
                null,
                s.StartAtUtc,
                s.EndAtUtc,
                s.DurationMinutes,
                s.Type.ToString(),
                s.Status.ToString(),
                s.Notes,
                s.CompletedAtUtc,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .ToList();

        return Ok(response);
    }

    private async Task BroadcastStudySessionChanged(Guid studentId, CancellationToken ct)
    {
        await dashboardHub.Clients.Group(DashboardHub.UserGroup(studentId)).SendAsync(
            "dashboardUpdated",
            new { type = "studySessionChanged", studentId },
            ct);
    }
}

public sealed record StudySessionResponse(
    Guid Id,
    string Title,
    Guid? CourseId,
    string? CourseTitle,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    int DurationMinutes,
    string Type,
    string Status,
    string? Notes,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record CreateStudySessionRequest(
    string Title,
    Guid? CourseId,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    string Type,
    string? Notes);

public sealed record UpdateStudySessionRequest(
    string? Title,
    Guid? CourseId,
    DateTimeOffset? StartAtUtc,
    DateTimeOffset? EndAtUtc,
    string? Type,
    string? Notes,
    string? Status);

public sealed record CompleteSessionRequest(string? Notes);

public sealed record StudyPlanResponse(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    int TargetMinutesPerWeek,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record CreateStudyPlanRequest(
    string Name,
    string? Description,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    int TargetMinutesPerWeek);

public sealed record UpdateStudyPlanRequest(
    string? Name,
    string? Description,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    int? TargetMinutesPerWeek);

public sealed record WeeklyScheduleResponse(
    DateTimeOffset WeekStart,
    DateTimeOffset WeekEnd,
    int TotalPlannedMinutes,
    int TotalCompletedMinutes,
    IReadOnlyDictionary<int, List<StudySessionResponse>> SessionsByDay);

public sealed record StudyAnalyticsResponse(
    int TotalSessions,
    int TotalPlannedMinutes,
    int TotalCompletedMinutes,
    double CompletionRate,
    double AverageSessionLength,
    int LongestStreakDays,
    int CurrentStreakDays,
    IReadOnlyDictionary<string, int> SessionsByType,
    IReadOnlyDictionary<string, int> MinutesByCourse);

public sealed record SmartSchedulePreferences(
    List<int> PreferredDays,
    string PreferredStartTime,
    string PreferredEndTime,
    int MaxSessionMinutes,
    int MinSessionMinutes,
    int BreakMinutes,
    bool IncludeWeekends);