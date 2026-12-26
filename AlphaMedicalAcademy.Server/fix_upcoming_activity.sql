-- Drop and recreate StudentUpcomingActivity View
DROP VIEW IF EXISTS dbo.StudentUpcomingActivity;
GO

CREATE VIEW dbo.StudentUpcomingActivity AS
SELECT TOP 100 PERCENT * FROM (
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
      AND ex.Status IN ('Scheduled', 'Active')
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
      AND q.Status IN ('PendingReview', 'Published')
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
) combined
ORDER BY ScheduledAtUtc ASC, SortOrder ASC;
GO