using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorStudentService(ApplicationDbContext dbContext)
{
    public async Task<List<InstructorStudentDto>> GetEnrolledStudentsAsync(
        Guid instructorProfileId,
        Guid courseId,
        InstructorStudentFilter filter,
        CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);

        var query = dbContext.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .Where(e => e.CourseId == courseId);

        if (filter.Status.HasValue) query = query.Where(e => e.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(e => e.Student.FirstName.Contains(filter.Search!) || e.Student.LastName.Contains(filter.Search!) || e.Student.Email.Contains(filter.Search!));

        var enrollments = await query
            .OrderByDescending(e => e.EnrolledAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        var studentIds = enrollments.Select(e => e.StudentUserId).Distinct().ToList();

        var progressMap = await GetProgressMapAsync(studentIds, courseId, cancellationToken);
        var gradeMap = await GetGradeMapAsync(studentIds, courseId, cancellationToken);
        var lastActivityMap = await GetLastActivityMapAsync(studentIds, courseId, cancellationToken);

        return enrollments.Select(e =>
        {
            progressMap.TryGetValue(e.StudentUserId, out var progress);
            gradeMap.TryGetValue(e.StudentUserId, out var grade);
            lastActivityMap.TryGetValue(e.StudentUserId, out var lastActivity);

            return new InstructorStudentDto
            {
                StudentId = e.StudentUserId,
                StudentName = $"{e.Student.FirstName} {e.Student.LastName}".Trim(),
                StudentEmail = e.Student.Email,
                EnrollmentId = e.Id,
                EnrollmentDate = e.EnrolledAtUtc,
                EnrollmentStatus = e.Status,
                ProgressPercent = progress?.WatchedPercent ?? 0,
                CompletedLessons = progress?.CompletedLessons ?? 0,
                TotalLessons = progress?.TotalLessons ?? 0,
                AverageGrade = grade?.AverageGrade,
                GradeCompletionStatus = grade?.GradeCompletionStatus,
                LastActivityAt = lastActivity
            };
        }).ToList();
    }

    public async Task<int> CountEnrolledStudentsAsync(Guid instructorProfileId, Guid courseId, InstructorStudentFilter filter, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);

        var query = dbContext.Enrollments
            .Where(e => e.CourseId == courseId);

        if (filter.Status.HasValue) query = query.Where(e => e.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(e => e.Student.FirstName.Contains(filter.Search!) || e.Student.LastName.Contains(filter.Search!) || e.Student.Email.Contains(filter.Search!));

        return await query.CountAsync(cancellationToken);
    }

    public async Task<InstructorStudentDetailDto?> GetStudentDetailAsync(Guid instructorProfileId, Guid courseId, Guid studentId, CancellationToken cancellationToken)
    {
        await VerifyInstructorCanManageStudents(instructorProfileId, courseId, cancellationToken);

        var enrollment = await dbContext.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .FirstOrDefaultAsync(e => e.CourseId == courseId && e.StudentUserId == studentId, cancellationToken);

        if (enrollment is null) return null;

        var progress = await GetStudentProgressAsync(studentId, courseId, cancellationToken);
        var grades = await GetStudentGradesAsync(studentId, courseId, cancellationToken);
        var submissions = await GetStudentSubmissionsAsync(studentId, courseId, cancellationToken);
        var liveClassAttendance = await GetLiveClassAttendanceAsync(studentId, courseId, cancellationToken);
        var lastActivity = await GetLastActivityAsync(studentId, courseId, cancellationToken);

        return new InstructorStudentDetailDto
        {
            StudentId = enrollment.StudentUserId,
            StudentName = $"{enrollment.Student.FirstName} {enrollment.Student.LastName}".Trim(),
            StudentEmail = enrollment.Student.Email,
            EnrollmentId = enrollment.Id,
            EnrollmentDate = enrollment.EnrolledAtUtc,
            EnrollmentStatus = enrollment.Status,
            EnrollmentMethod = enrollment.Method,
            AmountPaid = enrollment.AmountPaid,
            Currency = enrollment.Currency,
            Progress = progress,
            Grades = grades,
            Submissions = submissions,
            LiveClassAttendance = liveClassAttendance,
            LastActivityAt = lastActivity
        };
    }

    public async Task<List<InstructorCourseStudentSummary>> GetAllCourseStudentsSummaryAsync(Guid instructorProfileId, CancellationToken cancellationToken)
    {
        var courseIds = await dbContext.InstructorCourseAssignments
            .Where(a => a.InstructorProfileId == instructorProfileId && a.CanManageStudents)
            .Select(a => a.CourseId)
            .ToListAsync(cancellationToken);

        var enrollments = await dbContext.Enrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .Where(e => courseIds.Contains(e.CourseId))
            .ToListAsync(cancellationToken);

        var studentIds = enrollments.Select(e => e.StudentUserId).Distinct().ToList();
        var progressMap = await GetProgressMapAsync(studentIds, null, cancellationToken);
        var gradeMap = await GetGradeMapAsync(studentIds, null, cancellationToken);

        return enrollments.GroupBy(e => e.CourseId).Select(g =>
        {
            var course = g.First().Course;
            var courseEnrollments = g.ToList();
            var totalStudents = courseEnrollments.Count;
            var activeStudents = courseEnrollments.Count(e => e.Status == EnrollmentStatus.Active);
            var completedStudents = courseEnrollments.Count(e => e.Status == EnrollmentStatus.Completed);
            var avgProgress = courseEnrollments.Any()
                ? courseEnrollments.Average(e => progressMap.TryGetValue(e.StudentUserId, out var p) ? p.WatchedPercent : 0)
                : 0;
            var avgGrade = courseEnrollments.Any()
                ? courseEnrollments.Average(e => gradeMap.TryGetValue(e.StudentUserId, out var gr) ? gr.AverageGrade ?? 0 : 0)
                : 0;

            return new InstructorCourseStudentSummary(
                course.Id,
                course.Title,
                totalStudents,
                activeStudents,
                completedStudents,
                Math.Round(avgProgress, 1),
                Math.Round(avgGrade, 1)
            );
        }).ToList();
    }

    private async Task VerifyInstructorCanManageStudents(Guid instructorProfileId, Guid courseId, CancellationToken cancellationToken)
    {
        var assignment = await dbContext.InstructorCourseAssignments
            .FirstOrDefaultAsync(a => a.InstructorProfileId == instructorProfileId && a.CourseId == courseId, cancellationToken);
        if (assignment is null)
            throw new InvalidOperationException("You are not authorized to manage students in this course.");
        if (!assignment.CanManageStudents)
            throw new InvalidOperationException("You do not have permission to manage students in this course.");
    }

    private async Task<Dictionary<Guid, StudentProgressSummary>> GetProgressMapAsync(List<Guid> studentIds, Guid? courseId, CancellationToken cancellationToken)
    {
        var query = dbContext.LessonProgress
            .Where(lp => studentIds.Contains(lp.StudentUserId));

        if (courseId.HasValue)
        {
            var lessonIds = await dbContext.CourseLessons
                .Where(l => l.Section.CourseId == courseId.Value)
                .Select(l => l.Id)
                .ToListAsync(cancellationToken);
            query = query.Where(lp => lessonIds.Contains(lp.LessonId));
        }

        var progress = await query
            .GroupBy(lp => lp.StudentUserId)
            .Select(g => new StudentProgressSummary(
                g.Key,
                (decimal)g.Average(lp => lp.WatchedPercent),
                g.Count(lp => lp.WatchedPercent >= 100 || lp.CompletedAtUtc != default),
                g.Count()
            ))
            .ToDictionaryAsync(p => p.StudentId, cancellationToken);

        return progress;
    }

    private async Task<Dictionary<Guid, StudentGradeSummary>> GetGradeMapAsync(List<Guid> studentIds, Guid? courseId, CancellationToken cancellationToken)
    {
        var query = dbContext.StudentCourseGrades
            .Where(g => studentIds.Contains(g.StudentUserId));

        if (courseId.HasValue) query = query.Where(g => g.CourseId == courseId.Value);

        var grades = await query
            .GroupBy(g => g.StudentUserId)
            .Select(g => new StudentGradeSummary(
                g.Key,
                g.Average(gr => gr.FinalPercentage),
                g.Max(gr => gr.CompletionStatus)
            ))
            .ToDictionaryAsync(p => p.StudentId, cancellationToken);

        return grades;
    }

    private async Task<Dictionary<Guid, DateTimeOffset?>> GetLastActivityMapAsync(List<Guid> studentIds, Guid? courseId, CancellationToken cancellationToken)
    {
        var query = dbContext.LessonProgress
            .Where(lp => studentIds.Contains(lp.StudentUserId) && lp.LastAccessedAtUtc.HasValue);

        if (courseId.HasValue)
        {
            var lessonIds = await dbContext.CourseLessons
                .Where(l => l.Section.CourseId == courseId.Value)
                .Select(l => l.Id)
                .ToListAsync(cancellationToken);
            query = query.Where(lp => lessonIds.Contains(lp.LessonId));
        }

        var lastActivities = await query
            .GroupBy(lp => lp.StudentUserId)
            .Select(g => new { StudentId = g.Key, LastActivity = g.Max(lp => lp.LastAccessedAtUtc) })
            .ToDictionaryAsync(x => x.StudentId, x => x.LastActivity, cancellationToken);

        return lastActivities;
    }

    private async Task<StudentProgressDetail> GetStudentProgressAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var lessonIds = await dbContext.CourseLessons
            .Where(l => l.Section.CourseId == courseId)
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        var progress = await dbContext.LessonProgress
            .Where(lp => lp.StudentUserId == studentId && lessonIds.Contains(lp.LessonId))
            .ToListAsync(cancellationToken);

        var total = lessonIds.Count;
        var completed = progress.Count(p => p.WatchedPercent >= 100 || p.CompletedAtUtc != default);
        var watchedPercent = progress.Any() ? progress.Average(p => p.WatchedPercent) : 0;

        var lessonDetails = progress.Select(p => new LessonProgressDetail(
            p.LessonId,
            p.Lesson?.Title ?? "Unknown",
            p.WatchedPercent >= 100 || p.CompletedAtUtc != default,
            (decimal)p.WatchedPercent,
            p.LastAccessedAtUtc
        )).ToList();

        return new StudentProgressDetail(
            total,
            completed,
            total > 0 ? Math.Round((decimal)completed / total * 100, 1) : 0,
            Math.Round((decimal)watchedPercent, 1),
            lessonDetails
        );
    }

    private async Task<List<StudentGradeDetail>> GetStudentGradesAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var grades = await dbContext.StudentCourseGrades
            .Where(g => g.StudentUserId == studentId && g.CourseId == courseId)
            .Include(g => g.Course)
            .ToListAsync(cancellationToken);

        return grades.Select(g => new StudentGradeDetail(
            g.CourseId,
            g.Course?.Title ?? "Unknown",
            g.FinalPercentage,
            g.LetterGrade,
            g.GpaPoints,
            g.CompletionStatus,
            g.ManualAdjustmentPercent
        )).ToList();
    }

    private async Task<List<StudentSubmissionDetail>> GetStudentSubmissionsAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var submissions = await dbContext.AssignmentSubmissions
            .Include(s => s.Assignment)
            .Where(s => s.StudentUserId == studentId && s.Assignment.CourseId == courseId)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .ToListAsync(cancellationToken);

        return submissions.Select(s => new StudentSubmissionDetail(
            s.AssignmentId,
            s.Assignment.Title,
            s.SubmittedAtUtc,
            s.Status,
            s.Score,
            s.Assignment.MaxScore,
            s.Feedback
        )).ToList();
    }

    private async Task<List<LiveClassAttendanceDetail>> GetLiveClassAttendanceAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var liveClassIds = await dbContext.LiveClasses
            .Where(lc => lc.CourseId == courseId)
            .Select(lc => lc.Id)
            .ToListAsync(cancellationToken);

        var attendance = await dbContext.LiveClassAttendees
            .Include(a => a.LiveClass)
            .Where(a => a.StudentUserId == studentId && liveClassIds.Contains(a.LiveClassId))
            .OrderByDescending(a => a.JoinedAtUtc)
            .ToListAsync(cancellationToken);

        return attendance.Select(a => new LiveClassAttendanceDetail(
            a.LiveClassId,
            a.LiveClass.Title,
            a.LiveClass.ScheduledAtUtc,
            a.JoinedAtUtc,
            a.LeftAtUtc,
            a.DurationSeconds / 60,
            a.Completed
        )).ToList();
    }

    private async Task<DateTimeOffset?> GetLastActivityAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken)
    {
        var lessonIds = await dbContext.CourseLessons
            .Where(l => l.Section.CourseId == courseId)
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        return await dbContext.LessonProgress
            .Where(lp => lp.StudentUserId == studentId && lessonIds.Contains(lp.LessonId) && lp.LastAccessedAtUtc.HasValue)
            .MaxAsync(lp => lp.LastAccessedAtUtc, cancellationToken);
    }
}

