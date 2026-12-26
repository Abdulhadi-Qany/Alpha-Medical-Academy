using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class LearningAnalyticsView : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ============================================================
            // StudentLearningAnalytics Materialized View (Indexed View in SQL Server)
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentLearningAnalytics
                WITH SCHEMABINDING
                AS
                SELECT
                    u.Id AS StudentUserId,
                    DATEADD(week, DATEDIFF(week, 0, COALESCE(lp.LastAccessedAtUtc, lc.CompletedAtUtc, aa.SubmittedAtUtc, ea.SubmittedAtUtc, qa.SubmittedAtUtc, asub.SubmittedAtUtc, lca.JoinedAtUtc)), 0) AS WeekStart,
                    COALESCE(SUM(lp.TotalWatchTimeSeconds), 0) / 60.0 AS StudyMinutes,
                    COUNT_BIG(DISTINCT CASE WHEN lc.Status = 2 THEN lc.LessonId END) AS LessonsCompleted,
                    COUNT_BIG(DISTINCT aa.Id) AS AssessmentsAttempted,
                    COUNT_BIG(DISTINCT CASE WHEN aa.Passed = 1 THEN aa.Id END) AS AssessmentsPassed,
                    COUNT_BIG(DISTINCT ea.Id) AS ExamsAttempted,
                    COUNT_BIG(DISTINCT CASE WHEN ea.Passed = 1 THEN ea.Id END) AS ExamsPassed,
                    COUNT_BIG(DISTINCT qa.Id) AS QuizzesAttempted,
                    COUNT_BIG(DISTINCT CASE WHEN qa.ScorePercent >= q.PassingScorePercent THEN qa.Id END) AS QuizzesPassed,
                    COUNT_BIG(DISTINCT asub.Id) AS AssignmentsSubmitted,
                    COUNT_BIG(DISTINCT CASE WHEN asub.Score IS NOT NULL THEN asub.Id END) AS AssignmentsGraded,
                    COUNT_BIG(DISTINCT lca.Id) AS LiveClassesAttended,
                    COUNT_BIG(DISTINCT CASE WHEN ss.Status = 2 THEN ss.Id END) AS StudySessionsCompleted,
                    COUNT_BIG(DISTINCT CAST(lp.LastAccessedAtUtc AS DATE)) AS ActiveDaysCount
                FROM [AspNetUsers] u
                LEFT JOIN [LessonProgress] lp ON lp.[StudentUserId] = u.Id AND lp.LastAccessedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN [LessonCompletions] lc ON lc.[StudentUserId] = u.Id AND lc.CompletedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN [AssessmentAttempts] aa ON aa.[StudentUserId] = u.Id AND aa.SubmittedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN [ExamAttempts] ea ON ea.[StudentUserId] = u.Id AND ea.SubmittedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN [QuizAttempts] qa ON qa.[StudentUserId] = u.Id AND qa.SubmittedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN [Quizzes] q ON q.Id = qa.[QuizId]
                LEFT JOIN [AssignmentSubmissions] asub ON asub.[StudentUserId] = u.Id AND asub.SubmittedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN [LiveClassAttendees] lca ON lca.[StudentUserId] = u.Id AND lca.JoinedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME()) AND lca.Completed = 1
                LEFT JOIN [StudySessions] ss ON ss.[StudentUserId] = u.Id AND ss.CompletedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                WHERE u.[LifecycleState] = 1
                GROUP BY u.Id, DATEADD(week, DATEDIFF(week, 0, COALESCE(lp.LastAccessedAtUtc, lc.CompletedAtUtc, aa.SubmittedAtUtc, ea.SubmittedAtUtc, qa.SubmittedAtUtc, asub.SubmittedAtUtc, lca.JoinedAtUtc)), 0);
            ");

            // Unique clustered index for indexed view (materialized view equivalent)
            migrationBuilder.Sql(@"
                CREATE UNIQUE CLUSTERED INDEX IX_StudentLearningAnalytics_StudentUserId_WeekStart
                ON dbo.StudentLearningAnalytics (StudentUserId, WeekStart);
            ");

            // ============================================================
            // Refresh Stored Procedure
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE OR ALTER PROCEDURE dbo.RefreshStudentLearningAnalytics
                AS
                BEGIN
                    SET NOCOUNT ON;
                    -- In SQL Server, indexed views are automatically maintained
                    -- This proc is a no-op but kept for API compatibility
                    -- If using a true materialized view approach (table + refresh job), implement here
                END;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.RefreshStudentLearningAnalytics;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentLearningAnalytics;");
        }
    }
}