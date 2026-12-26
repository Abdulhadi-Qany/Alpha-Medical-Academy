using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module08_AssignmentLifecycleTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ArchivedAtUtc",
                table: "CourseAssignments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishedAtUtc",
                table: "CourseAssignments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "CourseAssignments",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "AssignmentTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Instructions = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                    AssignmentType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    MaxScore = table.Column<int>(type: "int", nullable: false),
                    PassingMarks = table.Column<int>(type: "int", nullable: false),
                    AllowLateSubmissions = table.Column<bool>(type: "bit", nullable: false),
                    AllowResubmissions = table.Column<bool>(type: "bit", nullable: false),
                    AllowedFileTypes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    MaxUploadSizeMb = table.Column<int>(type: "int", nullable: false),
                    ReferenceAttachmentsJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    RubricJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: true),
                    AllowExternalLink = table.Column<bool>(type: "bit", nullable: false),
                    GroupMode = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    GroupMaxSize = table.Column<int>(type: "int", nullable: false),
                    AllowStudentGroupFormation = table.Column<bool>(type: "bit", nullable: false),
                    IsSystemTemplate = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentTemplates_AspNetUsers_InstructorUserId",
                        column: x => x.InstructorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentTemplates_InstructorUserId_IsSystemTemplate",
                table: "AssignmentTemplates",
                columns: new[] { "InstructorUserId", "IsSystemTemplate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssignmentTemplates");

            migrationBuilder.DropColumn(
                name: "ArchivedAtUtc",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "PublishedAtUtc",
                table: "CourseAssignments");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "CourseAssignments");
        }
    }
}