public sealed record InstructorStudentFilter
{
    public EnrollmentStatus? Status { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;

    public InstructorStudentFilter(EnrollmentStatus? status = null, string? search = null, int page = 1, int pageSize = 20)
    {
        Status = status;
        Search = search;
        Page = page;
        PageSize = pageSize;
    }
}

public sealed class InstructorStudentDto
{
    public Guid StudentId { get; init; }
    public string StudentName { get; init; } = string.Empty;
    public string StudentEmail { get; init; } = string.Empty;
    public Guid EnrollmentId { get; init; }
    public DateTimeOffset EnrollmentDate { get; init; }
    public EnrollmentStatus EnrollmentStatus { get; init; }
    public decimal ProgressPercent { get; init; }
    public int CompletedLessons { get; init; }
    public int TotalLessons { get; init; }
    public decimal? AverageGrade { get; init; }
    public GradeCompletionStatus? GradeCompletionStatus { get; init; }
    public DateTimeOffset? LastActivityAt { get; init; }
}

public sealed class InstructorStudentDetailDto
{
    public Guid StudentId { get; init; }
    public string StudentName { get; init; } = string.Empty;
    public string StudentEmail { get; init; } = string.Empty;
    public Guid EnrollmentId { get; init; }
    public DateTimeOffset EnrollmentDate { get; init; }
    public EnrollmentStatus EnrollmentStatus { get; init; }
    public EnrollmentMethod EnrollmentMethod { get; init; }
    public decimal AmountPaid { get; init; }
    public string Currency { get; init; } = string.Empty;
    public StudentProgressDetail Progress { get; init; } = null!;
    public List<StudentGradeDetail> Grades { get; init; } = new();
    public List<StudentSubmissionDetail> Submissions { get; init; } = new();
    public List<LiveClassAttendanceDetail> LiveClassAttendance { get; init; } = new();
    public DateTimeOffset? LastActivityAt { get; init; }
}

public sealed class StudentProgressSummary
{
    public Guid StudentId { get; init; }
    public decimal WatchedPercent { get; init; }
    public int CompletedLessons { get; init; }
    public int TotalLessons { get; init; }

