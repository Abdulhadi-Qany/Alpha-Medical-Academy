-- Drop and recreate StudentScheduleItem View
DROP VIEW IF EXISTS dbo.StudentScheduleItem;
GO

CREATE VIEW dbo.StudentScheduleItem AS
SELECT TOP 100 PERCENT * FROM (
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
    WHERE ex.Status IN ('Scheduled', 'Active')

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
      AND q.Status IN ('PendingReview', 'Published')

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
) combined
ORDER BY SortDate ASC;
GO