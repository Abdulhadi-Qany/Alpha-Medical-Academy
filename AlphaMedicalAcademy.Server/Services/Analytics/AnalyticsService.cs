using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AlphaMedicalAcademy.Server.Services.Analytics;

public sealed record ReportColumn(string Key, string Label);

public sealed record ReportTable(string Title, IReadOnlyList<ReportColumn> Columns, IReadOnlyList<string[]> Rows);

public sealed record AnalyticsFilter(
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    Guid? DepartmentId = null,
    Guid? CourseId = null,
    Guid? InstructorProfileId = null,
    Guid? StudentId = null);

public static class AnalyticsCatalog
{
    public static readonly (string Key, string Label, string Group)[] Reports =
    [
        ("enrollment", "Student enrollment", "Academic"),
        ("completion", "Course completion", "Academic"),
        ("performance", "Student performance", "Academic"),
        ("exam-results", "Examination results", "Academic"),
        ("assignment-performance", "Assignment performance", "Academic"),
        ("instructor-performance", "Instructor performance", "Academic"),
        ("department-performance", "Department performance", "Academic"),
        ("course-popularity", "Course popularity", "Academic"),
        ("learning-hours", "Learning hours", "Academic"),
        ("certificate-issuance", "Certificate issuance", "Academic"),
        ("revenue", "Revenue", "Financial"),
        ("course-sales", "Course sales", "Financial"),
        ("subscription-revenue", "Subscription revenue", "Financial"),
        ("refunds", "Refunds", "Financial"),
        ("pending-transactions", "Pending transactions", "Financial"),
        ("instructor-earnings", "Instructor earnings", "Financial"),
        ("user-registrations", "User registrations", "Platform"),
        ("active-users", "Active users", "Platform"),
        ("login-activity", "Login activity", "Platform"),
        ("engagement", "User engagement", "Platform"),
        ("course-activity", "Course activity", "Platform"),
        ("learning-trends", "Learning trends", "Platform")
    ];
}

public sealed class AnalyticsService(ApplicationDbContext dbContext)
{
    static AnalyticsService()
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<ReportTable> GetAsync(string report, AnalyticsFilter filter, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var from = filter.From ?? now.AddDays(-90);
        var to = filter.To ?? now;

        var courses = CoursesQuery(filter);
        var courseIds = courses.Select(c => c.Id);

        return report switch
        {
            "enrollment" => await EnrollmentAsync(courses, filter, cancellationToken),
            "completion" => await CompletionAsync(courses, filter, cancellationToken),
            "performance" => await PerformanceAsync(filter, from, to, cancellationToken),
            "exam-results" => await ExamResultsAsync(courseIds, from, to, cancellationToken),
            "assignment-performance" => await AssignmentPerformanceAsync(courseIds, from, to, cancellationToken),
            "instructor-performance" => await InstructorPerformanceAsync(filter, cancellationToken),
            "department-performance" => await DepartmentPerformanceAsync(filter, from, to, cancellationToken),
            "course-popularity" => await CoursePopularityAsync(courses, from, to, cancellationToken),
            "learning-hours" => await LearningHoursAsync(courseIds, from, to, cancellationToken),
            "certificate-issuance" => await CertificateIssuanceAsync(courseIds, from, to, cancellationToken),
            "revenue" => await RevenueAsync(from, to, cancellationToken),
            "course-sales" => await CourseSalesAsync(courses, from, to, cancellationToken),
            "subscription-revenue" => await SubscriptionRevenueAsync(from, to, cancellationToken),
            "refunds" => await RefundsAsync(courseIds, from, to, cancellationToken),
            "pending-transactions" => await PendingTransactionsAsync(from, to, cancellationToken),
            "instructor-earnings" => await InstructorEarningsAsync(filter, from, to, cancellationToken),
            "user-registrations" => await UserRegistrationsAsync(from, to, cancellationToken),
            "active-users" => await ActiveUsersAsync(from, to, cancellationToken),
            "login-activity" => await LoginActivityAsync(from, to, cancellationToken),
            "engagement" => await EngagementAsync(from, to, cancellationToken),
            "course-activity" => await CourseActivityAsync(courseIds, from, to, cancellationToken),
            "learning-trends" => await LearningTrendsAsync(from, to, cancellationToken),
            _ => throw new InvalidOperationException($"Unknown report '{report}'.")
        };
    }