    public StudentProgressSummary(Guid studentId, decimal watchedPercent, int completedLessons, int totalLessons)
    {
        StudentId = studentId;
        WatchedPercent = watchedPercent;
        CompletedLessons = completedLessons;
        TotalLessons = totalLessons;
    }
}

public sealed class StudentGradeSummary
{
    public Guid StudentId { get; init; }
    public decimal? AverageGrade { get; init; }
    public GradeCompletionStatus? GradeCompletionStatus { get; init; }

    public StudentGradeSummary(Guid studentId, decimal? averageGrade, GradeCompletionStatus? gradeCompletionStatus)
    {
        StudentId = studentId;
        AverageGrade = averageGrade;
        GradeCompletionStatus = gradeCompletionStatus;
    }
}

public sealed class StudentProgressDetail
{
    public int TotalLessons { get; init; }
    public int CompletedLessons { get; init; }
    public decimal OverallProgress { get; init; }
    public decimal AverageWatchedPercent { get; init; }
    public List<LessonProgressDetail> Lessons { get; init; } = new();

    public StudentProgressDetail(int totalLessons, int completedLessons, decimal overallProgress, decimal averageWatchedPercent, List<LessonProgressDetail> lessons)
    {
        TotalLessons = totalLessons;
        CompletedLessons = completedLessons;
        OverallProgress = overallProgress;
        AverageWatchedPercent = averageWatchedPercent;
        Lessons = lessons;
    }
}

public sealed class LessonProgressDetail
{
    public Guid LessonId { get; init; }
    public string LessonTitle { get; init; } = string.Empty;
    public bool IsCompleted { get; init; }
    public decimal WatchedPercent { get; init; }
    public DateTimeOffset? LastAccessedAt { get; init; }

