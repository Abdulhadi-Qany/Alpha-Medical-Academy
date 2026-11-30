using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class AssignmentModule19 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowExternalLink",
                table: "CourseAssignments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AllowedFileTypes",
                table: "CourseAssignments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "CourseAssignments",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LateSubmissionPolicy",
                table: "CourseAssignments",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LessonId",
                table: "CourseAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxUploadSizeMb",
                table: "CourseAssignments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PassingMarks",
                table: "CourseAssignments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceAttachments",
                table: "CourseAssignments",
                type: "nvarchar(max)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResubmissionPolicy",
                table: "CourseAssignments",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RubricJson",
                table: "CourseAssignments",
                type: "nvarchar(max)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SectionId",
                table: "CourseAssignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartsAtUtc",
                table: "CourseAssignments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalUrl",
                table: "AssignmentSubmissions",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RubricScoresJson",
                table: "AssignmentSubmissions",
                type: "nvarchar(max)",
                maxLength: 8000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AssignmentAttachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoredPath = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentAttachments_AssignmentSubmissions_SubmissionId",
                        column: x => x.SubmissionId,
                        principalTable: "AssignmentSubmissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseAssignments_LessonId",
                table: "CourseAssignments",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseAssignments_SectionId",
                table: "CourseAssignments",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentAttachments_SubmissionId",
                table: "AssignmentAttachments",
                column: "SubmissionId");

            migrationBuilder.AddForeignKey(
                name: "FK_CourseAssignments_CourseLessons_LessonId",
                table: "CourseAssignments",
                column: "LessonId",
                principalTable: "CourseLessons",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CourseAssignments_CourseSections_SectionId",
                table: "CourseAssignments",
                column: "SectionId",
                principalTable: "CourseSections",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CourseAssignments_CourseLessons_LessonId",
                table: "CourseAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseAssignments_CourseSections_SectionId",
                table: "CourseAssignments");

            migrationBuilder.DropTable(
                name: "AssignmentAttachments");

            migrationBuilder.DropIndex(
                name: "IX_CourseAssignments_LessonId",
                table: "CourseAssignments");

            migrationBuilder.DropIndex(
                name: "IX_CourseAssignments_SectionId",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "AllowExternalLink",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "AllowedFileTypes",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "LateSubmissionPolicy",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "LessonId",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "MaxUploadSizeMb",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "PassingMarks",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "ReferenceAttachments",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "ResubmissionPolicy",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "RubricJson",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "SectionId",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "StartsAtUtc",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "ExternalUrl",
                table: "AssignmentSubmissions");

            migrationBuilder.DropColumn(
                name: "RubricScoresJson",
                table: "AssignmentSubmissions");
        }
    }
}
