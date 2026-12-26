using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.DTOs;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/student")]
[Authorize]
public sealed class StudentDashboardController : ControllerBase
{
    private readonly IDashboardQueryService _dashboardQueryService;
    private readonly ICurrentUserService _currentUser;
    private readonly ApplicationDbContext _dbContext;
    private readonly IHubContext<DashboardHub> _dashboardHub;

    public StudentDashboardController(IDashboardQueryService dashboardQueryService, ICurrentUserService currentUser, ApplicationDbContext dbContext, IHubContext<DashboardHub> dashboardHub)
    {
        _dashboardQueryService = dashboardQueryService;
        _currentUser = currentUser;
        _dbContext = dbContext;
        _dashboardHub = dashboardHub;
    }

    [HttpGet("summary")]
    [ProducesResponseType<StudentDashboardSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentDashboardSummaryDto>> GetSummary(CancellationToken ct)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var summary = await _dashboardQueryService.GetDashboardSummaryAsync(studentId, ct);
        if (summary != null) return Ok(StudentDashboardSummaryDto.FromEntity(summary));

        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == studentId, ct);
        return Ok(new StudentDashboardSummaryDto
        {
            StudentUserId = studentId,
            FirstName = user?.FirstName ?? string.Empty,
            LastName = user?.LastName ?? string.Empty,
            Email = user?.Email ?? string.Empty,
            TimeZone = user?.TimeZone ?? "UTC",
        });
    }

    [HttpGet("library")]
    [ProducesResponseType<PagedResult<StudentLibraryResourceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentLibraryResourceDto>>> GetLibrary(
        [FromQuery] string? search = null,
        [FromQuery] string? resourceType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var normalizedSearch = search?.Trim();
        var normalizedType = resourceType?.Trim();
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 100);

        var enrolledCourseIds = await _dbContext.Enrollments.AsNoTracking()
            .Where(enrollment =>
                enrollment.StudentUserId == studentId
                && (enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Completed))
            .Select(enrollment => enrollment.CourseId)
            .Distinct()
            .ToListAsync(ct);

        var query = _dbContext.EducationalResources.AsNoTracking()
            .Where(resource =>
                resource.Lesson.Section.Course.Status == CourseStatus.Published
                && enrolledCourseIds.Contains(resource.Lesson.Section.CourseId)
                && (resource.AccessLevel == ResourceAccessLevel.Public
                    || resource.AccessLevel == ResourceAccessLevel.EnrolledStudents)
                && (resource.IsDownloadable || resource.IsPreviewable));

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(resource =>
                EF.Functions.Like(resource.Title, $"%{normalizedSearch}%")
                || EF.Functions.Like(resource.Description, $"%{normalizedSearch}%")
                || EF.Functions.Like(resource.OriginalFileName ?? string.Empty, $"%{normalizedSearch}%")
                || EF.Functions.Like(resource.Lesson.Title, $"%{normalizedSearch}%")
                || EF.Functions.Like(resource.Lesson.Section.Course.Title, $"%{normalizedSearch}%"));
        }

        if (!string.IsNullOrWhiteSpace(normalizedType))
        {
            if (Enum.TryParse<ResourceType>(normalizedType, true, out var parsedType))
            {
                query = query.Where(resource => resource.ResourceType == parsedType);
            }
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(resource => resource.CreatedAtUtc)
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .Select(resource => new StudentLibraryResourceDto
            {
                Id = resource.Id,
                Title = resource.Title,
                Description = resource.Description,
                OriginalFileName = resource.OriginalFileName,
                ContentType = resource.ContentType,
                FileSizeBytes = resource.FileSizeBytes,
                ExternalUrl = resource.ExternalUrl,
                ResourceType = resource.ResourceType.ToString(),
                IsDownloadable = resource.IsDownloadable,
                IsPreviewable = resource.IsPreviewable,
                CourseId = resource.Lesson.Section.CourseId,
                CourseTitle = resource.Lesson.Section.Course.Title,
                LessonId = resource.LessonId,
                LessonTitle = resource.Lesson.Title,
                CreatedAtUtc = resource.CreatedAtUtc,
            })
            .ToListAsync(ct);

        var result = PagedResult<StudentLibraryResourceDto>.Create(
            items,
            totalCount,
            new PaginationParams { Page = safePage, PageSize = safePageSize });
        return Ok(result);
    }

    [HttpGet("course-progress")]
    [ProducesResponseType<PagedResult<StudentCourseProgressDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentCourseProgressDto>>> GetCourseProgress(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var pagination = new PaginationParams { Page = page, PageSize = pageSize, SortBy = sortBy, SortDirection = sortDirection };
        var result = await _dashboardQueryService.GetCourseProgressAsync(studentId, pagination, ct);
        var dtoItems = result.Items.Select(StudentCourseProgressDto.FromEntity).ToList();
        return Ok(PagedResult<StudentCourseProgressDto>.Create(dtoItems, result.TotalCount, pagination));
    }

    [HttpGet("upcoming-activity")]
    [ProducesResponseType<PagedResult<StudentUpcomingActivityDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentUpcomingActivityDto>>> GetUpcomingActivity(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        [FromQuery] int days = 30,
        [FromQuery] Data.ActivityUrgency? urgency = null,
        [FromQuery] string? activityType = null,
        [FromQuery] Guid? courseId = null,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var query = new UpcomingActivityQueryParams
        {
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Days = days,
            Urgency = urgency,
            ActivityType = activityType,
            CourseId = courseId,
        };
        var result = await _dashboardQueryService.GetUpcomingActivityAsync(studentId, query, ct);
        var dtoItems = result.Items.Select(StudentUpcomingActivityDto.FromEntity).ToList();
        var pagination = query.ToPaginationParams();
        return Ok(PagedResult<StudentUpcomingActivityDto>.Create(dtoItems, result.TotalCount, pagination));
    }

    [HttpGet("schedule")]
    [ProducesResponseType<PagedResult<StudentScheduleItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentScheduleItemDto>>> GetSchedule(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        [FromQuery] string? itemType = null,
        [FromQuery] Guid? courseId = null,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var query = new ScheduleQueryParams
        {
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDirection = sortDirection,
            From = from,
            To = to,
            ItemType = itemType,
            CourseId = courseId,
        };
        var result = await _dashboardQueryService.GetScheduleAsync(studentId, query, ct);
        var dtoItems = result.Items.Select(StudentScheduleItemDto.FromEntity).ToList();
        var pagination = query.ToPaginationParams();
        return Ok(PagedResult<StudentScheduleItemDto>.Create(dtoItems, result.TotalCount, pagination));
    }

    [HttpGet("notifications/preview")]
    [ProducesResponseType<StudentNotificationPreviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentNotificationPreviewDto>> GetNotificationPreview(CancellationToken ct)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var preview = await _dashboardQueryService.GetNotificationPreviewAsync(studentId, ct);
        if (preview == null) return NotFound();
        return Ok(StudentNotificationPreviewDto.FromEntity(preview));
    }

    [HttpGet("reminders")]
    [ProducesResponseType<PagedResult<StudentReminderDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentReminderDto>>> GetReminders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        [FromQuery] Data.ReminderSeverity? severity = null,
        [FromQuery] string? reminderType = null,
        [FromQuery] Guid? courseId = null,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var query = new RemindersQueryParams
        {
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Severity = severity,
            ReminderType = reminderType,
            CourseId = courseId,
        };
        var result = await _dashboardQueryService.GetRemindersAsync(studentId, query, ct);
        var dtoItems = result.Items.Select(StudentReminderDto.FromEntity).ToList();
        var pagination = query.ToPaginationParams();
        return Ok(PagedResult<StudentReminderDto>.Create(dtoItems, result.TotalCount, pagination));
    }

    [HttpGet("recent-activity")]
    [ProducesResponseType<PagedResult<StudentRecentActivityDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentRecentActivityDto>>> GetRecentActivity(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        [FromQuery] int limit = 20,
        [FromQuery] string? activityType = null,
        [FromQuery] Guid? courseId = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var query = new RecentActivityQueryParams
        {
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Limit = limit,
            ActivityType = activityType,
            CourseId = courseId,
            From = from,
            To = to,
        };
        var result = await _dashboardQueryService.GetRecentActivityAsync(studentId, query, ct);
        var dtoItems = result.Items.Select(StudentRecentActivityDto.FromEntity).ToList();
        var pagination = query.ToPaginationParams();
        return Ok(PagedResult<StudentRecentActivityDto>.Create(dtoItems, result.TotalCount, pagination));
    }

    [HttpGet("learning-analytics")]
    [ProducesResponseType<PagedResult<StudentLearningAnalyticsDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentLearningAnalyticsDto>>> GetLearningAnalytics(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        [FromQuery] int weeks = 12,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var query = new LearningAnalyticsQueryParams
        {
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Weeks = weeks,
        };
        var result = await _dashboardQueryService.GetLearningAnalyticsAsync(studentId, query, ct);
        var dtoItems = result.Items.Select(StudentLearningAnalyticsDto.FromEntity).ToList();
        var pagination = query.ToPaginationParams();
        return Ok(PagedResult<StudentLearningAnalyticsDto>.Create(dtoItems, result.TotalCount, pagination));
    }

    [HttpGet("calendar")]
    [ProducesResponseType<AcademicCalendarDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AcademicCalendarDto>> GetAcademicCalendar(
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var calendar = await _dashboardQueryService.GetAcademicCalendarAsync(studentId, from, to, ct);
        return Ok(calendar);
    }

    [HttpGet("bookmarks")]
    [ProducesResponseType<PagedResult<StudentBookmarkDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentBookmarkDto>>> GetBookmarks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDirection = null,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var pagination = new PaginationParams { Page = page, PageSize = pageSize, SortBy = sortBy, SortDirection = sortDirection };
        var result = await _dashboardQueryService.GetBookmarksAsync(studentId, pagination, ct);
        var dtoItems = result.Items.Select(StudentBookmarkDto.FromEntity).ToList();
        return Ok(PagedResult<StudentBookmarkDto>.Create(dtoItems, result.TotalCount, pagination));
    }

    [HttpPost("bookmarks")]
    [ProducesResponseType<StudentBookmarkDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StudentBookmarkDto>> CreateBookmark(
        [FromBody] CreateBookmarkRequest request,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        if (request.LessonId == Guid.Empty) return BadRequest(new ProblemDetails { Status = 400, Title = "LessonId is required." });

        var bookmark = await _dashboardQueryService.CreateBookmarkAsync(studentId, request, ct);
        var dto = StudentBookmarkDto.FromEntity(bookmark);
        return CreatedAtAction(nameof(GetBookmarks), new { id = dto.Id }, dto);
    }

    [HttpDelete("bookmarks/{bookmarkId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteBookmark(Guid bookmarkId, CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var deleted = await _dashboardQueryService.DeleteBookmarkAsync(studentId, bookmarkId, ct);
        if (!deleted) return NotFound();
        return NoContent();
    }

    [HttpPut("notifications/{notificationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkNotificationRead(Guid notificationId, CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var userId)) return Unauthorized();
        var notification = await _dbContext.InAppNotifications.SingleOrDefaultAsync(
            item => item.Id == notificationId && item.RecipientUserId == userId, ct);
        if (notification is null) return NotFound();
        notification.ReadAtUtc ??= DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut("notifications/read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllNotificationsRead(CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var userId)) return Unauthorized();
        var unread = await _dbContext.InAppNotifications
            .Where(item => item.RecipientUserId == userId && item.ReadAtUtc == null && !item.IsArchived)
            .ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;
        foreach (var notification in unread) notification.ReadAtUtc = now;
        await _dbContext.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut("reminders/{reminderId:guid}/snooze")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SnoozeReminder(Guid reminderId, [FromBody] SnoozeReminderRequest request, CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var reminder = await _dbContext.StudentReminders.SingleOrDefaultAsync(
            item => item.ReferenceId == reminderId && item.StudentUserId == studentId, ct);
        if (reminder is null) return NotFound();
        reminder.DueAtUtc = DateTimeOffset.UtcNow.AddMinutes(request.SnoozeMinutes > 0 ? request.SnoozeMinutes : 15);
        await _dbContext.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("course-progress/{courseId:guid}/detail")]
    [ProducesResponseType<CourseProgressDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseProgressDetailDto>> GetCourseProgressDetail(Guid courseId, CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var detail = await _dashboardQueryService.GetCourseProgressDetailAsync(studentId, courseId, ct);
        if (detail == null) return NotFound();
        return Ok(detail);
    }

    [HttpGet("course-progress/{courseId:guid}/resume")]
    [ProducesResponseType<ResumeLessonDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResumeLessonDto>> GetNextLessonToResume(Guid courseId, CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var lesson = await _dashboardQueryService.GetNextLessonToResumeAsync(studentId, courseId, ct);
        if (lesson == null) return NotFound();
        return Ok(lesson);
    }

    [HttpGet("study-planner/summary")]
    [ProducesResponseType<StudyPlannerDashboardSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudyPlannerDashboardSummaryDto>> GetStudyPlannerSummary(CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var summary = await _dashboardQueryService.GetStudyPlannerSummaryAsync(studentId, ct);
        return Ok(summary);
    }

    [HttpGet("study-planner/sessions/upcoming")]
    [ProducesResponseType<IReadOnlyList<StudentStudySessionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentStudySessionDto>>> GetUpcomingStudySessions(
        [FromQuery] int count = 5,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var now = DateTimeOffset.UtcNow;
        var todayEnd = now.Date.AddDays(1);

        var sessions = await _dbContext.StudySessions.AsNoTracking()
            .Include(s => s.Course)
            .Where(s => s.StudentUserId == studentId
                && s.StartAtUtc >= todayEnd
                && s.Status != Data.StudyPlanner.StudySessionStatus.Completed)
            .OrderBy(s => s.StartAtUtc)
            .Take(count)
            .Select(s => StudentStudySessionDto.FromEntity(s))
            .ToListAsync(ct);

        return Ok(sessions);
    }

    [HttpGet("study-planner/sessions/today")]
    [ProducesResponseType<IReadOnlyList<StudentStudySessionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentStudySessionDto>>> GetTodayStudySessions(CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var todayStart = DateTimeOffset.UtcNow.Date;
        var todayEnd = todayStart.AddDays(1);

        var sessions = await _dbContext.StudySessions.AsNoTracking()
            .Include(s => s.Course)
            .Where(s => s.StudentUserId == studentId
                && s.StartAtUtc >= todayStart
                && s.StartAtUtc < todayEnd)
            .OrderBy(s => s.StartAtUtc)
            .Select(s => StudentStudySessionDto.FromEntity(s))
            .ToListAsync(ct);

        return Ok(sessions);
    }

    [HttpGet("assessments/summary")]
    [ProducesResponseType<AssessmentExamDashboardSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AssessmentExamDashboardSummaryDto>> GetAssessmentExamSummary(CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var summary = await _dashboardQueryService.GetAssessmentExamSummaryAsync(studentId, ct);
        return Ok(summary);
    }

    [HttpGet("assessments/upcoming")]
    [ProducesResponseType<IReadOnlyList<StudentExamAttemptDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentExamAttemptDto>>> GetUpcomingAssessments(
        [FromQuery] int count = 5,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var now = DateTimeOffset.UtcNow;

        var attempts = await _dbContext.ExamAttempts.AsNoTracking()
            .Include(a => a.Exam)
            .ThenInclude(e => e.Course)
            .Where(a => a.StudentUserId == studentId
                && (a.Status == Data.ExamAttemptStatus.NotStarted || a.Status == Data.ExamAttemptStatus.InProgress))
            .OrderBy(a => a.StartedAtUtc)
            .Take(count)
            .Select(a => new StudentExamAttemptDto
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.Exam.Title,
                CourseId = a.Exam.CourseId,
                CourseTitle = a.Exam.Course.Title,
                AttemptNumber = a.AttemptNumber,
                Status = a.Status,
                ScorePercent = a.ScorePercent,
                Passed = a.Passed,
                TimeSpentSeconds = a.TimeSpentSeconds,
                StartedAtUtc = a.StartedAtUtc,
                SubmittedAtUtc = a.SubmittedAtUtc,
                GradedAtUtc = a.GradedAtUtc,
                TotalQuestions = a.Exam.ExamQuestions.Count,
            })
            .ToListAsync(ct);

        return Ok(attempts);
    }

    [HttpGet("assessments/recent-results")]
    [ProducesResponseType<IReadOnlyList<StudentExamAttemptDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentExamAttemptDto>>> GetRecentExamResults(
        [FromQuery] int count = 5,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var attempts = await _dbContext.ExamAttempts.AsNoTracking()
            .Include(a => a.Exam)
            .ThenInclude(e => e.Course)
            .Where(a => a.StudentUserId == studentId
                && (a.Status == Data.ExamAttemptStatus.Submitted
                    || a.Status == Data.ExamAttemptStatus.AutoSubmitted
                    || a.Status == Data.ExamAttemptStatus.Graded))
            .OrderByDescending(a => a.SubmittedAtUtc ?? a.StartedAtUtc)
            .Take(count)
            .Select(a => new StudentExamAttemptDto
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.Exam.Title,
                CourseId = a.Exam.CourseId,
                CourseTitle = a.Exam.Course.Title,
                AttemptNumber = a.AttemptNumber,
                Status = a.Status,
                ScorePercent = a.ScorePercent,
                Passed = a.Passed,
                TimeSpentSeconds = a.TimeSpentSeconds,
                StartedAtUtc = a.StartedAtUtc,
                SubmittedAtUtc = a.SubmittedAtUtc,
                GradedAtUtc = a.GradedAtUtc,
                TotalQuestions = a.Exam.ExamQuestions.Count,
            })
            .ToListAsync(ct);

        return Ok(attempts);
    }

    [HttpGet("certificates/summary")]
    [ProducesResponseType<CertificateDashboardSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CertificateDashboardSummaryDto>> GetCertificateSummary(CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var summary = await _dashboardQueryService.GetCertificateDashboardSummaryAsync(studentId, ct);
        return Ok(summary);
    }

    [HttpGet("certificates/mine")]
    [ProducesResponseType<IReadOnlyList<StudentCertificateDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentCertificateDto>>> GetMyCertificates(CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var certificates = await _dbContext.CourseCertificates.AsNoTracking()
            .Include(c => c.Enrollment)
            .ThenInclude(e => e.Course)
            .Where(c => c.Enrollment.StudentUserId == studentId)
            .OrderByDescending(c => c.IssuedAtUtc)
            .Select(c => new StudentCertificateDto
            {
                CertificateId = c.Id,
                EnrollmentId = c.EnrollmentId,
                CourseId = c.Enrollment.CourseId,
                CertificateNumber = c.CertificateNumber,
                VerificationCode = c.VerificationCode,
                RecipientName = c.RecipientName,
                CourseTitle = c.CourseTitle,
                InstructorName = c.InstructorName,
                CertificateType = c.CertificateType.ToString(),
                LearningHours = c.LearningHours,
                Status = c.Status,
                IssuedAtUtc = c.IssuedAtUtc,
                CompletionDateUtc = c.CompletionDateUtc,
                RevokedAtUtc = c.RevokedAtUtc,
                RevocationReason = c.RevocationReason,
                VerificationCount = c.VerificationCount,
                LastVerifiedAtUtc = c.LastVerifiedAtUtc,
                IsReissued = c.IsReissued,
                VerificationUrl = $"/certificates/verify/{c.CertificateNumber}",
            })
            .ToListAsync(ct);
        return Ok(certificates);
    }

    [HttpGet("certificates/{courseId:guid}/status")]
    [ProducesResponseType<StudentCertificateDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentCertificateDto>> GetCertificateStatus(Guid courseId, CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var certificate = await _dbContext.CourseCertificates.AsNoTracking()
            .Include(c => c.Enrollment)
            .ThenInclude(e => e.Course)
            .SingleOrDefaultAsync(c => c.Enrollment.StudentUserId == studentId && c.Enrollment.CourseId == courseId, ct);
        if (certificate is null) return NotFound();
        return Ok(new StudentCertificateDto
        {
            CertificateId = certificate.Id,
            EnrollmentId = certificate.EnrollmentId,
            CourseId = certificate.Enrollment.CourseId,
            CertificateNumber = certificate.CertificateNumber,
            VerificationCode = certificate.VerificationCode,
            RecipientName = certificate.RecipientName,
            CourseTitle = certificate.CourseTitle,
            InstructorName = certificate.InstructorName,
            CertificateType = certificate.CertificateType.ToString(),
            LearningHours = certificate.LearningHours,
            Status = certificate.Status,
            IssuedAtUtc = certificate.IssuedAtUtc,
            CompletionDateUtc = certificate.CompletionDateUtc,
            RevokedAtUtc = certificate.RevokedAtUtc,
            RevocationReason = certificate.RevocationReason,
            VerificationCount = certificate.VerificationCount,
            LastVerifiedAtUtc = certificate.LastVerifiedAtUtc,
            IsReissued = certificate.IsReissued,
            VerificationUrl = $"/certificates/verify/{certificate.CertificateNumber}",
        });
    }

    [HttpGet("announcements")]
    [ProducesResponseType<PagedResult<StudentAnnouncementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StudentAnnouncementDto>>> GetAnnouncements(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? courseId = null,
        [FromQuery] bool unreadOnly = false,
        CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var studentId)) return Unauthorized();

        var enrolledCourseIds = await _dbContext.Enrollments
            .Where(e => e.StudentUserId == studentId && e.Status == Data.EnrollmentStatus.Active)
            .Select(e => e.CourseId)
            .ToListAsync(ct);

        var query = _dbContext.Announcements.AsNoTracking()
            .Where(a => a.Status == Data.AnnouncementStatus.Published
                && (a.ExpiresAtUtc == null || a.ExpiresAtUtc >= DateTimeOffset.UtcNow)
                && enrolledCourseIds.Contains(a.CourseId));

        if (courseId.HasValue)
        {
            query = query.Where(a => a.CourseId == courseId.Value);
        }

        if (unreadOnly)
        {
            // For now, we'll filter out announcements that have a read notification
            var readNotificationIds = await _dbContext.InAppNotifications
                .Where(n => n.RecipientUserId == studentId && n.ReadAtUtc != null)
                .Select(n => n.Link)
                .Where(l => l != null)
                .Select(l => Guid.Parse(l!))
                .ToListAsync(ct);
            query = query.Where(a => !readNotificationIds.Contains(a.Id));
        }

        var orderedQuery = query
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PublishedAtUtc);

        var totalCount = await orderedQuery.CountAsync(ct);
        var announcements = await orderedQuery
            .Include(a => a.Course)
            .Include(a => a.InstructorProfile)
            .ThenInclude(ip => ip.User)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new StudentAnnouncementDto
            {
                Id = a.Id,
                Title = a.Title,
                Content = a.Content,
                Type = a.Type,
                CourseId = a.CourseId,
                CourseTitle = a.Course.Title,
                IsPinned = a.IsPinned,
                IsRead = false, // Will be determined by InAppNotification read status
                PublishedAtUtc = a.PublishedAtUtc,
                ExpiresAtUtc = a.ExpiresAtUtc,
                AuthorName = a.InstructorProfile.User.FirstName + " " + a.InstructorProfile.User.LastName,
                AuthorRole = "Instructor"
            })
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        var result = PagedResult<StudentAnnouncementDto>.Create(announcements, totalCount, new PaginationParams { Page = page, PageSize = pageSize });
        return Ok(result);
    }

    [HttpPut("announcements/{announcementId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAnnouncementRead(Guid announcementId, CancellationToken ct = default)
    {
        if (!_currentUser.TryGetUserId(out var userId)) return Unauthorized();

        var announcement = await _dbContext.Announcements.SingleOrDefaultAsync(a => a.Id == announcementId, ct);
        if (announcement == null) return NotFound();

        // Create or update InAppNotification to track read status
        var announcementLink = announcementId.ToString();
        var notification = await _dbContext.InAppNotifications
            .SingleOrDefaultAsync(n => n.RecipientUserId == userId
                && n.Link == announcementLink
                && n.Type == "Announcement", ct);

        if (notification is null)
        {
            _dbContext.InAppNotifications.Add(new InAppNotification
            {
                Id = Guid.NewGuid(),
                RecipientUserId = userId,
                Type = "Announcement",
                Link = announcementLink,
                Title = "Announcement read",
                Message = "You marked an announcement as read.",
                ReadAtUtc = DateTimeOffset.UtcNow,
                CreatedAtUtc = DateTimeOffset.UtcNow
            });
        }
        else
        {
            notification.ReadAtUtc = DateTimeOffset.UtcNow;
        }

        await _dbContext.SaveChangesAsync(ct);
        return NoContent();
    }
}