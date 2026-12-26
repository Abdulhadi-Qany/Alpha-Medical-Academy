BEGIN TRANSACTION;

IF EXISTS (
    SELECT 1 FROM dbo.PaymentRefunds
    WHERE Amount < 0 OR Amount > 99999999.99
) THROW 50001, 'Database integrity migration blocked: PaymentRefunds contains an amount outside decimal(10,2) or negative.', 1;

IF EXISTS (
    SELECT 1 FROM dbo.Courses
    WHERE LearningHours < 0 OR LearningHours > 99999999.99
) THROW 50002, 'Database integrity migration blocked: Courses contains LearningHours outside decimal(10,2).', 1;

IF EXISTS (
    SELECT 1 FROM dbo.CourseGradingConfigs
    WHERE LatePenaltyPercent < 0 OR LatePenaltyPercent > 100
) THROW 50003, 'Database integrity migration blocked: CourseGradingConfigs contains an invalid LatePenaltyPercent.', 1;


DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[PaymentRefunds]') AND [c].[name] = N'Amount');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [PaymentRefunds] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [PaymentRefunds] ALTER COLUMN [Amount] decimal(10,2) NOT NULL;

DECLARE @var1 nvarchar(max);
SELECT @var1 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Courses]') AND [c].[name] = N'LearningHours');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Courses] DROP CONSTRAINT ' + @var1 + ';');
ALTER TABLE [Courses] ALTER COLUMN [LearningHours] decimal(10,2) NOT NULL;

DECLARE @var2 nvarchar(max);
SELECT @var2 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CourseGradingConfigs]') AND [c].[name] = N'LatePenaltyPercent');
IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [CourseGradingConfigs] DROP CONSTRAINT ' + @var2 + ';');
ALTER TABLE [CourseGradingConfigs] ALTER COLUMN [LatePenaltyPercent] decimal(5,2) NOT NULL;

ALTER TABLE [Subscriptions] ADD CONSTRAINT [CK_Subscription_Period_Valid] CHECK ([CurrentPeriodEndUtc] >= [CurrentPeriodStartUtc]);

ALTER TABLE [Subscriptions] ADD CONSTRAINT [CK_Subscription_Price_NonNegative] CHECK ([Price] >= 0);

ALTER TABLE [SubscriptionInvoices] ADD CONSTRAINT [CK_SubscriptionInvoice_Amount_NonNegative] CHECK ([Amount] >= 0);

ALTER TABLE [SubscriptionInvoices] ADD CONSTRAINT [CK_SubscriptionInvoice_Period_Valid] CHECK ([BillingPeriodEndUtc] >= [BillingPeriodStartUtc]);

ALTER TABLE [StudentCourseGrades] ADD CONSTRAINT [CK_StudentCourseGrade_Adjustment_Range] CHECK ([ManualAdjustmentPercent] >= -100 AND [ManualAdjustmentPercent] <= 100);

ALTER TABLE [StudentCourseGrades] ADD CONSTRAINT [CK_StudentCourseGrade_FinalPercentage_Range] CHECK ([FinalPercentage] >= 0 AND [FinalPercentage] <= 100);

ALTER TABLE [StudentCourseGrades] ADD CONSTRAINT [CK_StudentCourseGrade_Gpa_Range] CHECK ([GpaPoints] IS NULL OR ([GpaPoints] >= 0 AND [GpaPoints] <= 4));

ALTER TABLE [PaymentTransactions] ADD CONSTRAINT [CK_PaymentTransaction_Amount_NonNegative] CHECK ([Amount] >= 0);

ALTER TABLE [PaymentTransactions] ADD CONSTRAINT [CK_PaymentTransaction_Refunded_NonNegative] CHECK ([RefundedAmount] >= 0);

ALTER TABLE [PaymentRefunds] ADD CONSTRAINT [CK_PaymentRefund_Amount_NonNegative] CHECK ([Amount] >= 0);

ALTER TABLE [PaymentOrders] ADD CONSTRAINT [CK_PaymentOrder_Discount_NonNegative] CHECK ([DiscountAmount] >= 0);

