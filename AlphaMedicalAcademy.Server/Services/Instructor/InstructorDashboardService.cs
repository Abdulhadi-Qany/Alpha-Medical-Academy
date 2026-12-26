using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorDashboardService(ApplicationDbContext dbContext)
{
    public async Task<InstructorDashboardData> GetDashboardAsync(Guid instructorProfileId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var fromDate = from ?? DateTimeOffset.UtcNow.AddMonths(-1);
        var toDate = to ?? DateTimeOffset.UtcNow;

        var courseIds = await dbContext.InstructorCourseAssignments
            .Where(a => a.InstructorProfileId == instructorProfileId)
            .Select(a => a.CourseId)
            .ToListAsync(cancellationToken);

        if (courseIds.Count == 0)
        {
            return new InstructorDashboardData(
                instructorProfileId,
                fromDate,
                toDate,
                0, 0, 0, 0, 0, 0, 0,
                0, 0, 0, 0, 0,
                0, 0,
                new List<DashboardDailyEarnings>(),
                new List<DashboardCourseEarningsSummary>()
            );
        }

        var courses = await dbContext.Courses
            .Where(c => courseIds.Contains(c.Id))
            .ToListAsync(cancellationToken);

        var publishedCourses = courses.Count(c => c.Status == CourseStatus.Published);
        var draftCourses = courses.Count(c => c.Status == CourseStatus.Draft);
        var pendingApprovals = courses.Count(c => c.Status == CourseStatus.PendingReview);
        var totalLessons = await dbContext.CourseLessons
            .Where(l => courseIds.Contains(l.Section.CourseId))
            .CountAsync(cancellationToken);

        var enrollments = await dbContext.Enrollments
            .Where(e => courseIds.Contains(e.CourseId))
            .ToListAsync(cancellationToken);

        var totalEnrolledStudents = enrollments.Select(e => e.StudentUserId).Distinct().Count();
        var activeStudents = enrollments.Count(e => e.Status == EnrollmentStatus.Active);
        var completedEnrollments = enrollments.Count(e => e.Status == EnrollmentStatus.Completed);
        var completionRate = totalEnrolledStudents > 0 ? (decimal)completedEnrollments / totalEnrolledStudents * 100 : 0;

        var reviews = await dbContext.CourseReviews
            .Where(r => courseIds.Contains(r.CourseId))
            .ToListAsync(cancellationToken);
        var averageRating = reviews.Count > 0 ? (decimal)reviews.Average(r => r.Rating) : 0m;

        var assignmentSubmissions = await dbContext.AssignmentSubmissions
            .Where(s => courseIds.Contains(s.Assignment!.CourseId) && s.SubmittedAtUtc >= fromDate && s.SubmittedAtUtc <= toDate)
            .CountAsync(cancellationToken);

        var pendingGrading = await dbContext.AssignmentSubmissions
            .Where(s => courseIds.Contains(s.Assignment!.CourseId) && s.Status == AssignmentSubmissionStatus.Submitted)
            .CountAsync(cancellationToken);

        var upcomingLiveClasses = await dbContext.LiveClasses
            .Where(lc => lc.InstructorProfileId == instructorProfileId && lc.Status == LiveClassStatus.Scheduled && lc.ScheduledAtUtc >= DateTimeOffset.UtcNow)
            .CountAsync(cancellationToken);

        var earnings = await dbContext.InstructorEarnings
            .Where(e => e.InstructorProfileId == instructorProfileId && e.CreatedAtUtc >= fromDate && e.CreatedAtUtc <= toDate)
            .ToListAsync(cancellationToken);
        var totalEarnings = earnings.Sum(e => e.InstructorShare);
        var pendingEarnings = earnings.Where(e => e.PayoutId == null).Sum(e => e.InstructorShare);

        var earningsByDay = earnings
            .GroupBy(e => e.CreatedAtUtc.Date)
            .Select(g => new DashboardDailyEarnings(g.Key, g.Sum(e => e.InstructorShare)))
            .OrderBy(d => d.Date)
            .ToList();

        var topCourses = courses
            .Select(c => new DashboardCourseEarningsSummary(
                c.Id,
                c.Title,
                enrollments.Count(e => e.CourseId == c.Id),
                enrollments.Count(e => e.CourseId == c.Id) > 0
                    ? (decimal)enrollments.Count(e => e.CourseId == c.Id && e.Status == EnrollmentStatus.Completed) / enrollments.Count(e => e.CourseId == c.Id) * 100
                    : 0,
                reviews.Where(r => r.CourseId == c.Id).Any()
                    ? (decimal)reviews.Where(r => r.CourseId == c.Id).Average(r => r.Rating)
                    : 0,
                earnings.Where(e => e.CourseId == c.Id).Sum(e => e.InstructorShare)
            ))
            .OrderByDescending(c => c.Earnings)
            .Take(5)
            .ToList();

        return new InstructorDashboardData(
            instructorProfileId,
            fromDate,
            toDate,
            courses.Count,
            publishedCourses,
            draftCourses,
            pendingApprovals,
            totalEnrolledStudents,
            activeStudents,
            Math.Round(completionRate, 1),
            Math.Round(averageRating, 1),
            assignmentSubmissions,
            pendingGrading,
            upcomingLiveClasses,
            totalLessons,
            totalEarnings,
            pendingEarnings,
            earningsByDay,
            topCourses);
    }
}

