CREATE VIEW dbo.StudentRecentActivity AS
SELECT TOP 50 * FROM (
    SELECT lp.Id AS ActivityId, lp.[StudentUserId], 'LessonProgress' AS ActivityType, cl.Title AS Title, cs.Title AS SectionTitle, c.Title AS CourseTitle, c.Id AS CourseId, lp.LastAccessedAtUtc AS OccurredAtUtc,
        (SELECT lp.LessonId AS lessonId, lp.WatchedPercent AS watchedPercent, lp.LastPositionSeconds AS positionSeconds FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS Metadata
    FROM [LessonProgress] lp INNER JOIN [CourseLessons] cl ON cl.Id = lp.[LessonId] INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId] INNER JOIN [Courses] c ON c.Id = cs.[CourseId] WHERE lp.LastAccessedAtUtc IS NOT NULL
    UNION ALL
    SELECT lc.Id AS ActivityId, lc.[StudentUserId], 'LessonCompletion' AS ActivityType, cl.Title AS Title, cs.Title AS SectionTitle, c.Title AS CourseTitle, c.Id AS CourseId, lc.CompletedAtUtc AS OccurredAtUtc,
        (SELECT lc.LessonId AS lessonId, lc.TimeSpentSeconds AS timeSpentSeconds FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS Metadata
    FROM [LessonCompletions] lc INNER JOIN [CourseLessons] cl ON cl.Id = lc.[LessonId] INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId] INNER JOIN [Courses] c ON c.Id = cs.[CourseId] WHERE lc.Status = 2
    UNION ALL
    SELECT aa.Id AS ActivityId, aa.[StudentUserId], 'AssessmentAttempt' AS ActivityType, la.Title AS Title, cs.Title AS SectionTitle, c.Title AS CourseTitle, c.Id AS CourseId, aa.SubmittedAtUtc AS OccurredAtUtc,
        (SELECT la.Id AS assessmentId, aa.ScorePercent AS scorePercent, aa.Passed AS passed FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS Metadata
    FROM [AssessmentAttempts] aa INNER JOIN [LessonAssessments] la ON la.Id = aa.[AssessmentId] INNER JOIN [CourseLessons] cl ON cl.Id = la.[LessonId] INNER JOIN [CourseSections] cs ON cs.Id = cl.[SectionId] INNER JOIN [Courses] c ON c.Id = cs.[CourseId]
    UNION ALL
    SELECT ea.Id AS ActivityId, ea.[StudentUserId], 'ExamAttempt' AS ActivityType, ex.Title AS Title, NULL AS SectionTitle, c.Title AS CourseTitle, c.Id AS CourseId, ea.SubmittedAtUtc AS OccurredAtUtc,
        (SELECT ex.Id AS examId, ea.ScorePercent AS scorePercent, ea.Passed AS passed FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS Metadata
    FROM [ExamAttempts] ea INNER JOIN [Exams] ex ON ex.Id = ea.[ExamId] INNER JOIN [Courses] c ON c.Id = ex.[CourseId]
    UNION ALL
    SELECT qa.Id AS ActivityId, qa.[StudentUserId], 'QuizAttempt' AS ActivityType, q.Title AS Title, cs.Title AS SectionTitle, c.Title AS CourseTitle, c.Id AS CourseId, qa.SubmittedAtUtc AS OccurredAtUtc,
        (SELECT q.Id AS quizId, qa.ScorePercent AS scorePercent, CASE WHEN qa.ScorePercent >= q.PassingScorePercent THEN 1 ELSE 0 END AS passed FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS Metadata
    FROM [QuizAttempts] qa INNER JOIN [Quizzes] q ON q.Id = qa.[QuizId] LEFT JOIN [CourseSections] cs ON cs.Id = q.[SectionId] INNER JOIN [Courses] c ON c.Id = q.[CourseId]
    UNION ALL
    SELECT asub.Id AS ActivityId, asub.[StudentUserId], 'AssignmentSubmission' AS ActivityType, ca.Title AS Title, cs.Title AS SectionTitle, c.Title AS CourseTitle, c.Id AS CourseId, asub.SubmittedAtUtc AS OccurredAtUtc,
        (SELECT ca.Id AS assignmentId, asub.Status AS status, asub.Score AS score FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS Metadata
    FROM [AssignmentSubmissions] asub INNER JOIN [CourseAssignments] ca ON ca.Id = asub.[AssignmentId] LEFT JOIN [CourseSections] cs ON cs.Id = ca.[SectionId] INNER JOIN [Courses] c ON c.Id = ca.[CourseId]
    UNION ALL
    SELECT lca.Id AS ActivityId, lca.[StudentUserId], 'LiveClassAttendance' AS ActivityType, lc.Title AS Title, NULL AS SectionTitle, c.Title AS CourseTitle, c.Id AS CourseId, lca.JoinedAtUtc AS OccurredAtUtc,
        (SELECT lc.Id AS liveClassId, lca.DurationSeconds AS durationSeconds, lca.Completed AS completed FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) AS Metadata
    FROM [LiveClassAttendees] lca INNER JOIN [LiveClasses] lc ON lc.Id = lca.[LiveClassId] INNER JOIN [Courses] c ON c.Id = lc.[CourseId] WHERE lca.Completed = 1
) combined ORDER BY OccurredAtUtc DESC;