    public byte[] ExportCsv(ReportTable table)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(string.Join(",", table.Columns.Select(c => Escape(c.Label))));
        foreach (var row in table.Rows) sb.AppendLine(string.Join(",", row.Select(Escape)));
        return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
    }

    public byte[] ExportExcel(ReportTable table)
    {
        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("Report");
        for (var c = 0; c < table.Columns.Count; c++) ws.Cells[1, c + 1].Value = table.Columns[c].Label;
        for (var r = 0; r < table.Rows.Count; r++)
            for (var c = 0; c < table.Rows[r].Length; c++)
                ws.Cells[r + 2, c + 1].Value = table.Rows[r][c];
        ws.Cells[ws.Dimension.Address].AutoFitColumns();
        return package.GetAsByteArray();
    }

    public byte[] ExportPdf(ReportTable table)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Helvetica"));
                page.Header().Column(col =>
                {
                    col.Item().Text(table.Title).Bold().FontSize(15).FontColor(Colors.Blue.Darken2);
                    col.Item().Text($"Generated {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm} UTC · {table.Rows.Count} rows").FontSize(8).FontColor(Colors.Grey.Darken1);
                    col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                });
                page.Content().Table(t =>
                {
                    t.ColumnsDefinition(cd => { foreach (var _ in table.Columns) cd.RelativeColumn(); });
                    t.Header(h => { foreach (var col in table.Columns) h.Cell().Element(Cell).Text(col.Label).Bold(); });
                    foreach (var row in table.Rows)
                        foreach (var cell in row) t.Cell().Element(Cell).Text(cell);
                    static IContainer Cell(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(2).PaddingHorizontal(3);
                });
                page.Footer().AlignCenter().Text(x => { x.Span("Page ").FontSize(8); x.CurrentPageNumber().FontSize(8); x.Span(" of ").FontSize(8); x.TotalPages().FontSize(8); });
            });
        });
        return document.GeneratePdf();
    }

    private IQueryable<Course> CoursesQuery(AnalyticsFilter filter)
    {
        var query = dbContext.Courses.AsNoTracking().Include(c => c.Department).AsQueryable();
        if (filter.DepartmentId.HasValue) query = query.Where(c => c.DepartmentId == filter.DepartmentId.Value);
        if (filter.CourseId.HasValue) query = query.Where(c => c.Id == filter.CourseId.Value);
        if (filter.InstructorProfileId.HasValue)
        {
            var instructorCourses = dbContext.InstructorCourseAssignments
                .Where(a => a.InstructorProfileId == filter.InstructorProfileId.Value).Select(a => a.CourseId);
            query = query.Where(c => instructorCourses.Contains(c.Id));
        }
        return query;
    }

    private async Task<ReportTable> EnrollmentAsync(IQueryable<Course> courses, AnalyticsFilter filter, CancellationToken ct)
    {
        var courseRows = await courses.OrderBy(c => c.Title)
            .Select(c => new { c.Id, c.Title, Department = c.Department.Name })
            .ToListAsync(ct);
        var courseIds = courseRows.Select(c => c.Id).ToArray();
        var enrollmentQuery = dbContext.Enrollments.AsNoTracking().Where(e => courseIds.Contains(e.CourseId));
        if (filter.StudentId.HasValue)
            enrollmentQuery = enrollmentQuery.Where(e => e.StudentUserId == filter.StudentId.Value);
        var aggregates = await enrollmentQuery
            .GroupBy(e => e.CourseId)
            .Select(group => new
            {
                CourseId = group.Key,
                Total = group.Count(),
                Active = group.Count(e => e.Status == EnrollmentStatus.Active),
                Completed = group.Count(e => e.Status == EnrollmentStatus.Completed)
            })
            .ToListAsync(ct);
        var lookup = aggregates.ToDictionary(a => a.CourseId);
        var rows = courseRows.Select(course =>
        {
            lookup.TryGetValue(course.Id, out var aggregate);
            return new[] { course.Title, course.Department, (aggregate?.Total ?? 0).ToString(),
                (aggregate?.Active ?? 0).ToString(), (aggregate?.Completed ?? 0).ToString() };
        }).ToList();
        return Table("Student enrollment", ["Course", "Department", "Enrolled", "Active", "Completed"], rows);
    }

    private async Task<ReportTable> CompletionAsync(IQueryable<Course> courses, AnalyticsFilter filter, CancellationToken ct)
    {
        var courseRows = await courses.OrderBy(c => c.Title)
            .Select(c => new { c.Id, c.Title })
            .ToListAsync(ct);
        var courseIds = courseRows.Select(c => c.Id).ToArray();
        var enrollmentQuery = dbContext.Enrollments.AsNoTracking().Where(e => courseIds.Contains(e.CourseId));
        if (filter.StudentId.HasValue)
            enrollmentQuery = enrollmentQuery.Where(e => e.StudentUserId == filter.StudentId.Value);
        var aggregates = await enrollmentQuery
            .GroupBy(e => e.CourseId)
            .Select(group => new
            {
                CourseId = group.Key,
                Total = group.Count(),
                Completed = group.Count(e => e.Status == EnrollmentStatus.Completed)
            })
            .ToListAsync(ct);
        var lookup = aggregates.ToDictionary(a => a.CourseId);
        var rows = courseRows.Select(course =>
        {
            lookup.TryGetValue(course.Id, out var aggregate);
            var total = aggregate?.Total ?? 0;
            var completed = aggregate?.Completed ?? 0;
            var rate = total == 0 ? 0d : Math.Round(completed * 100d / total, 1);
            return new[] { course.Title, total.ToString(), completed.ToString(), $"{rate}%"} ;
        }).ToList();
        return Table("Course completion", ["Course", "Enrolled", "Completed", "Completion rate"], rows);
    }

    private async Task<ReportTable> PerformanceAsync(AnalyticsFilter filter, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var enrollments = dbContext.Enrollments.AsNoTracking()
            .Where(e => e.EnrolledAtUtc >= from && e.EnrolledAtUtc <= to)
            .Where(e => !filter.CourseId.HasValue || e.CourseId == filter.CourseId.Value)
            .Where(e => !filter.StudentId.HasValue || e.StudentUserId == filter.StudentId.Value)
            .Select(e => e.StudentUserId).Distinct();
        var rows = new List<string[]>();
        foreach (var studentId in await enrollments.ToListAsync(ct))
        {
            var student = await dbContext.Users.AsNoTracking().Where(u => u.Id == studentId).Select(u => $"{u.FirstName} {u.LastName}").FirstOrDefaultAsync(ct);
            var assessments = dbContext.AssessmentAttempts.AsNoTracking().Where(a => a.StudentUserId == studentId && a.SubmittedAtUtc >= from && a.SubmittedAtUtc <= to);
            var exams = dbContext.ExamAttempts.AsNoTracking().Where(a => a.StudentUserId == studentId && a.SubmittedAtUtc != null);
            var aAvg = await assessments.AnyAsync(ct) ? await assessments.AverageAsync(a => a.ScorePercent, ct) : 0;
            var eAvg = await exams.AnyAsync(ct) ? await exams.AverageAsync(a => a.ScorePercent, ct) : 0;
            rows.Add([student ?? studentId.ToString(), $"{aAvg:0.#}%", $"{eAvg:0.#}%"]);
        }
        return Table("Student performance", ["Student", "Assessment avg", "Exam avg"], rows);
    }

    private async Task<ReportTable> ExamResultsAsync(IQueryable<Guid> courseIds, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var exams = await dbContext.Exams.AsNoTracking().Where(e => courseIds.Contains(e.CourseId))
            .Select(e => new { e.Id, e.Title, Course = e.Course.Title }).ToListAsync(ct);
        var rows = new List<string[]>();
        foreach (var exam in exams)
        {
            var attempts = dbContext.ExamAttempts.AsNoTracking().Where(a => a.ExamId == exam.Id && a.SubmittedAtUtc != null && a.SubmittedAtUtc >= from && a.SubmittedAtUtc <= to);
            var count = await attempts.CountAsync(ct);
            var avg = count == 0 ? 0 : await attempts.AverageAsync(a => a.ScorePercent, ct);
            var passed = await attempts.CountAsync(a => a.Passed, ct);
            var passRate = count == 0 ? 0d : Math.Round(passed * 100d / count, 1);
            rows.Add([exam.Title, exam.Course, count.ToString(), $"{avg:0.#}%", $"{passRate}%"]);
        }
        return Table("Examination results", ["Exam", "Course", "Attempts", "Average", "Pass rate"], rows);
    }

    private async Task<ReportTable> AssignmentPerformanceAsync(IQueryable<Guid> courseIds, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var courses = await dbContext.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Title }).ToListAsync(ct);
        var rows = new List<string[]>();
        foreach (var course in courses)
        {
            var subs = dbContext.AssignmentSubmissions.AsNoTracking()
                .Where(s => s.Assignment.CourseId == course.Id && s.SubmittedAtUtc >= from && s.SubmittedAtUtc <= to);
            var total = await subs.CountAsync(ct);
            var graded = await subs.CountAsync(s => s.Status == AssignmentSubmissionStatus.Graded, ct);
            var scored = subs.Where(s => s.Score != null);
            var avg = await scored.AnyAsync(ct) ? await scored.AverageAsync(s => s.Score!.Value, ct) : 0;
            rows.Add([course.Title, total.ToString(), graded.ToString(), $"{avg:0.#}"]);
        }
        return Table("Assignment performance", ["Course", "Submissions", "Graded", "Average score"], rows);
    }

    private async Task<ReportTable> InstructorPerformanceAsync(AnalyticsFilter filter, CancellationToken ct)
    {
        var assignments = await dbContext.InstructorCourseAssignments.AsNoTracking()
            .Where(a => !filter.InstructorProfileId.HasValue || a.InstructorProfileId == filter.InstructorProfileId.Value)
            .Include(a => a.InstructorProfile)
            .ToListAsync(ct);
        var rows = new List<string[]>();
        var groups = new Dictionary<Guid, List<InstructorCourseAssignment>>();
        foreach (var assignment in assignments)
        {
            if (!groups.TryGetValue(assignment.InstructorProfileId, out var list))
            {
                list = [];
                groups[assignment.InstructorProfileId] = list;
            }
            list.Add(assignment);
        }
        foreach (var (instructorId, group) in groups)
        {
            var name = group[0].InstructorProfile?.Name ?? instructorId.ToString();
            var courseIds = group.Select(a => a.CourseId).Distinct().ToList();
            var enrollments = dbContext.Enrollments.AsNoTracking().Where(e => courseIds.Contains(e.CourseId));
            var total = await enrollments.CountAsync(ct);
            var completed = await enrollments.CountAsync(e => e.Status == EnrollmentStatus.Completed, ct);
            var rate = total == 0 ? 0d : Math.Round(completed * 100d / total, 1);
            rows.Add([name, courseIds.Count.ToString(), total.ToString(), $"{rate}%"]);
        }
        return Table("Instructor performance", ["Instructor", "Courses", "Enrollments", "Completion rate"], rows);
    }

    private async Task<ReportTable> DepartmentPerformanceAsync(AnalyticsFilter filter, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var departments = await dbContext.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync(ct);
        var rows = new List<string[]>();
        foreach (var dept in departments)
        {
            var courseIds = dbContext.Courses.AsNoTracking().Where(c => c.DepartmentId == dept.Id).Select(c => c.Id);
            var courses = await courseIds.CountAsync(ct);
            var enrollments = dbContext.Enrollments.AsNoTracking().Where(e => courseIds.Contains(e.CourseId));
            var total = await enrollments.CountAsync(ct);
            var revenue = await dbContext.PaymentTransactions.AsNoTracking()
                .Where(t => t.Status == PaymentStatus.Succeeded && t.CreatedAtUtc >= from && t.CreatedAtUtc <= to
                    && t.Order.Items.Any(i => i.CourseId != null && courseIds.Contains(i.CourseId.Value)))
                .SumAsync(t => (decimal?)t.Amount, ct) ?? 0m;
            rows.Add([dept.Name, courses.ToString(), total.ToString(), revenue.ToString("N2")]);
        }
        return Table("Department performance", ["Department", "Courses", "Enrollments", "Revenue"], rows);
    }

    private async Task<ReportTable> CoursePopularityAsync(IQueryable<Course> courses, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var courseRows = await courses.OrderByDescending(c => c.Title)
            .Select(c => new { c.Id, c.Title })
            .ToListAsync(ct);
        var courseIds = courseRows.Select(c => c.Id).ToArray();
        var enrollmentCounts = await dbContext.Enrollments.AsNoTracking()
            .Where(e => courseIds.Contains(e.CourseId))
            .GroupBy(e => e.CourseId)
            .Select(g => new { CourseId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var revenueRows = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => t.Status == PaymentStatus.Succeeded
                && t.CreatedAtUtc >= from && t.CreatedAtUtc <= to)
            .SelectMany(t => t.Order.Items)
            .Where(i => i.CourseId.HasValue && courseIds.Contains(i.CourseId.Value))
            .GroupBy(i => i.CourseId!.Value)
            .Select(g => new { CourseId = g.Key, Revenue = g.Sum(i => i.LineTotal) })
            .ToListAsync(ct);
        var enrollmentLookup = enrollmentCounts.ToDictionary(x => x.CourseId);
        var revenueLookup = revenueRows.ToDictionary(x => x.CourseId);
        var rows = courseRows.Select(course =>
        {
            enrollmentLookup.TryGetValue(course.Id, out var enrollments);
            revenueLookup.TryGetValue(course.Id, out var revenue);
            return new[] { course.Title, (enrollments?.Count ?? 0).ToString(),
                (revenue?.Revenue ?? 0m).ToString("N2") };
        }).ToList();
        return Table("Course popularity", ["Course", "Enrollments", "Revenue"], rows);
    }

    private async Task<ReportTable> LearningHoursAsync(IQueryable<Guid> courseIds, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var courses = await dbContext.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Title }).ToListAsync(ct);
        var rows = new List<string[]>();
        foreach (var course in courses)
        {
            var seconds = await dbContext.LessonProgress.AsNoTracking()
                .Where(p => p.Lesson.Section.CourseId == course.Id && p.CompletedAtUtc >= from && p.CompletedAtUtc <= to)
                .SumAsync(p => (long?)p.TotalWatchTimeSeconds, ct) ?? 0;
            rows.Add([course.Title, Math.Round(seconds / 3600d, 1).ToString()]);
        }
        return Table("Learning hours", ["Course", "Hours"], rows);
    }

    private async Task<ReportTable> CertificateIssuanceAsync(IQueryable<Guid> courseIds, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var courses = await dbContext.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Title }).ToListAsync(ct);
        var rows = new List<string[]>();
        foreach (var course in courses)
        {
            var count = await dbContext.CourseCertificates.AsNoTracking()
                .CountAsync(c => c.Enrollment.CourseId == course.Id && c.IssuedAtUtc >= from && c.IssuedAtUtc <= to, ct);
            rows.Add([course.Title, count.ToString()]);
        }
        return Table("Certificate issuance", ["Course", "Certificates"], rows);
    }

    private async Task<ReportTable> RevenueAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var tx = dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => t.Status == PaymentStatus.Succeeded && t.CreatedAtUtc >= from && t.CreatedAtUtc <= to);
        var grouped = await tx.GroupBy(t => new { t.CreatedAtUtc.Year, t.CreatedAtUtc.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(t => (decimal?)t.Amount) ?? 0m })
            .OrderBy(g => g.Year).ThenBy(g => g.Month).ToListAsync(ct);
        var rows = grouped.Select(g => new[] { $"{g.Year}-{g.Month:00}", g.Total.ToString("N2") }).ToList();
        return Table("Revenue", ["Month", "Revenue"], rows);
    }

    private async Task<ReportTable> CourseSalesAsync(IQueryable<Course> courses, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var courseIds = courses.Select(c => c.Id).ToList();
        var items = await dbContext.PaymentOrderItems.AsNoTracking()
            .Where(i => i.CourseId != null && courseIds.Contains(i.CourseId.Value)
                && i.Order.Status == OrderStatus.Completed && i.Order.PaidAtUtc >= from && i.Order.PaidAtUtc <= to)
            .ToListAsync(ct);
        var courses2 = await dbContext.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Title, ct);
        var rows = items.GroupBy(i => i.CourseId!.Value)
            .Select(g => new[] { courses2.TryGetValue(g.Key, out var title) ? title : g.Key.ToString(), g.Sum(i => i.UnitPrice * i.Quantity).ToString("N2") })
            .OrderBy(r => r[0]).ToList();
        return Table("Course sales", ["Course", "Gross sales"], rows);
    }

    private async Task<ReportTable> SubscriptionRevenueAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var orders = await dbContext.PaymentOrders.AsNoTracking()
            .Where(o => o.SubscriptionId != null && o.Status == OrderStatus.Completed && o.PaidAtUtc >= from && o.PaidAtUtc <= to)
            .ToListAsync(ct);
        var rows = orders.GroupBy(o => new { o.PaidAtUtc!.Value.Year, o.PaidAtUtc.Value.Month })
            .Select(g => new[] { $"{g.Key.Year}-{g.Key.Month:00}", g.Sum(o => o.TotalAmount).ToString("N2") })
            .OrderBy(r => r[0]).ToList();
        return Table("Subscription revenue", ["Month", "Revenue"], rows);
    }

    private async Task<ReportTable> RefundsAsync(IQueryable<Guid> courseIds, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var tx = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => (t.Status == PaymentStatus.Refunded || t.Status == PaymentStatus.PartiallyRefunded)
                && t.CreatedAtUtc >= from && t.CreatedAtUtc <= to)
            .Include(t => t.Order).ThenInclude(o => o.Items).ToListAsync(ct);
        var courseTitles = await dbContext.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Title, ct);
        var rows = tx.Select(t =>
        {
            var courseId = t.Order.Items.FirstOrDefault(i => i.CourseId != null)?.CourseId;
            var title = courseId.HasValue && courseTitles.TryGetValue(courseId.Value, out var tn) ? tn : "Multiple/None";
            return new[] { title, t.Amount.ToString("N2"), t.Status.ToString() };
        }).ToList();
        return Table("Refunds", ["Course", "Amount", "Status"], rows);
    }

    private async Task<ReportTable> PendingTransactionsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var tx = await dbContext.PaymentTransactions.AsNoTracking()
            .Where(t => (t.Status == PaymentStatus.Pending || t.Status == PaymentStatus.Processing)
                && t.CreatedAtUtc >= from && t.CreatedAtUtc <= to)
            .Include(t => t.Order).ThenInclude(o => o.Student)
            .OrderBy(t => t.CreatedAtUtc).ToListAsync(ct);
        var rows = tx.Select(t => new[]
        {
            t.TransactionNumber,
            $"{t.Order.Student?.FirstName} {t.Order.Student?.LastName}".Trim(),
            t.Amount.ToString("N2"),
            t.Status.ToString(),
            t.CreatedAtUtc.ToString("yyyy-MM-dd")
        }).ToList();
        return Table("Pending transactions", ["Transaction", "Student", "Amount", "Status", "Created"], rows);
    }

    private async Task<ReportTable> InstructorEarningsAsync(AnalyticsFilter filter, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var earnings = dbContext.InstructorEarnings.AsNoTracking()
            .Where(e => e.EarnedAtUtc >= from && e.EarnedAtUtc <= to)
            .Where(e => !filter.InstructorProfileId.HasValue || e.InstructorProfileId == filter.InstructorProfileId.Value)
            .Include(e => e.InstructorProfile);
        var grouped = await earnings.GroupBy(e => e.InstructorProfileId)
            .Select(g => new { g.Key, Name = g.First().InstructorProfile!.Name, Gross = g.Sum(e => (decimal?)e.GrossAmount) ?? 0m, Share = g.Sum(e => (decimal?)e.InstructorShare) ?? 0m, Fee = g.Sum(e => (decimal?)e.PlatformFee) ?? 0m })
            .ToListAsync(ct);
        var rows = grouped.Select(g => new[] { g.Name, g.Gross.ToString("N2"), g.Share.ToString("N2"), g.Fee.ToString("N2") }).ToList();
        return Table("Instructor earnings", ["Instructor", "Gross", "Instructor share", "Platform fee"], rows);
    }

    private async Task<ReportTable> UserRegistrationsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var users = await dbContext.Users.AsNoTracking().Where(u => u.CreatedAtUtc >= from && u.CreatedAtUtc <= to)
            .Select(u => u.CreatedAtUtc).ToListAsync(ct);
        var rows = users.GroupBy(d => d.Date).OrderBy(g => g.Key)
            .Select(g => new[] { g.Key.ToString("yyyy-MM-dd"), g.Count().ToString() }).ToList();
        return Table("User registrations", ["Date", "Registrations"], rows);
    }

    private async Task<ReportTable> ActiveUsersAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var events = await dbContext.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.CreatedAtUtc >= from && e.CreatedAtUtc <= to && e.UserId != null)
            .Select(e => new { e.CreatedAtUtc, e.UserId }).ToListAsync(ct);
        var rows = events.GroupBy(e => e.CreatedAtUtc.Date).OrderBy(g => g.Key)
            .Select(g => new[] { g.Key.ToString("yyyy-MM-dd"), g.Select(e => e.UserId).Distinct().Count().ToString() }).ToList();
        return Table("Active users", ["Date", "Active users"], rows);
    }

    private async Task<ReportTable> LoginActivityAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var count = await dbContext.SecurityAuditEvents.AsNoTracking()
            .Where(e => e.CreatedAtUtc >= from && e.CreatedAtUtc <= to && e.EventType.Contains("Login"))
            .Select(e => e.CreatedAtUtc).ToListAsync(ct);
        var rows = count.GroupBy(d => d.Date).OrderBy(g => g.Key)
            .Select(g => new[] { g.Key.ToString("yyyy-MM-dd"), g.Count().ToString() }).ToList();
        return Table("Login activity", ["Date", "Logins"], rows);
    }

    private async Task<ReportTable> EngagementAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var lessons = await dbContext.LessonProgress.AsNoTracking().Where(p => p.CompletedAtUtc >= from && p.CompletedAtUtc <= to)
            .Select(p => p.CompletedAtUtc).ToListAsync(ct);
        var attempts = await dbContext.AssessmentAttempts.AsNoTracking().Where(a => a.SubmittedAtUtc >= from && a.SubmittedAtUtc <= to)
            .Select(a => a.SubmittedAtUtc).ToListAsync(ct);
        var byDay = lessons.Concat(attempts).GroupBy(d => d.Date).OrderBy(g => g.Key);
        var lessonByDay = lessons.GroupBy(d => d.Date).ToDictionary(g => g.Key, g => g.Count());
        var attemptByDay = attempts.GroupBy(d => d.Date).ToDictionary(g => g.Key, g => g.Count());
        var rows = byDay.Select(g => new[]
        {
            g.Key.ToString("yyyy-MM-dd"),
            (lessonByDay.TryGetValue(g.Key, out var l) ? l : 0).ToString(),
            (attemptByDay.TryGetValue(g.Key, out var a) ? a : 0).ToString()
        }).ToList();
        return Table("User engagement", ["Date", "Lessons completed", "Assessments"], rows);
    }

    private async Task<ReportTable> CourseActivityAsync(IQueryable<Guid> courseIds, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var courses = await dbContext.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Title }).ToListAsync(ct);
        var rows = new List<string[]>();
        foreach (var course in courses)
        {
            var lessons = await dbContext.LessonProgress.AsNoTracking()
                .CountAsync(p => p.Lesson.Section.CourseId == course.Id && p.CompletedAtUtc >= from && p.CompletedAtUtc <= to, ct);
            var attempts = await dbContext.AssessmentAttempts.AsNoTracking()
                .CountAsync(a => a.Assessment.Lesson.Section.CourseId == course.Id && a.SubmittedAtUtc >= from && a.SubmittedAtUtc <= to, ct);
            rows.Add([course.Title, lessons.ToString(), attempts.ToString()]);
        }
        return Table("Course activity", ["Course", "Lessons completed", "Assessments"], rows);
    }

    private async Task<ReportTable> LearningTrendsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        var lessons = await dbContext.LessonProgress.AsNoTracking().Where(p => p.CompletedAtUtc >= from && p.CompletedAtUtc <= to)
            .Select(p => p.CompletedAtUtc).ToListAsync(ct);
        var rows = lessons.GroupBy(d => d.Date).OrderBy(g => g.Key)
            .Select(g => new[] { g.Key.ToString("yyyy-MM-dd"), g.Count().ToString() }).ToList();
        return Table("Learning trends", ["Date", "Lessons completed"], rows);
    }

    private static ReportTable Table(string title, string[] columns, List<string[]> rows)
        => new(title, columns.Select(c => new ReportColumn(c, c)).ToList(), rows);

    private static string Escape(string value)
        => value.Contains(',') || value.Contains('"') || value.Contains('\n') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
}