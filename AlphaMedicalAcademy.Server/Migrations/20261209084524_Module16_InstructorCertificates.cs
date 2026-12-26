using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module16_InstructorCertificates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AwardReason",
                table: "StudentAchievements",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AwardedByUserId",
                table: "StudentAchievements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CourseId",
                table: "StudentAchievements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRevoked",
                table: "StudentAchievements",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RevocationReason",
                table: "StudentAchievements",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RevokedAtUtc",
                table: "StudentAchievements",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CertificateAuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PreviousStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    NewStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificateAuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CertificateAuditLogs_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CertificateAuditLogs_CourseCertificates_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "CourseCertificates",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CertificateAuditLogs_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalTable: "Enrollments",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseCompletionEvaluations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OverallProgressPercent = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    FinalScorePercent = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    AttendancePercent = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    OutstandingRequirementsJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    SourceDataJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    EvaluatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseCompletionEvaluations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseCompletionEvaluations_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseCompletionRuleHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequirementType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Threshold = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ChangedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseCompletionRuleHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseCompletionRuleHistories_AspNetUsers_ChangedById",
                        column: x => x.ChangedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseCompletionRuleHistories_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CertificateAuditLogs_ActorId",
                table: "CertificateAuditLogs",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_CertificateAuditLogs_CertificateId_OccurredAtUtc",
                table: "CertificateAuditLogs",
                columns: new[] { "CertificateId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CertificateAuditLogs_EnrollmentId_OccurredAtUtc",
                table: "CertificateAuditLogs",
                columns: new[] { "EnrollmentId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseCompletionEvaluations_EnrollmentId_EvaluatedAtUtc",
                table: "CourseCompletionEvaluations",
                columns: new[] { "EnrollmentId", "EvaluatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseCompletionRuleHistories_ChangedById",
                table: "CourseCompletionRuleHistories",
                column: "ChangedById");

            migrationBuilder.CreateIndex(
                name: "IX_CourseCompletionRuleHistories_CourseId_ChangedAtUtc",
                table: "CourseCompletionRuleHistories",
                columns: new[] { "CourseId", "ChangedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CertificateAuditLogs");

            migrationBuilder.DropTable(
                name: "CourseCompletionEvaluations");

            migrationBuilder.DropTable(
                name: "CourseCompletionRuleHistories");

            migrationBuilder.DropColumn(
                name: "AwardReason",
                table: "StudentAchievements");

            migrationBuilder.DropColumn(
                name: "AwardedByUserId",
                table: "StudentAchievements");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "StudentAchievements");

            migrationBuilder.DropColumn(
                name: "IsRevoked",
                table: "StudentAchievements");

            migrationBuilder.DropColumn(
                name: "RevocationReason",
                table: "StudentAchievements");

            migrationBuilder.DropColumn(
                name: "RevokedAtUtc",
                table: "StudentAchievements");
        }
    }
}
