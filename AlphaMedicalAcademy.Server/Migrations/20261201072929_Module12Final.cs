using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module12Final : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AltText",
                table: "EducationalResources",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Authors",
                table: "EducationalResources",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Caption",
                table: "EducationalResources",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Citation",
                table: "EducationalResources",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentLanguage",
                table: "EducationalResources",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Doi",
                table: "EducationalResources",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Isbn",
                table: "EducationalResources",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviewCount",
                table: "EducationalResources",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "PreviousVersionId",
                table: "EducationalResources",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublicationYear",
                table: "EducationalResources",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StorageKey",
                table: "EducationalResources",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Transcript",
                table: "EducationalResources",
                type: "nvarchar(max)",
                maxLength: 50000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Version",
                table: "EducationalResources",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VersionNumber",
                table: "EducationalResources",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "ExternalLinkValidations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    IsValid = table.Column<bool>(type: "bit", nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CheckedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RedirectCount = table.Column<int>(type: "int", nullable: false),
                    FinalUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExternalLinkValidations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExternalLinkValidations_CourseLessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "CourseLessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LessonCompletions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TimeSpentSeconds = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonCompletions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonCompletions_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LessonCompletions_CourseLessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "CourseLessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LessonReferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Authors = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PublicationYear = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    JournalOrPublisher = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Doi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Citation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonReferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonReferences_CourseLessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "CourseLessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ResourceAudits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResourceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UserName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OldValuesJson = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: true),
                    NewValuesJson = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResourceAudits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResourceAudits_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ResourceAudits_EducationalResources_ResourceId",
                        column: x => x.ResourceId,
                        principalTable: "EducationalResources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EducationalResources_PreviousVersionId",
                table: "EducationalResources",
                column: "PreviousVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_EducationalResources_StorageKey",
                table: "EducationalResources",
                column: "StorageKey");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalLinkValidations_CheckedAtUtc",
                table: "ExternalLinkValidations",
                column: "CheckedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ExternalLinkValidations_LessonId",
                table: "ExternalLinkValidations",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonCompletions_LessonId",
                table: "LessonCompletions",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_LessonCompletions_StudentUserId_LessonId",
                table: "LessonCompletions",
                columns: new[] { "StudentUserId", "LessonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LessonReferences_LessonId",
                table: "LessonReferences",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "IX_ResourceAudits_CreatedAtUtc",
                table: "ResourceAudits",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ResourceAudits_ResourceId",
                table: "ResourceAudits",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_ResourceAudits_UserId",
                table: "ResourceAudits",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_EducationalResources_EducationalResources_PreviousVersionId",
                table: "EducationalResources",
                column: "PreviousVersionId",
                principalTable: "EducationalResources",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EducationalResources_EducationalResources_PreviousVersionId",
                table: "EducationalResources");

            migrationBuilder.DropTable(
                name: "ExternalLinkValidations");

            migrationBuilder.DropTable(
                name: "LessonCompletions");

            migrationBuilder.DropTable(
                name: "LessonReferences");

            migrationBuilder.DropTable(
                name: "ResourceAudits");

            migrationBuilder.DropIndex(
                name: "IX_EducationalResources_PreviousVersionId",
                table: "EducationalResources");

            migrationBuilder.DropIndex(
                name: "IX_EducationalResources_StorageKey",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "AltText",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "Authors",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "Caption",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "Citation",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "ContentLanguage",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "Doi",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "Isbn",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "PreviewCount",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "PreviousVersionId",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "PublicationYear",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "StorageKey",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "Transcript",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "EducationalResources");

            migrationBuilder.DropColumn(
                name: "VersionNumber",
                table: "EducationalResources");
        }
    }
}