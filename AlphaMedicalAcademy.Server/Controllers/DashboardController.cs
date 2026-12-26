using System.Security.Claims;
using System.Text.Json;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[Authorize]
public sealed class DashboardController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    AlphaMedicalAcademy.Server.Auth.ICurrentUserService currentUser) : ControllerBase
{
    private static readonly string[] DefaultWidgets =
        ["statistics", "learning", "courses", "academic", "liveClasses", "profile"];

    [HttpGet]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] string[]? widgets,
        CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(studentId.ToString());
        if (user is null) return Unauthorized();

        var now = DateTimeOffset.UtcNow;
        var enrollments = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentUserId == studentId
                && enrollment.Course.Status == CourseStatus.Published)
            .Include(enrollment => enrollment.Course).ThenInclude(course => course.Department)
            .Include(enrollment => enrollment.Course).ThenInclude(course => course.Category)
            .Include(enrollment => enrollment.Course).ThenInclude(course => course.Instructor)
            .OrderByDescending(enrollment => enrollment.EnrolledAtUtc)
            .ToListAsync(cancellationToken);

        var dashboard = await BuildDashboardAsync(user, studentId, enrollments, now, cancellationToken);
        
        // Filter widgets if requested
        if (widgets is { Length: > 0 })
        {
            var widgetSet = new HashSet<string>(widgets, StringComparer.OrdinalIgnoreCase);
            dashboard = FilterDashboardWidgets(dashboard, widgetSet);
        }
        
        Response.Headers.CacheControl = "no-store";
        return Ok(dashboard);
    }

    private static DashboardResponse FilterDashboardWidgets(DashboardResponse dashboard, HashSet<string> requestedWidgets)
    {
        var learning = dashboard.Learning;
        var courses = dashboard.Courses;
        var academic = dashboard.Academic;
        var liveClasses = dashboard.LiveClasses;

        if (!requestedWidgets.Contains("learning"))
        {
            learning = new LearningOverview(
                Array.Empty<WeeklyActivityDay>(),
                new MonthlyProgress(0, 0),
                Array.Empty<CompletionSlice>(),
                0,
                Array.Empty<RecentActivityResponse>());
        }
        if (!requestedWidgets.Contains("courses"))
        {
            courses = new CourseWidgets(
                Array.Empty<CourseProgressCard>(),
                Array.Empty<CourseProgressCard>(),
                Array.Empty<CourseProgressCard>(),
                Array.Empty<CourseSummaryResponse>(),
                Array.Empty<CourseSummaryResponse>(),
                Array.Empty<CourseProgressCard>());
        }
        if (!requestedWidgets.Contains("academic"))
        {
            academic = new AcademicWidgets(
                Array.Empty<DeadlineResponse>(),
                Array.Empty<UpcomingAssessmentResponse>(),
                Array.Empty<GradeResponse>(),
                Array.Empty<FeedbackResponse>(),
                Array.Empty<CertificateSummary>(),
                Array.Empty<AnnouncementResponse>());
        }
        if (!requestedWidgets.Contains("liveClasses"))
        {
            liveClasses = new LiveClassWidgets(Array.Empty<LiveClassSummary>());
        }

        return new DashboardResponse(
            dashboard.Header,
            dashboard.Statistics,
            learning,
            courses,
            academic,
            liveClasses,
            dashboard.Preferences);
    }

    [HttpGet("calendar")]
    public async Task<IActionResult> GetCalendar([FromQuery] int month = 0, CancellationToken cancellationToken = default)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var now = DateTimeOffset.UtcNow;
        var monthStart = month == 0
            ? new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, now.Offset)
            : new DateTimeOffset(now.Year, now.Month + month, 1, 0, 0, 0, now.Offset);
        var monthEnd = monthStart.AddMonths(1);

        var courseIds = await dbContext.Enrollments.AsNoTracking()
            .Where(enrollment => enrollment.StudentUserId == studentId
                && enrollment.Course.Status == CourseStatus.Published)
            .Select(enrollment => enrollment.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (courseIds.Count == 0)
        {
            Response.Headers.CacheControl = "no-store";
            return Ok(new CalendarResponse(monthStart, monthEnd, Array.Empty<CalendarEntryResponse>()));
        }

        var deadlines = await dbContext.CourseAssignments.AsNoTracking()
            .Where(assignment => courseIds.Contains(assignment.CourseId)
                && assignment.DueAtUtc != null
                && assignment.DueAtUtc >= monthStart && assignment.DueAtUtc < monthEnd)
            .OrderBy(assignment => assignment.DueAtUtc)
            .Select(assignment => new CalendarEntryResponse("Assignment", assignment.Title,
                assignment.Course.Title, assignment.DueAtUtc!.Value, false))
            .ToListAsync(cancellationToken);

        var assessmentCourseIds = courseIds.ToArray();
        var pendingAssessments = await dbContext.LessonAssessments.AsNoTracking()
            .Where(assessment => assessmentCourseIds.Contains(assessment.Lesson.Section.CourseId))
            .Select(assessment => new { assessment.Id, assessment.Title, CourseTitle = assessment.Lesson.Section.Course.Title })
            .ToListAsync(cancellationToken);
        var passedIds = await dbContext.AssessmentAttempts.AsNoTracking()
            .Where(attempt => attempt.StudentUserId == studentId && attempt.Passed)
            .Select(attempt => attempt.AssessmentId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var passed = passedIds.ToHashSet();
        var examEntries = pendingAssessments
            .Where(assessment => !passed.Contains(assessment.Id))
            .Select(assessment => new CalendarEntryResponse("Assessment", assessment.Title,
                assessment.CourseTitle, monthStart, true))
            .ToList();

        Response.Headers.CacheControl = "no-store";
        return Ok(new CalendarResponse(monthStart, monthEnd,
            deadlines.Concat(examEntries).OrderBy(entry => entry.Date).ToArray()));
    }

    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences(DashboardPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.TryGetUserId(out var studentId)) return Unauthorized();
        var user = await userManager.FindByIdAsync(studentId.ToString());
        if (user is null) return Unauthorized();

        var widgets = request.Widgets?.Where(widget => !string.IsNullOrWhiteSpace(widget))
            .Distinct(StringComparer.Ordinal).ToArray();
        user.DashboardPreferencesJson = JsonSerializer.Serialize(new DashboardPreferences(widgets is { Length: > 0 } ? widgets : DefaultWidgets));
        await userManager.UpdateAsync(user);
        return Ok(new DashboardPreferences(widgets is { Length: > 0 } ? widgets : DefaultWidgets));
    }

    private async Task<DashboardResponse> BuildDashboardAsync(ApplicationUser user, Guid studentId,
        List<Enrollment> enrollments, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var courseIds = enrollments.Select(enrollment => enrollment.CourseId).ToArray();

        var lessons = courseIds.Length == 0
            ? new List<LessonRow>()
            : await dbContext.CourseLessons.AsNoTracking()
                .Where(lesson => courseIds.Contains(lesson.Section.CourseId))
                .Select(lesson => new LessonRow(lesson.Id, lesson.Section.CourseId, lesson.Title,
                    lesson.Position, lesson.DurationMinutes))
                .ToListAsync(cancellationToken);

        var progress = courseIds.Length == 0
            ? new List<ProgressRow>()
            : await dbContext.LessonProgress.AsNoTracking()
                .Where(record => record.StudentUserId == studentId
                    && courseIds.Contains(record.Lesson.Section.CourseId))
                .Select(record => new ProgressRow(record.LessonId, record.Lesson.Section.CourseId,
                    record.CompletedAtUtc, record.LastPlaybackAtUtc))
                .ToListAsync(cancellationToken);

        var assessments = courseIds.Length == 0
            ? new List<AssessmentRow>()
            : await dbContext.LessonAssessments.AsNoTracking()
                .Where(assessment => courseIds.Contains(assessment.Lesson.Section.CourseId))
                .Select(assessment => new AssessmentRow(assessment.Id, assessment.Lesson.Section.CourseId,
                    assessment.Title))
                .ToListAsync(cancellationToken);

        var attempts = courseIds.Length == 0
            ? new List<AttemptRow>()
            : await dbContext.AssessmentAttempts.AsNoTracking()
                .Where(attempt => attempt.StudentUserId == studentId
                    && courseIds.Contains(attempt.Assessment.Lesson.Section.CourseId))
                .Select(attempt => new AttemptRow(attempt.AssessmentId, attempt.Passed,
                    attempt.ScorePercent, attempt.SubmittedAtUtc))
                .ToListAsync(cancellationToken);

        var certificates = courseIds.Length == 0
            ? new List<CertificateRow>()
            : await dbContext.CourseCertificates.AsNoTracking()
                .Where(certificate => certificate.Enrollment.StudentUserId == studentId
                    && courseIds.Contains(certificate.Enrollment.CourseId))
                .Select(certificate => new CertificateRow(certificate.Enrollment.CourseId,
                    certificate.CertificateNumber, certificate.CourseTitle, certificate.IssuedAtUtc))
                .ToListAsync(cancellationToken);

        var assignments = courseIds.Length == 0
            ? new List<AssignmentRow>()
            : await dbContext.CourseAssignments.AsNoTracking()
                .Where(assignment => courseIds.Contains(assignment.CourseId))
                .Select(assignment => new AssignmentRow(assignment.Id, assignment.CourseId,
                    assignment.Course.Title, assignment.Title, assignment.DueAtUtc, assignment.MaxScore))
                .ToListAsync(cancellationToken);

        var assignmentIds = assignments.Select(assignment => assignment.Id).ToArray();
        var submissions = assignmentIds.Length == 0
            ? new List<SubmissionRow>()
            : await dbContext.AssignmentSubmissions.AsNoTracking()
                .Where(submission => submission.StudentUserId == studentId
                    && assignmentIds.Contains(submission.AssignmentId))
                .Select(submission => new SubmissionRow(submission.AssignmentId, submission.AttemptNumber,
                    submission.Status, submission.Score, submission.Feedback, submission.SubmittedAtUtc))
                .ToListAsync(cancellationToken);

        var unreadCount = await dbContext.InAppNotifications.AsNoTracking()
            .CountAsync(notification => notification.RecipientUserId == studentId
                && notification.ReadAtUtc == null, cancellationToken);
        var announcements = await dbContext.InAppNotifications.AsNoTracking()
            .Where(notification => notification.RecipientUserId == studentId)
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .Take(5)
            .Select(notification => new AnnouncementResponse(notification.Title, notification.Message,
                notification.Link, notification.CreatedAtUtc, notification.ReadAtUtc))
            .ToListAsync(cancellationToken);

        var saved = await dbContext.CourseWishlistItems.AsNoTracking()
            .Where(item => item.StudentUserId == studentId)
            .Include(item => item.Course).ThenInclude(course => course.Department)
            .Include(item => item.Course).ThenInclude(course => course.Category)
            .Include(item => item.Course).ThenInclude(course => course.Instructor)
            .OrderByDescending(item => item.SavedAtUtc)
            .Take(6)
            .ToListAsync(cancellationToken);

        var recommended = courseIds.Length == 0
            ? await dbContext.Courses.AsNoTracking()
                .Where(course => course.Status == CourseStatus.Published)
                .Include(course => course.Department)
                .Include(course => course.Category)
                .Include(course => course.Instructor)
                .OrderByDescending(course => dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id))
                .ThenByDescending(course => course.CreatedAtUtc)
                .Take(4)
                .ToListAsync(cancellationToken)
            : await dbContext.Courses.AsNoTracking()
                .Where(course => course.Status == CourseStatus.Published && !courseIds.Contains(course.Id))
                .Include(course => course.Department)
                .Include(course => course.Category)
                .Include(course => course.Instructor)
                .OrderByDescending(course => dbContext.Enrollments.Count(enrollment => enrollment.CourseId == course.Id))
                .ThenByDescending(course => course.CreatedAtUtc)
                .Take(4)
                .ToListAsync(cancellationToken);

        // Live classes for enrolled courses
        var liveClasses = await dbContext.LiveClasses.AsNoTracking()
            .Where(lc => courseIds.Contains(lc.CourseId)
                && lc.Status != LiveClassStatus.Cancelled
                && lc.ScheduledAtUtc > now.AddDays(-1))
            .Include(lc => lc.Course)
            .Include(lc => lc.InstructorProfile).ThenInclude(ip => ip.User)
            .OrderBy(lc => lc.ScheduledAtUtc)
            .Take(5)
            .Select(lc => new LiveClassRow(lc.Id, lc.CourseId, lc.Course.Title, lc.Title,
                lc.Description, lc.ScheduledAtUtc, lc.DurationMinutes, lc.Status,
                lc.MeetingUrl, lc.RecordingUrl, lc.InstructorProfile.User.FirstName + " " + lc.InstructorProfile.User.LastName,
                lc.AccessPolicy, lc.JoinInstructions))
            .ToListAsync(cancellationToken);

        // Profile completion
        var profileCompletion = CalculateProfileCompletion(user);

        return Assemble(user, studentId, enrollments, lessons, progress, assessments, attempts,
            certificates, assignments, submissions, unreadCount, announcements, saved, recommended,
            liveClasses, profileCompletion, now);
    }

    private static int CalculateProfileCompletion(ApplicationUser user)
    {
        var fields = new[]
        {
            user.FirstName, user.LastName, user.Email, user.PhoneNumber,
            user.Country, user.TimeZone, user.PreferredLanguage,
            user.Biography, user.ProfileImageUrl,
            user.EducationBackground, user.Institution, user.AcademicLevel,
            user.AreasOfInterest, user.LearningGoals
        };
        var filled = fields.Count(f => !string.IsNullOrWhiteSpace(f));
        return (int)Math.Round(filled * 100.0 / fields.Length);
    }

    private static DashboardResponse Assemble(ApplicationUser user, Guid studentId, List<Enrollment> enrollments,
        List<LessonRow> lessons, List<ProgressRow> progress, List<AssessmentRow> assessments,
        List<AttemptRow> attempts, List<CertificateRow> certificates, List<AssignmentRow> assignments,
        List<SubmissionRow> submissions, int unreadCount, List<AnnouncementResponse> announcements,
        List<CourseWishlistItem> saved, List<Course> recommended,
        List<LiveClassRow> liveClasses, int profileCompletion, DateTimeOffset now)
    {
        var lessonsByCourse = lessons.GroupBy(lesson => lesson.CourseId).ToDictionary(group => group.Key, group => group.ToList());
        var completedByCourse = progress.GroupBy(record => record.CourseId)
            .ToDictionary(group => group.Key, group => group.Select(record => record.LessonId).ToHashSet());
        var assessmentsByCourse = assessments.GroupBy(assessment => assessment.CourseId)
            .ToDictionary(group => group.Key, group => group.ToList());
        var passedByCourse = attempts.Where(attempt => attempt.Passed)
            .GroupBy(attempt => assessments.First(a => a.Id == attempt.AssessmentId).CourseId)
            .ToDictionary(group => group.Key, group => group.Select(attempt => attempt.AssessmentId).ToHashSet());
        var certificatesByCourse = certificates.GroupBy(certificate => certificate.CourseId)
            .ToDictionary(group => group.Key, group => group.First());

        var courseCards = new List<CourseProgressCard>(enrollments.Count);
        foreach (var enrollment in enrollments)
        {
            var courseId = enrollment.CourseId;
            lessonsByCourse.TryGetValue(courseId, out var courseLessons);
            assessmentsByCourse.TryGetValue(courseId, out var courseAssessments);
            completedByCourse.TryGetValue(courseId, out var completedLessons);
            passedByCourse.TryGetValue(courseId, out var passedAssessments);
            certificatesByCourse.TryGetValue(courseId, out var certificate);

            var totalLessons = courseLessons?.Count ?? 0;
            var totalAssessments = courseAssessments?.Count ?? 0;
            var completedLessonCount = completedLessons?.Count ?? 0;
            var passedAssessmentCount = passedAssessments?.Count ?? 0;
            var totalItems = totalLessons + totalAssessments;
            var completedItems = completedLessonCount + passedAssessmentCount;
            var percent = totalItems == 0 ? 0 : Math.Round(completedItems * 100d / totalItems, 1);
            var lastActivity = LastActivity(progress, attempts, courseId, assessments);
            var nextLesson = courseLessons?
                .Where(lesson => completedLessons == null || !completedLessons.Contains(lesson.Id))
                .OrderBy(lesson => lesson.Position).FirstOrDefault();

            courseCards.Add(new CourseProgressCard(
                ToCourseSummary(enrollment.Course, 0),
                percent, completedLessonCount, totalLessons, passedAssessmentCount, totalAssessments,
                certificate is not null, lastActivity, nextLesson?.Id, nextLesson?.Title));
        }

        var completedCards = courseCards.Where(card => card.CertificateIssued).ToList();
        var inProgressCards = courseCards
            .Where(card => !card.CertificateIssued && card.ProgressPercent > 0)
            .ToList();
        var orderedByActivity = courseCards
            .Where(card => card.LastActivityAtUtc != null)
            .OrderByDescending(card => card.LastActivityAtUtc)
            .ToList();
        var continueCards = courseCards
            .Where(card => !card.CertificateIssued)
            .OrderByDescending(card => card.LastActivityAtUtc ?? DateTimeOffset.MinValue)
            .Take(3).ToList();

        var totalLearningMinutes = completedLessonsMinutes(lessons, progress);
        var weekly = BuildWeeklyActivity(progress, attempts, now);
        var streak = BuildStreak(progress, attempts, now);
        var monthly = BuildMonthlyProgress(progress, attempts, now);
        var recentActivity = BuildRecentActivity(progress, attempts, lessons, assessments, now);

        var latestSubmissions = submissions
            .GroupBy(submission => submission.AssignmentId)
            .ToDictionary(group => group.Key, group => group.OrderBy(submission => submission.AttemptNumber).Last());
        var assignmentById = assignments.ToDictionary(assignment => assignment.Id);
        var pendingAssignments = assignments.Count(assignment =>
            !latestSubmissions.TryGetValue(assignment.Id, out var latest)
            || latest.Status is AssignmentSubmissionStatus.Submitted
                or AssignmentSubmissionStatus.UnderReview
                or AssignmentSubmissionStatus.ReturnedForRevision);

        var upcomingDeadlines = assignments
            .Where(assignment => assignment.DueAtUtc != null && assignment.DueAtUtc > now)
            .OrderBy(assignment => assignment.DueAtUtc)
            .Take(5)
            .Select(assignment => new DeadlineResponse(assignment.Id, assignment.CourseId,
                assignment.CourseTitle, assignment.Title, assignment.DueAtUtc!.Value,
                latestSubmissions.TryGetValue(assignment.Id, out var submission)
                    ? submission.Status.ToString() : "NotStarted"))
            .ToList();

        var passedAssessmentIds = attempts.Where(attempt => attempt.Passed)
            .Select(attempt => attempt.AssessmentId).ToHashSet();
        var upcomingAssessments = assessments
            .Where(assessment => !passedAssessmentIds.Contains(assessment.Id))
            .OrderBy(assessment => assessment.Title)
            .Take(5)
            .Select(assessment => new UpcomingAssessmentResponse(assessment.Id, assessment.CourseId,
                assessment.Title))
            .ToList();

        var recentGrades = latestSubmissions.Values
            .Where(submission => submission.Status == AssignmentSubmissionStatus.Graded && submission.Score != null)
            .OrderByDescending(submission => submission.SubmittedAtUtc)
            .Take(5)
            .Select(submission => new GradeResponse(
                assignmentById.TryGetValue(submission.AssignmentId, out var assignment)
                    ? assignment.CourseTitle : string.Empty,
                assignmentById.TryGetValue(submission.AssignmentId, out var gradedAssignment)
                    ? gradedAssignment.Title : string.Empty,
                submission.Score, assignmentById.TryGetValue(submission.AssignmentId, out var maxAssignment)
                    ? maxAssignment.MaxScore : 0,
                submission.SubmittedAtUtc))
            .ToList();

        var assignmentFeedback = latestSubmissions.Values
            .Where(submission => !string.IsNullOrWhiteSpace(submission.Feedback))
            .OrderByDescending(submission => submission.SubmittedAtUtc)
            .Take(5)
            .Select(submission => new FeedbackResponse(
                assignmentById.TryGetValue(submission.AssignmentId, out var feedbackAssignment)
                    ? feedbackAssignment.CourseTitle : string.Empty,
                assignmentById.TryGetValue(submission.AssignmentId, out var titledAssignment)
                    ? titledAssignment.Title : string.Empty,
                submission.Feedback, submission.Score,
                assignmentById.TryGetValue(submission.AssignmentId, out var scoredAssignment)
                    ? scoredAssignment.MaxScore : 0,
                submission.SubmittedAtUtc))
            .ToList();

        var statistics = new DashboardStatistics(
            enrollments.Count,
            inProgressCards.Count,
            completedCards.Count,
            pendingAssignments,
            upcomingAssessments.Count,
            certificates.Count,
            Math.Round(totalLearningMinutes / 60d, 1));

        var preferences = ParsePreferences(user.DashboardPreferencesJson);

        return new DashboardResponse(
            new DashboardHeader($"{user.FirstName} {user.LastName}".Trim(), user.ProfileImageUrl,
                now, unreadCount, profileCompletion),
            statistics,
            new LearningOverview(weekly, monthly, courseCards
                .OrderByDescending(card => card.ProgressPercent)
                .Select(card => new CompletionSlice(card.Course.Title, card.ProgressPercent)).ToArray(),
                streak, recentActivity),
            new CourseWidgets(
                continueCards,
                orderedByActivity.Take(4).ToList(),
                inProgressCards,
                recommended.Select(course => ToCourseSummary(course, 0)).ToList(),
                saved.Select(item => ToCourseSummary(item.Course, 0)).ToList(),
                completedCards),
            new AcademicWidgets(upcomingDeadlines, upcomingAssessments, recentGrades,
                assignmentFeedback,
                certificates.OrderByDescending(certificate => certificate.IssuedAtUtc).Take(5)
                    .Select(certificate => new CertificateSummary(certificate.CertificateNumber,
                        certificate.CourseTitle, certificate.IssuedAtUtc)).ToList(),
                announcements),
            new LiveClassWidgets(liveClasses.Select(lc => new LiveClassSummary(
                lc.Id, lc.CourseId, lc.CourseTitle, lc.Title, lc.Description,
                lc.ScheduledAtUtc, lc.DurationMinutes, lc.Status, lc.MeetingUrl,
                lc.RecordingUrl, lc.InstructorName, lc.AccessPolicy, lc.JoinInstructions)).ToList()),
            preferences);
    }

    private static int completedLessonsMinutes(List<LessonRow> lessons, List<ProgressRow> progress)
    {
        var lessonMinutes = lessons.ToDictionary(lesson => lesson.Id, lesson => lesson.DurationMinutes);
        return progress.Sum(record => lessonMinutes.TryGetValue(record.LessonId, out var minutes) ? minutes : 0);
    }

    private static DateTimeOffset? LastActivity(List<ProgressRow> progress, List<AttemptRow> attempts,
        Guid courseId, List<AssessmentRow> assessments)
    {
        var lessonActivity = progress.Where(record => record.CourseId == courseId)
            .Select(record => (DateTimeOffset?)record.CompletedAtUtc).Append(null);
        var assessmentIds = assessments.Where(assessment => assessment.CourseId == courseId)
            .Select(assessment => assessment.Id).ToHashSet();
        var attemptActivity = attempts.Where(attempt => assessmentIds.Contains(attempt.AssessmentId))
            .Select(attempt => (DateTimeOffset?)attempt.SubmittedAtUtc);
        var values = lessonActivity.Concat(attemptActivity).Where(value => value != null).ToList();
        return values.Count == 0 ? null : values.Max();
    }

    private static List<WeeklyActivityDay> BuildWeeklyActivity(List<ProgressRow> progress,
        List<AttemptRow> attempts, DateTimeOffset now)
    {
        var days = new List<WeeklyActivityDay>();
        for (var offset = 6; offset >= 0; offset--)
        {
            var day = now.Date.AddDays(-offset);
            var next = day.AddDays(1);
            var lessons = progress.Count(record => record.CompletedAtUtc >= day && record.CompletedAtUtc < next);
            var assessments = attempts.Count(attempt => attempt.SubmittedAtUtc >= day && attempt.SubmittedAtUtc < next);
            days.Add(new WeeklyActivityDay(day, lessons, assessments));
        }
        return days;
    }

    private static int BuildStreak(List<ProgressRow> progress, List<AttemptRow> attempts, DateTimeOffset now)
    {
        var activeDays = progress.Select(record => record.CompletedAtUtc.Date)
            .Concat(attempts.Select(attempt => attempt.SubmittedAtUtc.Date))
            .Distinct().ToHashSet();
        var cursor = activeDays.Contains(now.Date) ? now.Date : now.Date.AddDays(-1);
        var streak = 0;
        while (activeDays.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }
        return streak;
    }

    private static MonthlyProgress BuildMonthlyProgress(List<ProgressRow> progress,
        List<AttemptRow> attempts, DateTimeOffset now)
    {
        var currentStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, now.Offset);
        var previousStart = currentStart.AddMonths(-1);
        int Count(DateTimeOffset start, DateTimeOffset end) =>
            progress.Count(record => record.CompletedAtUtc >= start && record.CompletedAtUtc < end)
            + attempts.Count(attempt => attempt.SubmittedAtUtc >= start && attempt.SubmittedAtUtc < end);
        return new MonthlyProgress(Count(currentStart, currentStart.AddMonths(1)),
            Count(previousStart, currentStart));
    }

    private static List<RecentActivityResponse> BuildRecentActivity(List<ProgressRow> progress,
        List<AttemptRow> attempts, List<LessonRow> lessons, List<AssessmentRow> assessments,
        DateTimeOffset now)
    {
        var lessonTitles = lessons.ToDictionary(lesson => lesson.Id, lesson => lesson.Title);
        var assessmentTitles = assessments.ToDictionary(assessment => assessment.Id, assessment => assessment.Title);
        var assessmentCourse = assessments.ToDictionary(assessment => assessment.Id, assessment => assessment.CourseId);

        var activity = progress
            .Select(record => new RecentActivityResponse("Lesson",
                lessonTitles.TryGetValue(record.LessonId, out var title) ? title : "Lesson",
                record.CourseId, record.CompletedAtUtc))
            .Concat(attempts.Select(attempt => new RecentActivityResponse("Assessment",
                assessmentTitles.TryGetValue(attempt.AssessmentId, out var title) ? title : "Assessment",
                assessmentCourse.TryGetValue(attempt.AssessmentId, out var courseId) ? courseId : Guid.Empty,
                attempt.SubmittedAtUtc)))
            .OrderByDescending(entry => entry.AtUtc)
            .Take(8)
            .ToList();
        return activity;
    }

    private static DashboardPreferences ParsePreferences(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new DashboardPreferences(DefaultWidgets);
        try
        {
            var parsed = JsonSerializer.Deserialize<DashboardPreferences>(json);
            if (parsed?.Widgets is { Count: > 0 }) return parsed;
        }
        catch (JsonException)
        {
        }
        return new DashboardPreferences(DefaultWidgets);
    }

    private static CourseSummaryResponse ToCourseSummary(Course course, int enrollmentCount) => new(
        course.Id, course.Title, course.Slug, course.ShortDescription, course.ThumbnailUrl,
        course.DepartmentId, course.Department.Name, course.Department.Slug, course.Category.Name,
        course.Difficulty.ToString(), course.Language, course.DurationMinutes, course.Price,
        course.DiscountPrice, course.CertificateAvailable,
        course.Instructor is null ? null : $"{course.Instructor.FirstName} {course.Instructor.LastName}",
        enrollmentCount);

    private sealed record LessonRow(Guid Id, Guid CourseId, string Title, int Position, int DurationMinutes);
    private sealed record ProgressRow(Guid LessonId, Guid CourseId, DateTimeOffset CompletedAtUtc,
        DateTimeOffset? LastPlaybackAtUtc);
    private sealed record AssessmentRow(Guid Id, Guid CourseId, string Title);
    private sealed record AttemptRow(Guid AssessmentId, bool Passed, int ScorePercent, DateTimeOffset SubmittedAtUtc);
    private sealed record CertificateRow(Guid CourseId, string CertificateNumber, string CourseTitle,
        DateTimeOffset IssuedAtUtc);
    private sealed record AssignmentRow(Guid Id, Guid CourseId, string CourseTitle, string Title,
        DateTimeOffset? DueAtUtc, int MaxScore);
    private sealed record SubmissionRow(Guid AssignmentId, int AttemptNumber, AssignmentSubmissionStatus Status,
        int? Score, string? Feedback, DateTimeOffset SubmittedAtUtc);
    private sealed record LiveClassRow(Guid Id, Guid CourseId, string CourseTitle, string Title, string? Description,
        DateTimeOffset ScheduledAtUtc, int DurationMinutes, LiveClassStatus Status,
        string? MeetingUrl, string? RecordingUrl, string InstructorName, LiveClassAccessPolicy AccessPolicy,
        string? JoinInstructions);

    public sealed record DashboardPreferencesRequest(IReadOnlyCollection<string>? Widgets);
    public sealed record DashboardPreferences(IReadOnlyCollection<string> Widgets);

    public sealed record DashboardResponse(DashboardHeader Header, DashboardStatistics Statistics,
        LearningOverview Learning, CourseWidgets Courses, AcademicWidgets Academic,
        LiveClassWidgets LiveClasses, DashboardPreferences Preferences);

    public sealed record DashboardHeader(string FullName, string? ProfileImageUrl, DateTimeOffset Today,
        int UnreadNotificationCount, int ProfileCompletionPercent);

    public sealed record DashboardStatistics(int TotalEnrolled, int ActiveCourses, int CompletedCourses,
        int PendingAssignments, int UpcomingAssessments, int CertificatesEarned, double TotalLearningHours);

    public sealed record LearningOverview(IReadOnlyCollection<WeeklyActivityDay> WeeklyActivity,
        MonthlyProgress Monthly, IReadOnlyCollection<CompletionSlice> CompletionChart, int StreakDays,
        IReadOnlyCollection<RecentActivityResponse> RecentActivity);

    public sealed record WeeklyActivityDay(DateTimeOffset Date, int Lessons, int Assessments);
    public sealed record MonthlyProgress(int CurrentMonth, int PreviousMonth);
    public sealed record CompletionSlice(string Title, double Percent);
    public sealed record RecentActivityResponse(string Type, string Title, Guid CourseId, DateTimeOffset AtUtc);

    public sealed record CourseWidgets(IReadOnlyCollection<CourseProgressCard> ContinueLearning,
        IReadOnlyCollection<CourseProgressCard> RecentlyAccessed,
        IReadOnlyCollection<CourseProgressCard> InProgress,
        IReadOnlyCollection<CourseSummaryResponse> Recommended,
        IReadOnlyCollection<CourseSummaryResponse> Saved,
        IReadOnlyCollection<CourseProgressCard> Completed);

    public sealed record CourseProgressCard(CourseSummaryResponse Course, double ProgressPercent,
        int CompletedLessons, int TotalLessons, int PassedAssessments, int TotalAssessments,
        bool CertificateIssued, DateTimeOffset? LastActivityAtUtc, Guid? NextLessonId, string? NextLessonTitle);

    public sealed record AcademicWidgets(IReadOnlyCollection<DeadlineResponse> UpcomingDeadlines,
        IReadOnlyCollection<UpcomingAssessmentResponse> UpcomingAssessments,
        IReadOnlyCollection<GradeResponse> RecentGrades,
        IReadOnlyCollection<FeedbackResponse> AssignmentFeedback,
        IReadOnlyCollection<CertificateSummary> RecentCertificates,
        IReadOnlyCollection<AnnouncementResponse> Announcements);

    public sealed record LiveClassWidgets(IReadOnlyCollection<LiveClassSummary> Upcoming);

    public sealed record LiveClassSummary(Guid Id, Guid CourseId, string CourseTitle, string Title, string? Description,
        DateTimeOffset ScheduledAtUtc, int DurationMinutes, LiveClassStatus Status,
        string? MeetingUrl, string? RecordingUrl, string InstructorName, LiveClassAccessPolicy AccessPolicy,
        string? JoinInstructions);

    public sealed record DeadlineResponse(Guid AssignmentId, Guid CourseId, string CourseTitle, string Title,
        DateTimeOffset DueAtUtc, string Status);
    public sealed record UpcomingAssessmentResponse(Guid AssessmentId, Guid CourseId, string Title);
    public sealed record GradeResponse(string CourseTitle, string Title, int? Score, int MaxScore,
        DateTimeOffset SubmittedAtUtc);
    public sealed record FeedbackResponse(string CourseTitle, string Title, string? Feedback, int? Score,
        int MaxScore, DateTimeOffset SubmittedAtUtc);
    public sealed record CertificateSummary(string CertificateNumber, string CourseTitle, DateTimeOffset IssuedAtUtc);
    public sealed record AnnouncementResponse(string Title, string Message, string? Link,
        DateTimeOffset CreatedAtUtc, DateTimeOffset? ReadAtUtc);

    public sealed record CalendarResponse(DateTimeOffset MonthStart, DateTimeOffset MonthEnd,
        IReadOnlyCollection<CalendarEntryResponse> Entries);
    public sealed record CalendarEntryResponse(string Type, string Title, string CourseTitle,
        DateTimeOffset Date, bool AllDay);

    public sealed record CourseSummaryResponse(Guid Id, string Title, string Slug, string ShortDescription,
        string? ThumbnailUrl, Guid DepartmentId, string Department, string DepartmentSlug, string Category,
        string Difficulty, string Language, int DurationMinutes, decimal Price, decimal? DiscountPrice,
        bool CertificateAvailable, string? InstructorName, int EnrollmentCount);
}