using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class LiveClassModule27 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AccessPolicy",
                table: "LiveClasses",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsProvisioned",
                table: "LiveClasses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "JoinInstructions",
                table: "LiveClasses",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Provider",
                table: "LiveClasses",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ProviderMeetingId",
                table: "LiveClasses",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecordingRetentionDays",
                table: "LiveClasses",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RecurrenceParentId",
                table: "LiveClasses",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecurrenceRule",
                table: "LiveClasses",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReminderMinutes",
                table: "LiveClasses",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReminderSent",
                table: "LiveClasses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TimeZone",
                table: "LiveClasses",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "LiveClassRecordings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LiveClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Password = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    RetentionUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LiveClassRecordings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LiveClassRecordings_LiveClasses_LiveClassId",
                        column: x => x.LiveClassId,
                        principalTable: "LiveClasses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LiveClassRegistrations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LiveClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RegisteredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReminderSentAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LiveClassRegistrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LiveClassRegistrations_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LiveClassRegistrations_LiveClasses_LiveClassId",
                        column: x => x.LiveClassId,
                        principalTable: "LiveClasses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LiveClassRecordings_LiveClassId",
                table: "LiveClassRecordings",
                column: "LiveClassId");

            migrationBuilder.CreateIndex(
                name: "IX_LiveClassRegistrations_LiveClassId_StudentUserId",
                table: "LiveClassRegistrations",
                columns: new[] { "LiveClassId", "StudentUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LiveClassRegistrations_StudentUserId",
                table: "LiveClassRegistrations",
                column: "StudentUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LiveClassRecordings");

            migrationBuilder.DropTable(
                name: "LiveClassRegistrations");

            migrationBuilder.DropColumn(
                name: "AccessPolicy",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "IsProvisioned",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "JoinInstructions",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "ProviderMeetingId",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "RecordingRetentionDays",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "RecurrenceParentId",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "RecurrenceRule",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "ReminderMinutes",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "ReminderSent",
                table: "LiveClasses");

            migrationBuilder.DropColumn(
                name: "TimeZone",
                table: "LiveClasses");
        }
    }
}
