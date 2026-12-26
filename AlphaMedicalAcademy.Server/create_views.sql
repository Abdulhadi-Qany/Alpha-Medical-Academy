-- StudentDashboardSummary View
CREATE VIEW dbo.StudentDashboardSummary AS
SELECT
    u.Id AS StudentUserId,
    u.FirstName,
    u.LastName,
    u.Email,
    u.TimeZone,
    COUNT(DISTINCT e.Id) FILTER (WHERE e.Status = 7) AS ActiveEnrollmentsCount,
    COUNT(DISTINCT e.Id) FILTER (WHERE e.Status = 8) AS CompletedCoursesCount,
    COUNT(DISTINCT e.Id) FILTER (WHERE e.Status = 6) AS PendingEnrollmentsCount,
    COALESCE(SUM(lp.TotalWatchTimeSeconds), 0) / 3600.0 AS TotalStudyHours,
    COUNT(DISTINCT lc.Id) FILTER (WHERE lc.Status = 2) AS LessonsCompletedCount,
    COUNT(DISTINCT cc.Id) AS CertificatesEarnedCount,
    COUNT(DISTINCT n.Id) FILTER (WHERE n.ReadAtUtc IS NULL) AS UnreadNotificationsCount,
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

-- StudentCourseProgress View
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
    COUNT(DISTINCT cl.Id) FILTER (WHERE cl.IsRequired = 1) AS RequiredLessons,
    COUNT(DISTINCT lc.LessonId) FILTER (WHERE lc.Status = 2) AS CompletedLessons,
    COUNT(DISTINCT lc.LessonId) FILTER (WHERE lc.Status = 1) AS InProgressLessons,
    COUNT(DISTINCT la.Id) AS TotalLessonAssessments,
    COUNT(DISTINCT aa.Id) FILTER (WHERE aa.Passed = 1) AS PassedLessonAssessments,
    COUNT(DISTINCT ex.Id) AS TotalExams,
    COUNT(DISTINCT ea.Id) FILTER (WHERE ea.Passed = 1) AS PassedExams,
    COUNT(DISTINCT q.Id) AS TotalQuizzes,
    COUNT(DISTINCT qa.Id) FILTER (WHERE qa.ScorePercent >= q.PassingScorePercent) AS PassedQuizzes,
    COUNT(DISTINCT ca.Id) AS TotalAssignments,
    COUNT(DISTINCT asub.Id) FILTER (WHERE asub.Status IN (7,10)) AS SubmittedAssignments,
    COUNT(DISTINCT asub.Id) FILTER (WHERE asub.Status = 10) AS GradedAssignments,
    ROUND(
        CASE
            WHEN COUNT(DISTINCT cl.Id) FILTER (WHERE cl.IsRequired = 1) > 0
            THEN COUNT(DISTINCT lc.LessonId) FILTER (WHERE lc.Status = 2) * 100.0 / COUNT(DISTINCT cl.Id) FILTER (WHERE cl.IsRequired = 1)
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