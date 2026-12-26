/*
Read-only SQL Server diagnostic queries for Alpha Medical Academy.
Run against a backup or copy before any proposed repair.
No rows are modified.
*/

-- Duplicate student/course enrollments
SELECT StudentUserId, CourseId, COUNT(*) AS DuplicateCount
FROM dbo.Enrollments
GROUP BY StudentUserId, CourseId
HAVING COUNT(*) > 1;

-- Duplicate course wishlist entries
SELECT StudentUserId, CourseId, COUNT(*) AS DuplicateCount
FROM dbo.CourseWishlistItems
GROUP BY StudentUserId, CourseId
HAVING COUNT(*) > 1;

-- Duplicate payment provider/idempotency keys
SELECT Provider, IdempotencyKey, COUNT(*) AS DuplicateCount
FROM dbo.PaymentTransactions
WHERE IdempotencyKey IS NOT NULL
GROUP BY Provider, IdempotencyKey
HAVING COUNT(*) > 1;

-- Duplicate payment webhook events
SELECT Provider, EventId, COUNT(*) AS DuplicateCount
FROM dbo.PaymentWebhookEvents
GROUP BY Provider, EventId
HAVING COUNT(*) > 1;

-- Duplicate manual assessment scores
SELECT ManualAssessmentId, StudentUserId, COUNT(*) AS DuplicateCount
FROM dbo.ManualAssessmentScores
GROUP BY ManualAssessmentId, StudentUserId
HAVING COUNT(*) > 1;

-- Duplicate student course grades
SELECT CourseId, StudentUserId, COUNT(*) AS DuplicateCount
FROM dbo.StudentCourseGrades
GROUP BY CourseId, StudentUserId
HAVING COUNT(*) > 1;

-- Duplicate refresh-token hashes
SELECT TokenHash, COUNT(*) AS DuplicateCount
FROM dbo.RefreshTokens
GROUP BY TokenHash
HAVING COUNT(*) > 1;

-- Negative financial and grading values
SELECT 'PaymentTransactions.Amount' AS Finding, COUNT(*) AS InvalidCount
FROM dbo.PaymentTransactions WHERE Amount < 0
UNION ALL
SELECT 'PaymentRefunds.Amount', COUNT(*) FROM dbo.PaymentRefunds WHERE Amount < 0
UNION ALL
SELECT 'StudentCourseGrades.FinalPercentage', COUNT(*) FROM dbo.StudentCourseGrades
WHERE FinalPercentage < 0 OR FinalPercentage > 100
UNION ALL
SELECT 'LessonProgress.WatchedPercent', COUNT(*) FROM dbo.LessonProgress
WHERE WatchedPercent < 0 OR WatchedPercent > 100;

-- Invalid subscription periods
SELECT Id, StudentUserId, CurrentPeriodStartUtc, CurrentPeriodEndUtc
FROM dbo.Subscriptions
WHERE CurrentPeriodEndUtc < CurrentPeriodStartUtc;