public sealed class InstructorDashboardData
{
    public Guid InstructorProfileId { get; init; }
    public DateTimeOffset FromDate { get; init; }
    public DateTimeOffset ToDate { get; init; }
    public int TotalCourses { get; init; }
    public int PublishedCourses { get; init; }
    public int DraftCourses { get; init; }
    public int PendingApprovals { get; init; }
    public int TotalEnrolledStudents { get; init; }
    public int ActiveStudents { get; init; }
    public decimal CompletionRate { get; init; }
    public decimal AverageRating { get; init; }
    public int AssignmentSubmissions { get; init; }
    public int PendingGrading { get; init; }
    public int UpcomingLiveClasses { get; init; }
    public int TotalLessons { get; init; }
    public decimal TotalEarnings { get; init; }
    public decimal PendingEarnings { get; init; }
    public List<DashboardDailyEarnings> EarningsByDay { get; init; } = new();
    public List<DashboardCourseEarningsSummary> TopCourses { get; init; } = new();

    public InstructorDashboardData(
        Guid instructorProfileId,
        DateTimeOffset fromDate,
        DateTimeOffset toDate,
        int totalCourses,
        int publishedCourses,
        int draftCourses,
        int pendingApprovals,
        int totalEnrolledStudents,
        int activeStudents,
        decimal completionRate,
        decimal averageRating,
        int assignmentSubmissions,
        int pendingGrading,
        int upcomingLiveClasses,
        int totalLessons,
        decimal totalEarnings,
        decimal pendingEarnings,
        List<DashboardDailyEarnings> earningsByDay,
        List<DashboardCourseEarningsSummary> topCourses)
    {
        InstructorProfileId = instructorProfileId;
        FromDate = fromDate;
        ToDate = toDate;
        TotalCourses = totalCourses;
        PublishedCourses = publishedCourses;
        DraftCourses = draftCourses;
        PendingApprovals = pendingApprovals;
        TotalEnrolledStudents = totalEnrolledStudents;
        ActiveStudents = activeStudents;
        CompletionRate = completionRate;
        AverageRating = averageRating;
        AssignmentSubmissions = assignmentSubmissions;
        PendingGrading = pendingGrading;
        UpcomingLiveClasses = upcomingLiveClasses;
        TotalLessons = totalLessons;
        TotalEarnings = totalEarnings;
        PendingEarnings = pendingEarnings;
        EarningsByDay = earningsByDay;
        TopCourses = topCourses;
    }
}

public sealed class DashboardDailyEarnings
{
    public DateTime Date { get; init; }
    public decimal Earnings { get; init; }

    public DashboardDailyEarnings(DateTime date, decimal earnings)
    {
        Date = date;
        Earnings = earnings;
    }
}

public sealed class DashboardCourseEarningsSummary
{
    public Guid CourseId { get; init; }
    public string CourseTitle { get; init; } = string.Empty;
    public int EnrolledStudents { get; init; }
    public decimal CompletionRate { get; init; }
    public decimal AverageRating { get; init; }
    public decimal Earnings { get; init; }

    public DashboardCourseEarningsSummary(Guid courseId, string courseTitle, int enrolledStudents, decimal completionRate, decimal averageRating, decimal earnings)
    {
        CourseId = courseId;
        CourseTitle = courseTitle;
        EnrolledStudents = enrolledStudents;
        CompletionRate = completionRate;
        AverageRating = averageRating;
        Earnings = earnings;
    }
}