    public LessonProgressDetail(Guid lessonId, string lessonTitle, bool isCompleted, decimal watchedPercent, DateTimeOffset? lastAccessedAt)
    {
        LessonId = lessonId;
        LessonTitle = lessonTitle;
        IsCompleted = isCompleted;
        WatchedPercent = watchedPercent;
        LastAccessedAt = lastAccessedAt;
    }
}

public sealed class StudentGradeDetail
{
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public decimal FinalPercentage { get; init; }
    public string? LetterGrade { get; init; }
    public decimal? GpaPoints { get; init; }
    public GradeCompletionStatus GradeCompletionStatus { get; init; }
    public decimal? ManualAdjustment { get; init; }

    public StudentGradeDetail(Guid courseId, string courseTitle, decimal finalPercentage, string? letterGrade, decimal? gpaPoints, GradeCompletionStatus gradeCompletionStatus, decimal? manualAdjustment)
    {
        CourseId = courseId;
        CourseTitle = courseTitle;
        FinalPercentage = finalPercentage;
        LetterGrade = letterGrade;
        GpaPoints = gpaPoints;
        GradeCompletionStatus = gradeCompletionStatus;
        ManualAdjustment = manualAdjustment;
    }
}

public sealed class StudentSubmissionDetail
{
    public Guid AssignmentId { get; init; }
    public string AssignmentTitle { get; init; } = string.Empty;
    public DateTimeOffset SubmittedAt { get; init; }
    public AssignmentSubmissionStatus Status { get; init; }
    public decimal? Score { get; init; }
    public decimal MaxScore { get; init; }
    public string? Feedback { get; init; }

