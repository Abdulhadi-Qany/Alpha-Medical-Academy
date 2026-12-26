BEGIN TRANSACTION;
ALTER TABLE [RefreshTokens] ADD [FamilyId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

UPDATE dbo.RefreshTokens SET FamilyId = NEWID() WHERE FamilyId = '00000000-0000-0000-0000-000000000000';

CREATE INDEX [IX_RefreshTokens_UserId_FamilyId] ON [RefreshTokens] ([UserId], [FamilyId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261222064508_RefreshTokenFamilies', N'10.0.15');

COMMIT;
GO

