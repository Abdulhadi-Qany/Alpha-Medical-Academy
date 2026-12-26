using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using AlphaMedicalAcademy.Server.Data;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261224100000_FixStudentReminderSeverity")]
    public partial class FixStudentReminderSeverity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentReminder;");
            migrationBuilder.Sql(@"
CREATE VIEW dbo.StudentReminder AS
SELECT TOP 100 PERCENT * FROM (
    SELECT ca.Id AS ReferenceId, e.[StudentUserId] AS StudentUserId, 'Assignment' AS ReminderType, 0 AS Severity, ca.Title AS Title, 'Assignment ' + QUOTENAME(ca.Title, '""') + ' was due on ' + FORMAT(ca.DueAtUtc AT TIME ZONE u.TimeZone, 'yyyy-MM-dd HH:mm') + ' ' + u.TimeZone AS Message, ca.DueAtUtc AS DueAtUtc, ca.[CourseId], 1 AS SortOrder
    FROM [CourseAssignments] ca INNER JOIN [Courses] c ON c.Id = ca.[CourseId] INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7) INNER JOIN [AspNetUsers] u ON u.Id = e.[StudentUserId]
    WHERE ca.DueAtUtc < SYSUTCDATETIME() AND NOT EXISTS (SELECT 1 FROM [AssignmentSubmissions] asub WHERE asub.[AssignmentId] = ca.Id AND asub.[StudentUserId] = e.[StudentUserId] AND asub.Status IN (7,10))
    UNION ALL
    SELECT ca.Id AS ReferenceId, e.[StudentUserId], 'Assignment' AS ReminderType, 1 AS Severity, ca.Title AS Title, 'Assignment ' + QUOTENAME(ca.Title, '""') + ' is due in less than 24 hours' AS Message, ca.DueAtUtc AS DueAtUtc, ca.[CourseId], 2 AS SortOrder
    FROM [CourseAssignments] ca INNER JOIN [Courses] c ON c.Id = ca.[CourseId] INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
    WHERE ca.DueAtUtc BETWEEN SYSUTCDATETIME() AND DATEADD(hour, 24, SYSUTCDATETIME()) AND NOT EXISTS (SELECT 1 FROM [AssignmentSubmissions] asub WHERE asub.[AssignmentId] = ca.Id AND asub.[StudentUserId] = e.[StudentUserId] AND asub.Status IN (7,10))
    UNION ALL
    SELECT ex.Id AS ReferenceId, e.[StudentUserId], 'Exam' AS ReminderType, 2 AS Severity, ex.Title AS Title, 'Exam ' + QUOTENAME(ex.Title, '""') + ' starts in less than 2 hours' AS Message, ex.AvailableFromUtc AS DueAtUtc, ex.[CourseId], 3 AS SortOrder
    FROM [Exams] ex INNER JOIN [Courses] c ON c.Id = ex.[CourseId] INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
    WHERE ex.AvailableFromUtc BETWEEN SYSUTCDATETIME() AND DATEADD(hour, 2, SYSUTCDATETIME()) AND ex.Status IN (1,2) AND NOT EXISTS (SELECT 1 FROM [ExamAttempts] ea WHERE ea.[ExamId] = ex.Id AND ea.[StudentUserId] = e.[StudentUserId] AND ea.Status IN (3,4,6) AND ea.AttemptNumber >= ex.MaximumAttempts)
    UNION ALL
    SELECT lcr.Id AS ReferenceId, lcr.[StudentUserId], 'LiveClass' AS ReminderType, 2 AS Severity, lc.Title AS Title, 'Live class ' + QUOTENAME(lc.Title, '""') + ' starts in 30 minutes' AS Message, lc.ScheduledAtUtc AS DueAtUtc, lc.[CourseId], 4 AS SortOrder
    FROM [LiveClassRegistrations] lcr INNER JOIN [LiveClasses] lc ON lc.Id = lcr.[LiveClassId]
    WHERE lc.Status = 0 AND lc.ScheduledAtUtc BETWEEN SYSUTCDATETIME() AND DATEADD(minute, 30, SYSUTCDATETIME()) AND lcr.ReminderSentAtUtc IS NULL
    UNION ALL
    SELECT cl.Id AS ReferenceId, e.[StudentUserId], 'Lesson' AS ReminderType, 3 AS Severity, cl.Title AS Title, 'Required lesson ' + QUOTENAME(cl.Title, '""') + ' not started after 7 days of enrollment' AS Message, DATEADD(day, 7, e.EnrolledAtUtc) AS DueAtUtc, c.Id AS CourseId, 5 AS SortOrder
    FROM [CourseLessons] cl INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId] INNER JOIN [Courses] c ON c.Id = cs.[CourseId] INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
    WHERE cl.IsRequired = 1 AND cl.AvailabilityDateUtc IS NULL AND e.EnrolledAtUtc <= DATEADD(day, -7, SYSUTCDATETIME())
      AND NOT EXISTS (SELECT 1 FROM [LessonCompletions] lc WHERE lc.[LessonId] = cl.Id AND lc.[StudentUserId] = e.[StudentUserId] AND lc.Status = 2)
      AND NOT EXISTS (SELECT 1 FROM [LessonProgress] lp WHERE lp.[LessonId] = cl.Id AND lp.[StudentUserId] = e.[StudentUserId] AND lp.AccessCount > 0)
) combined ORDER BY Severity, DueAtUtc ASC, SortOrder ASC;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentReminder;");
        }
    }
}
