using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module15_InstructorCommunications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsMuted",
                table: "MessageParticipants",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPinned",
                table: "MessageParticipants",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CourseId",
                table: "MessageConversations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "Announcements",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "Announcements",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Announcements",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TargetAudience",
                table: "Announcements",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "InstructorCommunicationAuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorCommunicationAuditEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorCommunicationAuditEvents_InstructorProfiles_InstructorProfileId",
                        column: x => x.InstructorProfileId,
                        principalTable: "InstructorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorCommunicationSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentMessagesEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ReadReceiptsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    InAppNotificationsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    EmailNotificationsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    NotificationFrequency = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DefaultAnnouncementTimezone = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DefaultAnnouncementPriority = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorCommunicationSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorCommunicationSettings_InstructorProfiles_InstructorProfileId",
                        column: x => x.InstructorProfileId,
                        principalTable: "InstructorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MessageConversations_CourseId",
                table: "MessageConversations",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorCommunicationAuditEvents_InstructorProfileId_OccurredAtUtc",
                table: "InstructorCommunicationAuditEvents",
                columns: new[] { "InstructorProfileId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InstructorCommunicationSettings_InstructorProfileId",
                table: "InstructorCommunicationSettings",
                column: "InstructorProfileId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_MessageConversations_Courses_CourseId",
                table: "MessageConversations",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MessageConversations_Courses_CourseId",
                table: "MessageConversations");

            migrationBuilder.DropTable(
                name: "InstructorCommunicationAuditEvents");

            migrationBuilder.DropTable(
                name: "InstructorCommunicationSettings");

            migrationBuilder.DropIndex(
                name: "IX_MessageConversations_CourseId",
                table: "MessageConversations");

            migrationBuilder.DropColumn(
                name: "IsMuted",
                table: "MessageParticipants");

            migrationBuilder.DropColumn(
                name: "IsPinned",
                table: "MessageParticipants");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "MessageConversations");

            migrationBuilder.DropColumn(
                name: "IsArchived",
                table: "Announcements");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "Announcements");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Announcements");

            migrationBuilder.DropColumn(
                name: "TargetAudience",
                table: "Announcements");
        }
    }
}
