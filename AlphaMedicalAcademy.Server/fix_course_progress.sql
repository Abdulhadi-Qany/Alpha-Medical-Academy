-- Drop and recreate StudentCourseProgress View with proper enum casting
DROP VIEW IF EXISTS dbo.StudentCourseProgress;
GO

CREATE VIEW dbo.StudentCourseProgress AS
SELECT
    e.[StudentUserId] AS StudentUserId,
    e.[CourseId],
    c.Title AS CourseTitle,
    c.Slug AS CourseSlug,
    c.ThumbnailUrl,
    CAST(e.Status AS INT) AS EnrollmentStatus,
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
    CAST(scg.ReleaseStatus AS INT) AS GradeReleaseStatus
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
GO