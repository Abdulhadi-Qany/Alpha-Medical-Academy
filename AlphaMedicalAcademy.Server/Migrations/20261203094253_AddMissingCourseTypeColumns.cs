using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingCourseTypeColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'NameFa')
                    ALTER TABLE [CourseTypes] ADD [NameFa] nvarchar(100) NOT NULL DEFAULT '';

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'NamePs')
                    ALTER TABLE [CourseTypes] ADD [NamePs] nvarchar(100) NOT NULL DEFAULT '';

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'DescriptionFa')
                    ALTER TABLE [CourseTypes] ADD [DescriptionFa] nvarchar(1000) NULL;

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'DescriptionPs')
                    ALTER TABLE [CourseTypes] ADD [DescriptionPs] nvarchar(1000) NULL;

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'IsDeleted')
                    ALTER TABLE [CourseTypes] ADD [IsDeleted] bit NOT NULL DEFAULT 0;

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'DisplayOrder')
                    ALTER TABLE [CourseTypes] ADD [DisplayOrder] int NOT NULL DEFAULT 0;

                IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'DeletedAtUtc')
                    ALTER TABLE [CourseTypes] ADD [DeletedAtUtc] datetimeoffset NULL;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'NameFa')
                    ALTER TABLE [CourseTypes] DROP COLUMN [NameFa];

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'NamePs')
                    ALTER TABLE [CourseTypes] DROP COLUMN [NamePs];

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'DescriptionFa')
                    ALTER TABLE [CourseTypes] DROP COLUMN [DescriptionFa];

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'DescriptionPs')
                    ALTER TABLE [CourseTypes] DROP COLUMN [DescriptionPs];

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'IsDeleted')
                    ALTER TABLE [CourseTypes] DROP COLUMN [IsDeleted];

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'DisplayOrder')
                    ALTER TABLE [CourseTypes] DROP COLUMN [DisplayOrder];

                IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CourseTypes' AND COLUMN_NAME = 'DeletedAtUtc')
                    ALTER TABLE [CourseTypes] DROP COLUMN [DeletedAtUtc];
            ");
        }
    }
}