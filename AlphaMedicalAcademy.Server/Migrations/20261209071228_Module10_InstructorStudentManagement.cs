using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module10_InstructorStudentManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudentAcademicNotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RelatedLessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RelatedAssessmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FollowUpAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    IsArchived = table.Column<bool>(type: "bit", nullable: false),
                    Visibility = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    IsPinned = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentAcademicNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentAcademicNotes_AspNetUsers_InstructorUserId",
                        column: x => x.InstructorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAcademicNotes_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAcademicNotes_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentAttendanceCorrections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttendanceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    NewStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CorrectedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentAttendanceCorrections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentAttendanceCorrections_AspNetUsers_InstructorUserId",
                        column: x => x.InstructorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAttendanceCorrections_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAttendanceCorrections_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentAttendanceCorrections_LiveClassAttendees_AttendanceId",
                        column: x => x.AttendanceId,
                        principalTable: "LiveClassAttendees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentCommunicationReferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    InstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Channel = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(max)", maxLength: 20000, nullable: false),
                    SentAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentCommunicationReferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentCommunicationReferences_AspNetUsers_InstructorUserId",
                        column: x => x.InstructorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentCommunicationReferences_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentCommunicationReferences_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentEnrollmentActionLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PreviousStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                    NewStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentEnrollmentActionLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentEnrollmentActionLogs_AspNetUsers_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentEnrollmentActionLogs_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentFollowUpTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedToInstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: true),
                    Priority = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentFollowUpTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentFollowUpTasks_AspNetUsers_InstructorUserId",
                        column: x => x.InstructorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentFollowUpTasks_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentFollowUpTasks_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentRiskIndicators",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RiskLevel = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ProgressPercent = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AverageGrade = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    InactiveDays = table.Column<int>(type: "int", nullable: false),
                    PendingAssignments = table.Column<int>(type: "int", nullable: false),
                    MissedLiveClasses = table.Column<int>(type: "int", nullable: false),
                    ReasonsJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    CalculatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResolutionStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ResolutionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentRiskIndicators", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentRiskIndicators_AspNetUsers_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentRiskIndicators_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentRiskIndicators_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentSupportActivities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActivityType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentSupportActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentSupportActivities_AspNetUsers_InstructorUserId",
                        column: x => x.InstructorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSupportActivities_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentSupportActivities_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAcademicNotes_CourseId_StudentUserId_CreatedAtUtc",
                table: "StudentAcademicNotes",
                columns: new[] { "CourseId", "StudentUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAcademicNotes_InstructorUserId",
                table: "StudentAcademicNotes",
                column: "InstructorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAcademicNotes_StudentUserId",
                table: "StudentAcademicNotes",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttendanceCorrections_AttendanceId_CorrectedAtUtc",
                table: "StudentAttendanceCorrections",
                columns: new[] { "AttendanceId", "CorrectedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttendanceCorrections_CourseId",
                table: "StudentAttendanceCorrections",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttendanceCorrections_InstructorUserId",
                table: "StudentAttendanceCorrections",
                column: "InstructorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentAttendanceCorrections_StudentUserId",
                table: "StudentAttendanceCorrections",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCommunicationReferences_CourseId_StudentUserId_SentAtUtc",
                table: "StudentCommunicationReferences",
                columns: new[] { "CourseId", "StudentUserId", "SentAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentCommunicationReferences_InstructorUserId",
                table: "StudentCommunicationReferences",
                column: "InstructorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCommunicationReferences_StudentUserId",
                table: "StudentCommunicationReferences",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentEnrollmentActionLogs_ActorUserId",
                table: "StudentEnrollmentActionLogs",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentEnrollmentActionLogs_EnrollmentId_CreatedAtUtc",
                table: "StudentEnrollmentActionLogs",
                columns: new[] { "EnrollmentId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentFollowUpTasks_CourseId_StudentUserId_Status_DueAtUtc",
                table: "StudentFollowUpTasks",
                columns: new[] { "CourseId", "StudentUserId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentFollowUpTasks_InstructorUserId",
                table: "StudentFollowUpTasks",
                column: "InstructorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentFollowUpTasks_StudentUserId",
                table: "StudentFollowUpTasks",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentRiskIndicators_CourseId_StudentUserId_CalculatedAtUtc",
                table: "StudentRiskIndicators",
                columns: new[] { "CourseId", "StudentUserId", "CalculatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentRiskIndicators_ReviewedByUserId",
                table: "StudentRiskIndicators",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentRiskIndicators_StudentUserId",
                table: "StudentRiskIndicators",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSupportActivities_CourseId_StudentUserId_CreatedAtUtc",
                table: "StudentSupportActivities",
                columns: new[] { "CourseId", "StudentUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentSupportActivities_InstructorUserId",
                table: "StudentSupportActivities",
                column: "InstructorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentSupportActivities_StudentUserId",
                table: "StudentSupportActivities",
                column: "StudentUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentAcademicNotes");

            migrationBuilder.DropTable(
                name: "StudentAttendanceCorrections");

            migrationBuilder.DropTable(
                name: "StudentCommunicationReferences");

            migrationBuilder.DropTable(
                name: "StudentEnrollmentActionLogs");

            migrationBuilder.DropTable(
                name: "StudentFollowUpTasks");

            migrationBuilder.DropTable(
                name: "StudentRiskIndicators");

            migrationBuilder.DropTable(
                name: "StudentSupportActivities");
        }
    }
}