ALTER TABLE [PaymentOrders] ADD CONSTRAINT [CK_PaymentOrder_Subtotal_NonNegative] CHECK ([SubtotalAmount] >= 0);

ALTER TABLE [PaymentOrders] ADD CONSTRAINT [CK_PaymentOrder_Tax_NonNegative] CHECK ([TaxAmount] >= 0);

ALTER TABLE [PaymentOrders] ADD CONSTRAINT [CK_PaymentOrder_Total_NonNegative] CHECK ([TotalAmount] >= 0);

ALTER TABLE [ManualAssessmentScores] ADD CONSTRAINT [CK_ManualAssessmentScore_ObtainedMarks_NonNegative] CHECK ([ObtainedMarks] IS NULL OR [ObtainedMarks] >= 0);

ALTER TABLE [ManualAssessments] ADD CONSTRAINT [CK_ManualAssessment_MaxMarks_NonNegative] CHECK ([MaxMarks] >= 0);

ALTER TABLE [LessonProgress] ADD CONSTRAINT [CK_LessonProgress_Position_NonNegative] CHECK ([LastPositionSeconds] >= 0);

ALTER TABLE [LessonProgress] ADD CONSTRAINT [CK_LessonProgress_WatchedPercent_Range] CHECK ([WatchedPercent] >= 0 AND [WatchedPercent] <= 100);

ALTER TABLE [GradeCategories] ADD CONSTRAINT [CK_GradeCategory_Weight_Range] CHECK ([Weight] >= 0 AND [Weight] <= 100);

ALTER TABLE [Enrollments] ADD CONSTRAINT [CK_Enrollment_AmountPaid_NonNegative] CHECK ([AmountPaid] >= 0);

ALTER TABLE [Courses] ADD CONSTRAINT [CK_Course_DiscountPrice_NonNegative] CHECK ([DiscountPrice] IS NULL OR [DiscountPrice] >= 0);

ALTER TABLE [Courses] ADD CONSTRAINT [CK_Course_LearningHours_NonNegative] CHECK ([LearningHours] >= 0);

ALTER TABLE [Courses] ADD CONSTRAINT [CK_Course_Price_NonNegative] CHECK ([Price] >= 0);

ALTER TABLE [CourseGradingConfigs] ADD CONSTRAINT [CK_CourseGradingConfig_LatePenalty_Range] CHECK ([LatePenaltyPercent] >= 0 AND [LatePenaltyPercent] <= 100);

ALTER TABLE [CourseGradingConfigs] ADD CONSTRAINT [CK_CourseGradingConfig_PassingScore_Range] CHECK ([PassingScorePercent] >= 0 AND [PassingScorePercent] <= 100);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261222063141_DatabaseIntegrityChecks', N'10.0.15');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [RefreshTokens] ADD [FamilyId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

UPDATE dbo.RefreshTokens SET FamilyId = NEWID() WHERE FamilyId = '00000000-0000-0000-0000-000000000000';

CREATE INDEX [IX_RefreshTokens_UserId_FamilyId] ON [RefreshTokens] ([UserId], [FamilyId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261222064508_RefreshTokenFamilies', N'10.0.15');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE INDEX [IX_PaymentTransactions_Status_CreatedAtUtc] ON [PaymentTransactions] ([Status], [CreatedAtUtc]);

CREATE INDEX [IX_InAppNotifications_RecipientUserId_IsArchived_CreatedAtUtc] ON [InAppNotifications] ([RecipientUserId], [IsArchived], [CreatedAtUtc]);

CREATE INDEX [IX_Enrollments_CourseId_Status_StudentUserId] ON [Enrollments] ([CourseId], [Status], [StudentUserId]);

CREATE INDEX [IX_Courses_Status_PublishedAtUtc_Id] ON [Courses] ([Status], [PublishedAtUtc], [Id]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261222071222_PerformanceIndexes06', N'10.0.15');

COMMIT;
GO

