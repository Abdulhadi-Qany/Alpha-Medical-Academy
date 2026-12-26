using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module11_InstructorCommunity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AnsweredAtUtc",
                table: "ForumDiscussions",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AnsweredByUserId",
                table: "ForumDiscussions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CommunityCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityCategories_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseCommunitySettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DiscussionsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    QuestionsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    StudentTopicsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    StudentRepliesEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AttachmentsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ReactionsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ApprovalRequired = table.Column<bool>(type: "bit", nullable: false),
                    DiscussionGuidelines = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseCommunitySettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseCommunitySettings_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DiscussionContentHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DiscussionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReplyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousContent = table.Column<string>(type: "nvarchar(max)", maxLength: 20000, nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscussionContentHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DiscussionContentHistories_AspNetUsers_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DiscussionContentHistories_ForumDiscussions_DiscussionId",
                        column: x => x.DiscussionId,
                        principalTable: "ForumDiscussions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DiscussionContentHistories_ForumReplies_ReplyId",
                        column: x => x.ReplyId,
                        principalTable: "ForumReplies",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityCategories_CourseId_DisplayOrder",
                table: "CommunityCategories",
                columns: new[] { "CourseId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseCommunitySettings_CourseId",
                table: "CourseCommunitySettings",
                column: "CourseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionContentHistories_ChangedByUserId",
                table: "DiscussionContentHistories",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionContentHistories_DiscussionId_ChangedAtUtc",
                table: "DiscussionContentHistories",
                columns: new[] { "DiscussionId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DiscussionContentHistories_ReplyId_ChangedAtUtc",
                table: "DiscussionContentHistories",
                columns: new[] { "ReplyId", "ChangedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommunityCategories");

            migrationBuilder.DropTable(
                name: "CourseCommunitySettings");

            migrationBuilder.DropTable(
                name: "DiscussionContentHistories");

            migrationBuilder.DropColumn(
                name: "AnsweredAtUtc",
                table: "ForumDiscussions");

            migrationBuilder.DropColumn(
                name: "AnsweredByUserId",
                table: "ForumDiscussions");
        }
    }
}
