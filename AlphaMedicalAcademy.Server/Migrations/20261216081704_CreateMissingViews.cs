using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class CreateMissingViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ============================================================
            // StudentDashboardSummary View
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentDashboardSummary AS
                SELECT
                    u.Id AS StudentUserId,
                    u.FirstName,
                    u.LastName,
                    u.Email,
                    u.TimeZone,
                    COUNT(DISTINCT CASE WHEN e.Status = 7 THEN e.Id END) AS ActiveEnrollmentsCount,
                    COUNT(DISTINCT CASE WHEN e.Status = 8 THEN e.Id END) AS CompletedCoursesCount,
                    COUNT(DISTINCT CASE WHEN e.Status = 6 THEN e.Id END) AS PendingEnrollmentsCount,
                    COALESCE(SUM(lp.TotalWatchTimeSeconds), 0) / 3600.0 AS TotalStudyHours,
                    COUNT(DISTINCT CASE WHEN lc.Status = 2 THEN lc.Id END) AS LessonsCompletedCount,
                    COUNT(DISTINCT cc.Id) AS CertificatesEarnedCount,
                    COUNT(DISTINCT CASE WHEN n.ReadAtUtc IS NULL THEN n.Id END) AS UnreadNotificationsCount,
                    MAX(lp.LastAccessedAtUtc) AS LastActivityAtUtc,
                    MAX(lc.CompletedAtUtc) AS LastCompletionAtUtc
                FROM [AspNetUsers] u
                LEFT JOIN [Enrollments] e ON e.[StudentUserId] = u.Id
                LEFT JOIN [LessonProgress] lp ON lp.[StudentUserId] = u.Id
                LEFT JOIN [LessonCompletions] lc ON lc.[StudentUserId] = u.Id
                LEFT JOIN [CourseCertificates] cc ON cc.[EnrollmentId] IN (SELECT Id FROM [Enrollments] WHERE [StudentUserId] = u.Id)
                LEFT JOIN [InAppNotifications] n ON n.[RecipientUserId] = u.Id
                WHERE u.[LifecycleState] = 1
                GROUP BY u.Id, u.FirstName, u.LastName, u.Email, u.TimeZone;
            ");

            // ============================================================
            // StudentCourseProgress View
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentCourseProgress AS
                SELECT
                    e.[StudentUserId] AS StudentUserId,
                    e.[CourseId],
                    c.Title AS CourseTitle,
                    c.Slug AS CourseSlug,
                    c.ThumbnailUrl,
                    e.Status AS EnrollmentStatus,
                    e.EnrolledAtUtc,
                    e.CompletedAtUtc,
                    e.ExpiresAtUtc,
                    COUNT(DISTINCT cs.Id) AS TotalSections,
                    COUNT(DISTINCT cl.Id) AS TotalLessons,
                    COUNT(DISTINCT CASE WHEN cl.IsRequired = 1 THEN cl.Id END) AS RequiredLessons,
                    COUNT(DISTINCT CASE WHEN lc.Status = 2 THEN lc.LessonId END) AS CompletedLessons,
                    COUNT(DISTINCT CASE WHEN lc.Status = 1 THEN lc.LessonId END) AS InProgressLessons,
                    COUNT(DISTINCT la.Id) AS TotalLessonAssessments,
                    COUNT(DISTINCT CASE WHEN aa.Passed = 1 THEN aa.Id END) AS PassedLessonAssessments,
                    COUNT(DISTINCT ex.Id) AS TotalExams,
                    COUNT(DISTINCT CASE WHEN ea.Passed = 1 THEN ea.Id END) AS PassedExams,
                    COUNT(DISTINCT q.Id) AS TotalQuizzes,
                    COUNT(DISTINCT CASE WHEN qa.ScorePercent >= q.PassingScorePercent THEN qa.Id END) AS PassedQuizzes,
                    COUNT(DISTINCT ca.Id) AS TotalAssignments,
                    COUNT(DISTINCT CASE WHEN asub.Status IN (7,10) THEN asub.Id END) AS SubmittedAssignments,
                    COUNT(DISTINCT CASE WHEN asub.Status = 10 THEN asub.Id END) AS GradedAssignments,
                    ROUND(
                        CASE
                            WHEN COUNT(DISTINCT CASE WHEN cl.IsRequired = 1 THEN cl.Id END) > 0
                            THEN COUNT(DISTINCT CASE WHEN lc.Status = 2 THEN lc.LessonId END) * 100.0 / COUNT(DISTINCT CASE WHEN cl.IsRequired = 1 THEN cl.Id END)
                            ELSE 0
                        END, 1
                    ) AS LessonCompletionPercent,
                    scg.FinalPercentage AS CurrentGradePercent,
                    scg.LetterGrade,
                    scg.Passed AS CoursePassed,
                    scg.ReleaseStatus AS GradeReleaseStatus
                FROM [Enrollments] e
                INNER JOIN [Courses] c ON c.Id = e.[CourseId]
                LEFT JOIN [CourseSections] cs ON cs.[CourseId] = c.Id
                LEFT JOIN [CourseLessons] cl ON cl.[SectionId] = cs.Id
                LEFT JOIN [LessonCompletions] lc ON lc.[LessonId] = cl.Id AND lc.[StudentUserId] = e.[StudentUserId]
                LEFT JOIN [LessonAssessments] la ON la.[LessonId] = cl.Id
                LEFT JOIN [AssessmentAttempts] aa ON aa.[AssessmentId] = la.Id AND aa.[StudentUserId] = e.[StudentUserId]
                LEFT JOIN [Exams] ex ON ex.[CourseId] = c.Id
                LEFT JOIN [ExamAttempts] ea ON ea.[ExamId] = ex.Id AND ea.[StudentUserId] = e.[StudentUserId]
                LEFT JOIN [Quizzes] q ON q.[CourseId] = c.Id
                LEFT JOIN [QuizAttempts] qa ON qa.[QuizId] = q.Id AND qa.[StudentUserId] = e.[StudentUserId]
                LEFT JOIN [CourseAssignments] ca ON ca.[CourseId] = c.Id
                LEFT JOIN [AssignmentSubmissions] asub ON asub.[AssignmentId] = ca.Id AND asub.[StudentUserId] = e.[StudentUserId]
                LEFT JOIN [StudentCourseGrades] scg ON scg.[StudentUserId] = e.[StudentUserId] AND scg.[CourseId] = c.Id
                WHERE e.Status IN (6,7,8)
                GROUP BY e.[StudentUserId], e.[CourseId], c.Title, c.Slug, c.ThumbnailUrl, e.Status, e.EnrolledAtUtc, e.CompletedAtUtc, e.ExpiresAtUtc, scg.FinalPercentage, scg.LetterGrade, scg.Passed, scg.ReleaseStatus;
            ");

            // ============================================================
            // StudentUpcomingActivity View (next 30 days)
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentUpcomingActivity AS
                SELECT * FROM (
                    -- Assignments due
                    SELECT
                        ca.Id AS ActivityId,
                        e.[StudentUserId] AS StudentUserId,
                        ca.[CourseId],
                        c.Title AS CourseTitle,
                        'Assignment' AS ActivityType,
                        ca.Title AS ActivityTitle,
                        ca.Description AS ActivityDescription,
                        ca.DueAtUtc AS ScheduledAtUtc,
                        ca.DueAtUtc AS DueAtUtc,
                        CASE
                            WHEN ca.DueAtUtc < SYSUTCDATETIME() THEN 'Overdue'
                            WHEN ca.DueAtUtc < DATEADD(hour, 24, SYSUTCDATETIME()) THEN 'DueSoon'
                            ELSE 'Upcoming'
                        END AS Urgency,
                        1 AS SortOrder
                    FROM [CourseAssignments] ca
                    INNER JOIN [Courses] c ON c.Id = ca.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE ca.DueAtUtc IS NOT NULL
                      AND ca.DueAtUtc >= DATEADD(day, -7, SYSUTCDATETIME())
                      AND ca.DueAtUtc <= DATEADD(day, 30, SYSUTCDATETIME())
                      AND NOT EXISTS (
                          SELECT 1 FROM [AssignmentSubmissions] asub
                          WHERE asub.[AssignmentId] = ca.Id
                            AND asub.[StudentUserId] = e.[StudentUserId]
                            AND asub.Status IN (7,10)
                        )

                    UNION ALL

                    -- Exams available
                    SELECT
                        ex.Id AS ActivityId,
                        e.[StudentUserId] AS StudentUserId,
                        ex.[CourseId],
                        c.Title AS CourseTitle,
                        'Exam' AS ActivityType,
                        ex.Title AS ActivityTitle,
                        ex.Description AS ActivityDescription,
                        ex.AvailableFromUtc AS ScheduledAtUtc,
                        ex.AvailableUntilUtc AS DueAtUtc,
                        CASE
                            WHEN ex.AvailableFromUtc <= SYSUTCDATETIME() AND ex.AvailableUntilUtc >= SYSUTCDATETIME() THEN 'AvailableNow'
                            WHEN ex.AvailableFromUtc > SYSUTCDATETIME() AND ex.AvailableFromUtc < DATEADD(hour, 24, SYSUTCDATETIME()) THEN 'StartingSoon'
                            ELSE 'Upcoming'
                        END AS Urgency,
                        2 AS SortOrder
                    FROM [Exams] ex
                    INNER JOIN [Courses] c ON c.Id = ex.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE ex.AvailableUntilUtc >= SYSUTCDATETIME()
                      AND ex.AvailableFromUtc <= DATEADD(day, 30, SYSUTCDATETIME())
                      AND ex.Status IN (1,2)
                      AND NOT EXISTS (
                          SELECT 1 FROM [ExamAttempts] ea
                          WHERE ea.[ExamId] = ex.Id
                            AND ea.[StudentUserId] = e.[StudentUserId]
                            AND ea.Status IN (3,4,6)
                            AND ea.AttemptNumber >= ex.MaximumAttempts
                        )

                    UNION ALL

                    -- Quizzes available
                    SELECT
                        q.Id AS ActivityId,
                        e.[StudentUserId] AS StudentUserId,
                        q.[CourseId],
                        c.Title AS CourseTitle,
                        'Quiz' AS ActivityType,
                        q.Title AS ActivityTitle,
                        q.Description AS ActivityDescription,
                        q.AvailableFromUtc AS ScheduledAtUtc,
                        q.AvailableUntilUtc AS DueAtUtc,
                        CASE
                            WHEN q.AvailableFromUtc <= SYSUTCDATETIME() AND (q.AvailableUntilUtc IS NULL OR q.AvailableUntilUtc >= SYSUTCDATETIME()) THEN 'AvailableNow'
                            WHEN q.AvailableFromUtc > SYSUTCDATETIME() AND q.AvailableFromUtc < DATEADD(hour, 24, SYSUTCDATETIME()) THEN 'StartingSoon'
                            ELSE 'Upcoming'
                        END AS Urgency,
                        3 AS SortOrder
                    FROM [Quizzes] q
                    INNER JOIN [Courses] c ON c.Id = q.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE (q.AvailableUntilUtc IS NULL OR q.AvailableUntilUtc >= SYSUTCDATETIME())
                      AND (q.AvailableFromUtc IS NULL OR q.AvailableFromUtc <= DATEADD(day, 30, SYSUTCDATETIME()))
                      AND NOT EXISTS (
                          SELECT 1 FROM [QuizAttempts] qa
                          WHERE qa.[QuizId] = q.Id
                            AND qa.[StudentUserId] = e.[StudentUserId]
                            AND qa.AttemptNumber >= q.MaximumAttempts
                        )

                    UNION ALL

                    -- Live classes registered
                    SELECT
                        lcr.Id AS ActivityId,
                        lcr.[StudentUserId],
                        lc.[CourseId],
                        c.Title AS CourseTitle,
                        'LiveClass' AS ActivityType,
                        lc.Title AS ActivityTitle,
                        lc.Description AS ActivityDescription,
                        lc.ScheduledAtUtc AS ScheduledAtUtc,
                        DATEADD(minute, lc.DurationMinutes, lc.ScheduledAtUtc) AS DueAtUtc,
                        CASE
                            WHEN lc.ScheduledAtUtc <= SYSUTCDATETIME() AND lc.EndedAtUtc IS NULL THEN 'LiveNow'
                            WHEN lc.ScheduledAtUtc > SYSUTCDATETIME() AND lc.ScheduledAtUtc < DATEADD(hour, 2, SYSUTCDATETIME()) THEN 'StartingSoon'
                            ELSE 'Upcoming'
                        END AS Urgency,
                        4 AS SortOrder
                    FROM [LiveClassRegistrations] lcr
                    INNER JOIN [LiveClasses] lc ON lc.Id = lcr.[LiveClassId]
                    INNER JOIN [Courses] c ON c.Id = lc.[CourseId]
                    WHERE lc.Status IN (0,1)
                      AND lc.ScheduledAtUtc <= DATEADD(day, 30, SYSUTCDATETIME())
                      AND lc.ScheduledAtUtc >= DATEADD(hour, -1, SYSUTCDATETIME())

                    UNION ALL

                    -- Study sessions planned
                    SELECT
                        ss.Id AS ActivityId,
                        ss.[StudentUserId],
                        ss.[CourseId],
                        c.Title AS CourseTitle,
                        'StudySession' AS ActivityType,
                        ss.Title AS ActivityTitle,
                        ss.Notes AS ActivityDescription,
                        ss.StartAtUtc AS ScheduledAtUtc,
                        ss.EndAtUtc AS DueAtUtc,
                        CASE
                            WHEN ss.StartAtUtc <= SYSUTCDATETIME() AND ss.EndAtUtc >= SYSUTCDATETIME() THEN 'InProgress'
                            WHEN ss.StartAtUtc > SYSUTCDATETIME() AND ss.StartAtUtc < DATEADD(hour, 2, SYSUTCDATETIME()) THEN 'StartingSoon'
                            ELSE 'Upcoming'
                        END AS Urgency,
                        5 AS SortOrder
                    FROM [StudySessions] ss
                    LEFT JOIN [Courses] c ON c.Id = ss.[CourseId]
                    WHERE ss.Status IN (0,1)
                      AND ss.StartAtUtc <= DATEADD(day, 30, SYSUTCDATETIME())
                      AND ss.StartAtUtc >= DATEADD(hour, -1, SYSUTCDATETIME())
                ) combined;
            ");

            // ============================================================
            // StudentScheduleItem View (unified calendar, all time-bound items)
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentScheduleItem AS
                SELECT * FROM (
                    -- Assignment due dates
                    SELECT
                        ca.Id AS ItemId,
                        e.[StudentUserId] AS StudentUserId,
                        ca.[CourseId],
                        c.Title AS CourseTitle,
                        'Assignment' AS ItemType,
                        ca.Title AS Title,
                        ca.Description,
                        ca.DueAtUtc AS StartAtUtc,
                        ca.DueAtUtc AS EndAtUtc,
                        NULL AS Duration,
                        c.ThumbnailUrl,
                        ca.DueAtUtc AS SortDate
                    FROM [CourseAssignments] ca
                    INNER JOIN [Courses] c ON c.Id = ca.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE ca.DueAtUtc IS NOT NULL

                    UNION ALL

                    -- Exams
                    SELECT
                        ex.Id AS ItemId,
                        e.[StudentUserId],
                        ex.[CourseId],
                        c.Title AS CourseTitle,
                        'Exam' AS ItemType,
                        ex.Title AS Title,
                        ex.Description,
                        ex.AvailableFromUtc AS StartAtUtc,
                        ex.AvailableUntilUtc AS EndAtUtc,
                        CAST(ex.TimeLimitMinutes AS VARCHAR) + ' minutes' AS Duration,
                        c.ThumbnailUrl,
                        ex.AvailableFromUtc AS SortDate
                    FROM [Exams] ex
                    INNER JOIN [Courses] c ON c.Id = ex.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE ex.Status IN (1,2)

                    UNION ALL

                    -- Quizzes
                    SELECT
                        q.Id AS ItemId,
                        e.[StudentUserId],
                        q.[CourseId],
                        c.Title AS CourseTitle,
                        'Quiz' AS ItemType,
                        q.Title AS Title,
                        q.Description,
                        q.AvailableFromUtc AS StartAtUtc,
                        q.AvailableUntilUtc AS EndAtUtc,
                        CASE WHEN q.TimeLimitMinutes IS NOT NULL THEN CAST(q.TimeLimitMinutes AS VARCHAR) + ' minutes' ELSE NULL END AS Duration,
                        c.ThumbnailUrl,
                        q.AvailableFromUtc AS SortDate
                    FROM [Quizzes] q
                    INNER JOIN [Courses] c ON c.Id = q.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE q.AvailableFromUtc IS NOT NULL

                    UNION ALL

                    -- Live classes
                    SELECT
                        lc.Id AS ItemId,
                        lcr.[StudentUserId],
                        lc.[CourseId],
                        c.Title AS CourseTitle,
                        'LiveClass' AS ItemType,
                        lc.Title AS Title,
                        lc.Description,
                        lc.ScheduledAtUtc AS StartAtUtc,
                        DATEADD(minute, lc.DurationMinutes, lc.ScheduledAtUtc) AS EndAtUtc,
                        CAST(lc.DurationMinutes AS VARCHAR) + ' minutes' AS Duration,
                        c.ThumbnailUrl,
                        lc.ScheduledAtUtc AS SortDate
                    FROM [LiveClasses] lc
                    INNER JOIN [Courses] c ON c.Id = lc.[CourseId]
                    INNER JOIN [LiveClassRegistrations] lcr ON lcr.[LiveClassId] = lc.Id
                    WHERE lc.Status IN (0,1)

                    UNION ALL

                    -- Study sessions
                    SELECT
                        ss.Id AS ItemId,
                        ss.[StudentUserId],
                        ss.[CourseId],
                        c.Title AS CourseTitle,
                        'StudySession' AS ItemType,
                        ss.Title AS Title,
                        ss.Notes AS Description,
                        ss.StartAtUtc AS StartAtUtc,
                        ss.EndAtUtc AS EndAtUtc,
                        CAST(ss.DurationMinutes AS VARCHAR) + ' minutes' AS Duration,
                        c.ThumbnailUrl,
                        ss.StartAtUtc AS SortDate
                    FROM [StudySessions] ss
                    LEFT JOIN [Courses] c ON c.Id = ss.[CourseId]
                    WHERE ss.Status IN (0,1)

                    UNION ALL

                    -- Lesson availability dates
                    SELECT
                        cl.Id AS ItemId,
                        e.[StudentUserId],
                        c.Id AS CourseId,
                        c.Title AS CourseTitle,
                        'Lesson' AS ItemType,
                        cl.Title AS Title,
                        cl.Description,
                        cl.AvailabilityDateUtc AS StartAtUtc,
                        DATEADD(minute, cl.DurationMinutes, cl.AvailabilityDateUtc) AS EndAtUtc,
                        CAST(cl.DurationMinutes AS VARCHAR) + ' minutes' AS Duration,
                        c.ThumbnailUrl,
                        cl.AvailabilityDateUtc AS SortDate
                    FROM [CourseLessons] cl
                    INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId]
                    INNER JOIN [Courses] c ON c.Id = cs.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE cl.AvailabilityDateUtc IS NOT NULL
                ) combined;
            ");

            // ============================================================
            // StudentNotificationPreview View
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentNotificationPreview AS
                SELECT
                    n.RecipientUserId AS StudentUserId,
                    COUNT(CASE WHEN n.ReadAtUtc IS NULL THEN 1 END) AS UnreadCount,
                    COUNT(*) AS TotalCount,
                    MAX(CASE WHEN n.ReadAtUtc IS NULL THEN n.CreatedAtUtc END) AS LatestUnreadAtUtc,
                    MAX(n.CreatedAtUtc) AS LatestAtUtc
                FROM [InAppNotifications] n
                GROUP BY n.RecipientUserId;
            ");

            // ============================================================
            // StudentReminder View (actionable reminders)
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentReminder AS
                SELECT * FROM (
                    -- Overdue assignments
                    SELECT
                        ca.Id AS ReferenceId,
                        e.[StudentUserId] AS StudentUserId,
                        'Assignment' AS ReminderType,
                        'Overdue' AS Severity,
                        ca.Title AS Title,
                        'Assignment ' + QUOTENAME(ca.Title, '""') + ' was due on ' + FORMAT(ca.DueAtUtc AT TIME ZONE u.TimeZone, 'yyyy-MM-dd HH:mm') + ' ' + u.TimeZone AS Message,
                        ca.DueAtUtc AS DueAtUtc,
                        ca.[CourseId],
                        1 AS SortOrder
                    FROM [CourseAssignments] ca
                    INNER JOIN [Courses] c ON c.Id = ca.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    INNER JOIN [AspNetUsers] u ON u.Id = e.[StudentUserId]
                    WHERE ca.DueAtUtc < SYSUTCDATETIME()
                      AND NOT EXISTS (
                          SELECT 1 FROM [AssignmentSubmissions] asub
                          WHERE asub.[AssignmentId] = ca.Id
                            AND asub.[StudentUserId] = e.[StudentUserId]
                            AND asub.Status IN (7,10)
                        )

                    UNION ALL

                    -- Assignments due in 24h
                    SELECT
                        ca.Id AS ReferenceId,
                        e.[StudentUserId],
                        'Assignment' AS ReminderType,
                        'DueSoon' AS Severity,
                        ca.Title AS Title,
                        'Assignment ' + QUOTENAME(ca.Title, '""') + ' is due in less than 24 hours' AS Message,
                        ca.DueAtUtc AS DueAtUtc,
                        ca.[CourseId],
                        2 AS SortOrder
                    FROM [CourseAssignments] ca
                    INNER JOIN [Courses] c ON c.Id = ca.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE ca.DueAtUtc BETWEEN SYSUTCDATETIME() AND DATEADD(hour, 24, SYSUTCDATETIME())
                      AND NOT EXISTS (
                          SELECT 1 FROM [AssignmentSubmissions] asub
                          WHERE asub.[AssignmentId] = ca.Id
                            AND asub.[StudentUserId] = e.[StudentUserId]
                            AND asub.Status IN (7,10)
                        )

                    UNION ALL

                    -- Exams starting in 2h
                    SELECT
                        ex.Id AS ReferenceId,
                        e.[StudentUserId],
                        'Exam' AS ReminderType,
                        'StartingSoon' AS Severity,
                        ex.Title AS Title,
                        'Exam ' + QUOTENAME(ex.Title, '""') + ' starts in less than 2 hours' AS Message,
                        ex.AvailableFromUtc AS DueAtUtc,
                        ex.[CourseId],
                        3 AS SortOrder
                    FROM [Exams] ex
                    INNER JOIN [Courses] c ON c.Id = ex.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE ex.AvailableFromUtc BETWEEN SYSUTCDATETIME() AND DATEADD(hour, 2, SYSUTCDATETIME())
                      AND ex.Status IN (1,2)
                      AND NOT EXISTS (
                          SELECT 1 FROM [ExamAttempts] ea
                          WHERE ea.[ExamId] = ex.Id
                            AND ea.[StudentUserId] = e.[StudentUserId]
                            AND ea.Status IN (3,4,6)
                            AND ea.AttemptNumber >= ex.MaximumAttempts
                        )

                    UNION ALL

                    -- Live classes starting in 30min (reminder)
                    SELECT
                        lcr.Id AS ReferenceId,
                        lcr.[StudentUserId],
                        'LiveClass' AS ReminderType,
                        'StartingSoon' AS Severity,
                        lc.Title AS Title,
                        'Live class ' + QUOTENAME(lc.Title, '""') + ' starts in 30 minutes' AS Message,
                        lc.ScheduledAtUtc AS DueAtUtc,
                        lc.[CourseId],
                        4 AS SortOrder
                    FROM [LiveClassRegistrations] lcr
                    INNER JOIN [LiveClasses] lc ON lc.Id = lcr.[LiveClassId]
                    WHERE lc.Status = 0
                      AND lc.ScheduledAtUtc BETWEEN SYSUTCDATETIME() AND DATEADD(minute, 30, SYSUTCDATETIME())
                      AND lcr.ReminderSentAtUtc IS NULL

                    UNION ALL

                    -- Incomplete required lessons (stale > 7 days)
                    SELECT
                        cl.Id AS ReferenceId,
                        e.[StudentUserId],
                        'Lesson' AS ReminderType,
                        'Stale' AS Severity,
                        cl.Title AS Title,
                        'Required lesson ' + QUOTENAME(cl.Title, '""') + ' not started after 7 days of enrollment' AS Message,
                        DATEADD(day, 7, e.EnrolledAtUtc) AS DueAtUtc,
                        c.Id AS CourseId,
                        5 AS SortOrder
                    FROM [CourseLessons] cl
                    INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId]
                    INNER JOIN [Courses] c ON c.Id = cs.[CourseId]
                    INNER JOIN [Enrollments] e ON e.[CourseId] = c.Id AND e.Status IN (6,7)
                    WHERE cl.IsRequired = 1
                      AND cl.AvailabilityDateUtc IS NULL
                      AND e.EnrolledAtUtc <= DATEADD(day, -7, SYSUTCDATETIME())
                      AND NOT EXISTS (
                          SELECT 1 FROM [LessonCompletions] lc
                          WHERE lc.[LessonId] = cl.Id
                            AND lc.[StudentUserId] = e.[StudentUserId]
                            AND lc.Status = 2
                        )
                      AND NOT EXISTS (
                          SELECT 1 FROM [LessonProgress] lp
                          WHERE lp.[LessonId] = cl.Id
                            AND lp.[StudentUserId] = e.[StudentUserId]
                            AND lp.AccessCount > 0
                        )
                ) combined;
            ");

            // ============================================================
            // StudentRecentActivity View (last 50 events)
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentRecentActivity AS
                SELECT TOP 50 * FROM (
                    SELECT
                        lp.Id AS ActivityId,
                        lp.[StudentUserId],
                        'LessonProgress' AS ActivityType,
                        cl.Title AS Title,
                        cs.Title AS SectionTitle,
                        c.Title AS CourseTitle,
                        c.Id AS CourseId,
                        lp.LastAccessedAtUtc AS OccurredAtUtc,
                        (
                            SELECT
                                lp.LessonId AS lessonId,
                                lp.WatchedPercent AS watchedPercent,
                                lp.LastPositionSeconds AS positionSeconds
                            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                        ) AS Metadata
                    FROM [LessonProgress] lp
                    INNER JOIN [CourseLessons] cl ON cl.Id = lp.[LessonId]
                    INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId]
                    INNER JOIN [Courses] c ON c.Id = cs.[CourseId]
                    WHERE lp.LastAccessedAtUtc IS NOT NULL

                    UNION ALL

                    SELECT
                        lc.Id AS ActivityId,
                        lc.[StudentUserId],
                        'LessonCompletion' AS ActivityType,
                        cl.Title AS Title,
                        cs.Title AS SectionTitle,
                        c.Title AS CourseTitle,
                        c.Id AS CourseId,
                        lc.CompletedAtUtc AS OccurredAtUtc,
                        (
                            SELECT
                                lc.LessonId AS lessonId,
                                lc.TimeSpentSeconds AS timeSpentSeconds
                            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                        ) AS Metadata
                    FROM [LessonCompletions] lc
                    INNER JOIN [CourseLessons] cl ON cl.Id = lc.[LessonId]
                    INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId]
                    INNER JOIN [Courses] c ON c.Id = cs.[CourseId]
                    WHERE lc.Status = 2

                    UNION ALL

                    SELECT
                        aa.Id AS ActivityId,
                        aa.[StudentUserId],
                        'AssessmentAttempt' AS ActivityType,
                        la.Title AS Title,
                        cs.Title AS SectionTitle,
                        c.Title AS CourseTitle,
                        c.Id AS CourseId,
                        aa.SubmittedAtUtc AS OccurredAtUtc,
                        (
                            SELECT
                                la.Id AS assessmentId,
                                aa.ScorePercent AS scorePercent,
                                aa.Passed AS passed
                            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                        ) AS Metadata
                    FROM [AssessmentAttempts] aa
                    INNER JOIN [LessonAssessments] la ON la.Id = aa.[AssessmentId]
                    INNER JOIN [CourseLessons] cl ON cl.Id = la.[LessonId]
                    INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId]
                    INNER JOIN [Courses] c ON c.Id = cs.[CourseId]

                    UNION ALL

                    SELECT
                        ea.Id AS ActivityId,
                        ea.[StudentUserId],
                        'ExamAttempt' AS ActivityType,
                        ex.Title AS Title,
                        NULL AS SectionTitle,
                        c.Title AS CourseTitle,
                        c.Id AS CourseId,
                        ea.SubmittedAtUtc AS OccurredAtUtc,
                        (
                            SELECT
                                ex.Id AS examId,
                                ea.ScorePercent AS scorePercent,
                                ea.Passed AS passed
                            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                        ) AS Metadata
                    FROM [ExamAttempts] ea
                    INNER JOIN [Exams] ex ON ex.Id = ea.[ExamId]
                    INNER JOIN [Courses] c ON c.Id = ex.[CourseId]

                    UNION ALL

                    SELECT
                        qa.Id AS ActivityId,
                        qa.[StudentUserId],
                        'QuizAttempt' AS ActivityType,
                        q.Title AS Title,
                        cs.Title AS SectionTitle,
                        c.Title AS CourseTitle,
                        c.Id AS CourseId,
                        qa.SubmittedAtUtc AS OccurredAtUtc,
                        (
                            SELECT
                                q.Id AS quizId,
                                qa.ScorePercent AS scorePercent,
                                CASE WHEN qa.ScorePercent >= q.PassingScorePercent THEN 1 ELSE 0 END AS passed
                            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                        ) AS Metadata
                    FROM [QuizAttempts] qa
                    INNER JOIN [Quizzes] q ON q.Id = qa.[QuizId]
                    LEFT JOIN [CourseSections] cs ON cs.Id = q.[SectionId]
                    INNER JOIN [Courses] c ON c.Id = q.[CourseId]

                    UNION ALL

                    SELECT
                        asub.Id AS ActivityId,
                        asub.[StudentUserId],
                        'AssignmentSubmission' AS ActivityType,
                        ca.Title AS Title,
                        cs.Title AS SectionTitle,
                        c.Title AS CourseTitle,
                        c.Id AS CourseId,
                        asub.SubmittedAtUtc AS OccurredAtUtc,
                        (
                            SELECT
                                ca.Id AS assignmentId,
                                asub.Status AS status,
                                asub.Score AS score
                            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                        ) AS Metadata
                    FROM [AssignmentSubmissions] asub
                    INNER JOIN [CourseAssignments] ca ON ca.Id = asub.[AssignmentId]
                    LEFT JOIN [CourseSections] cs ON cs.Id = ca.[SectionId]
                    INNER JOIN [Courses] c ON c.Id = ca.[CourseId]

                    UNION ALL

                    SELECT
                        lca.Id AS ActivityId,
                        lca.[StudentUserId],
                        'LiveClassAttendance' AS ActivityType,
                        lc.Title AS Title,
                        NULL AS SectionTitle,
                        c.Title AS CourseTitle,
                        c.Id AS CourseId,
                        lca.JoinedAtUtc AS OccurredAtUtc,
                        (
                            SELECT
                                lc.Id AS liveClassId,
                                lca.DurationSeconds AS durationSeconds,
                                lca.Completed AS completed
                            FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                        ) AS Metadata
                    FROM [LiveClassAttendees] lca
                    INNER JOIN [LiveClasses] lc ON lc.Id = lca.[LiveClassId]
                    INNER JOIN [Courses] c ON c.Id = lc.[CourseId]
                    WHERE lca.Completed = 1
                ) combined
                ORDER BY OccurredAtUtc DESC;
            ");

            // ============================================================
            // StudentLearningAnalytics Materialized View (Indexed View in SQL Server)
            // ============================================================
            migrationBuilder.Sql(@"
                CREATE VIEW dbo.StudentLearningAnalytics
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
                FROM dbo.[AspNetUsers] u
                LEFT JOIN dbo.[LessonProgress] lp ON lp.[StudentUserId] = u.Id AND lp.LastAccessedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN dbo.[LessonCompletions] lc ON lc.[StudentUserId] = u.Id AND lc.CompletedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN dbo.[AssessmentAttempts] aa ON aa.[StudentUserId] = u.Id AND aa.SubmittedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN dbo.[ExamAttempts] ea ON ea.[StudentUserId] = u.Id AND ea.SubmittedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN dbo.[QuizAttempts] qa ON qa.[StudentUserId] = u.Id AND qa.SubmittedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN dbo.[Quizzes] q ON q.Id = qa.[QuizId]
                LEFT JOIN dbo.[AssignmentSubmissions] asub ON asub.[StudentUserId] = u.Id AND asub.SubmittedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                LEFT JOIN dbo.[LiveClassAttendees] lca ON lca.[StudentUserId] = u.Id AND lca.JoinedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME()) AND lca.Completed = 1
                LEFT JOIN dbo.[StudySessions] ss ON ss.[StudentUserId] = u.Id AND ss.CompletedAtUtc >= DATEADD(day, -90, SYSUTCDATETIME())
                WHERE u.[LifecycleState] = 1
                GROUP BY u.Id, DATEADD(week, DATEDIFF(week, 0, COALESCE(lp.LastAccessedAtUtc, lc.CompletedAtUtc, aa.SubmittedAtUtc, ea.SubmittedAtUtc, qa.SubmittedAtUtc, asub.SubmittedAtUtc, lca.JoinedAtUtc)), 0);
            ");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.RefreshStudentLearningAnalytics;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentLearningAnalytics;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentCourseProgress;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentDashboardSummary;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentUpcomingActivity;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentScheduleItem;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentNotificationPreview;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentReminder;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.StudentRecentActivity;");
        }
    }
}