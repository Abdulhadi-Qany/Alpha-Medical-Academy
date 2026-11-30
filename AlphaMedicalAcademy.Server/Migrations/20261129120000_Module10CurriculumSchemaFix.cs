using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    [DbContext(typeof(Data.ApplicationDbContext))]
    [Migration("20261129120000_Module10CurriculumSchemaFix")]
    public partial class Module10CurriculumSchemaFix : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // CourseSections drift: columns present in the model but missing from some databases.
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseSections', 'LearningObjectivesJson') IS NULL " +
                "ALTER TABLE dbo.CourseSections ADD LearningObjectivesJson nvarchar(4000) NULL;");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseSections', 'CompletionRequirementsJson') IS NULL " +
                "ALTER TABLE dbo.CourseSections ADD CompletionRequirementsJson nvarchar(2000) NULL;");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseSections', 'IsAvailable') IS NULL " +
                "ALTER TABLE dbo.CourseSections ADD IsAvailable bit NOT NULL DEFAULT(1);");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseSections', 'AvailabilityDateUtc') IS NULL " +
                "ALTER TABLE dbo.CourseSections ADD AvailabilityDateUtc datetimeoffset NULL;");

            // CourseLessons drift.
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseLessons', 'ExternalUrl') IS NULL " +
                "ALTER TABLE dbo.CourseLessons ADD ExternalUrl nvarchar(2048) NULL;");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseLessons', 'ResourceUrl') IS NULL " +
                "ALTER TABLE dbo.CourseLessons ADD ResourceUrl nvarchar(2048) NULL;");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseLessons', 'LessonType') IS NULL " +
                "ALTER TABLE dbo.CourseLessons ADD LessonType nvarchar(30) NOT NULL DEFAULT('TextLesson');");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseLessons', 'IsFreePreview') IS NULL " +
                "ALTER TABLE dbo.CourseLessons ADD IsFreePreview bit NOT NULL DEFAULT(0);");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseLessons', 'IsRequired') IS NULL " +
                "ALTER TABLE dbo.CourseLessons ADD IsRequired bit NOT NULL DEFAULT(1);");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseLessons', 'AvailabilityDateUtc') IS NULL " +
                "ALTER TABLE dbo.CourseLessons ADD AvailabilityDateUtc datetimeoffset NULL;");
            migrationBuilder.Sql(
                "IF COL_LENGTH('dbo.CourseLessons', 'PrerequisiteLessonId') IS NULL " +
                "ALTER TABLE dbo.CourseLessons ADD PrerequisiteLessonId uniqueidentifier NULL;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseLessons', 'PrerequisiteLessonId') IS NOT NULL ALTER TABLE dbo.CourseLessons DROP COLUMN PrerequisiteLessonId;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseLessons', 'AvailabilityDateUtc') IS NOT NULL ALTER TABLE dbo.CourseLessons DROP COLUMN AvailabilityDateUtc;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseLessons', 'IsRequired') IS NOT NULL ALTER TABLE dbo.CourseLessons DROP COLUMN IsRequired;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseLessons', 'IsFreePreview') IS NOT NULL ALTER TABLE dbo.CourseLessons DROP COLUMN IsFreePreview;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseLessons', 'LessonType') IS NOT NULL ALTER TABLE dbo.CourseLessons DROP COLUMN LessonType;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseLessons', 'ResourceUrl') IS NOT NULL ALTER TABLE dbo.CourseLessons DROP COLUMN ResourceUrl;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseLessons', 'ExternalUrl') IS NOT NULL ALTER TABLE dbo.CourseLessons DROP COLUMN ExternalUrl;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseSections', 'AvailabilityDateUtc') IS NOT NULL ALTER TABLE dbo.CourseSections DROP COLUMN AvailabilityDateUtc;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseSections', 'IsAvailable') IS NOT NULL ALTER TABLE dbo.CourseSections DROP COLUMN IsAvailable;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseSections', 'CompletionRequirementsJson') IS NOT NULL ALTER TABLE dbo.CourseSections DROP COLUMN CompletionRequirementsJson;");
            migrationBuilder.Sql("IF COL_LENGTH('dbo.CourseSections', 'LearningObjectivesJson') IS NOT NULL ALTER TABLE dbo.CourseSections DROP COLUMN LearningObjectivesJson;");
        }
    }
}