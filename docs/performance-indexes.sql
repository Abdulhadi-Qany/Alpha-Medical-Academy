BEGIN TRANSACTION;
CREATE INDEX [IX_PaymentTransactions_Status_CreatedAtUtc] ON [PaymentTransactions] ([Status], [CreatedAtUtc]);

CREATE INDEX [IX_InAppNotifications_RecipientUserId_IsArchived_CreatedAtUtc] ON [InAppNotifications] ([RecipientUserId], [IsArchived], [CreatedAtUtc]);

CREATE INDEX [IX_Enrollments_CourseId_Status_StudentUserId] ON [Enrollments] ([CourseId], [Status], [StudentUserId]);

CREATE INDEX [IX_Courses_Status_PublishedAtUtc_Id] ON [Courses] ([Status], [PublishedAtUtc], [Id]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261222071222_PerformanceIndexes06', N'10.0.15');

COMMIT;
GO