    public StudentSubmissionDetail(Guid assignmentId, string assignmentTitle, DateTimeOffset submittedAt, AssignmentSubmissionStatus status, decimal? score, decimal maxScore, string? feedback)
    {
        AssignmentId = assignmentId;
        AssignmentTitle = assignmentTitle;
        SubmittedAt = submittedAt;
        Status = status;
        Score = score;
        MaxScore = maxScore;
        Feedback = feedback;
    }
}

public sealed class LiveClassAttendanceDetail
{
    public Guid LiveClassId { get; init; }
    public string LiveClassTitle { get; init; } = string.Empty;
    public DateTimeOffset ScheduledAt { get; init; }
    public DateTimeOffset JoinedAt { get; init; }
    public DateTimeOffset? LeftAt { get; init; }
    public int DurationMinutes { get; init; }
    public bool Completed { get; init; }

    public LiveClassAttendanceDetail(Guid liveClassId, string liveClassTitle, DateTimeOffset scheduledAt, DateTimeOffset joinedAt, DateTimeOffset? leftAt, int durationMinutes, bool completed)
    {
        LiveClassId = liveClassId;
        LiveClassTitle = liveClassTitle;
        ScheduledAt = scheduledAt;
        JoinedAt = joinedAt;
        LeftAt = leftAt;
        DurationMinutes = durationMinutes;
        Completed = completed;
    }
}

public sealed class InstructorCourseStudentSummary
{
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public int TotalStudents { get; init; }
    public int ActiveStudents { get; init; }
    public int CompletedStudents { get; init; }
    public decimal AverageProgress { get; init; }
    public decimal AverageGrade { get; init; }

    public InstructorCourseStudentSummary(Guid courseId, string courseTitle, int totalStudents, int activeStudents, int completedStudents, decimal averageProgress, decimal averageGrade)
    {
        CourseId = courseId;
        CourseTitle = courseTitle;
        TotalStudents = totalStudents;
        ActiveStudents = activeStudents;
        CompletedStudents = completedStudents;
        AverageProgress = averageProgress;
        AverageGrade = averageGrade;
    }
}