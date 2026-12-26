using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class DashboardIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // LessonProgress indexes for dashboard queries
            migrationBuilder.CreateIndex(
                name: "IX_LessonProgress_StudentUserId_LastAccessedAtUtc",
                table: "LessonProgress",
                columns: new[] { "StudentUserId", "LastAccessedAtUtc" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_LessonProgress_StudentUserId_CompletedAtUtc",
                table: "LessonProgress",
                columns: new[] { "StudentUserId", "CompletedAtUtc" });

            // LessonCompletion indexes
            migrationBuilder.CreateIndex(
                name: "IX_LessonCompletion_StudentUserId_CompletedAtUtc",
                table: "LessonCompletions",
                columns: new[] { "StudentUserId", "CompletedAtUtc" },
                descending: new[] { false, true });

            // AssessmentAttempt indexes
            migrationBuilder.CreateIndex(
                name: "IX_AssessmentAttempt_StudentUserId_SubmittedAtUtc",
                table: "AssessmentAttempts",
                columns: new[] { "StudentUserId", "SubmittedAtUtc" },
                descending: new[] { false, true });

            // ExamAttempt indexes
            migrationBuilder.CreateIndex(
                name: "IX_ExamAttempt_StudentUserId_SubmittedAtUtc",
                table: "ExamAttempts",
                columns: new[] { "StudentUserId", "SubmittedAtUtc" },
                descending: new[] { false, true });

            // AssignmentSubmission indexes
            migrationBuilder.CreateIndex(
                name: "IX_AssignmentSubmission_StudentUserId_SubmittedAtUtc",
                table: "AssignmentSubmissions",
                columns: new[] { "StudentUserId", "SubmittedAtUtc" },
                descending: new[] { false, true });

            // LiveClassAttendee indexes
            migrationBuilder.CreateIndex(
                name: "IX_LiveClassAttendee_StudentUserId_JoinedAtUtc",
                table: "LiveClassAttendees",
                columns: new[] { "StudentUserId", "JoinedAtUtc" },
                descending: new[] { false, true });

            // InAppNotification indexes (enhance existing)
            migrationBuilder.CreateIndex(
                name: "IX_InAppNotifications_RecipientUserId_ReadAtUtc_CreatedAtUtc",
                table: "InAppNotifications",
                columns: new[] { "RecipientUserId", "ReadAtUtc", "CreatedAtUtc" },
                descending: new[] { false, true, true });

            // CourseAssignment - upcoming due dates
            migrationBuilder.CreateIndex(
                name: "IX_CourseAssignment_CourseId_DueAtUtc",
                table: "CourseAssignments",
                columns: new[] { "CourseId", "DueAtUtc" },
                filter: "[DueAtUtc] IS NOT NULL");

            // Exam - upcoming availability
            migrationBuilder.CreateIndex(
                name: "IX_Exam_CourseId_AvailableFromUtc",
                table: "Exams",
                columns: new[] { "CourseId", "AvailableFromUtc" },
                filter: "[AvailableFromUtc] IS NOT NULL");

            // LiveClass - upcoming scheduled
            migrationBuilder.CreateIndex(
                name: "IX_LiveClass_CourseId_ScheduledAtUtc_Status",
                table: "LiveClasses",
                columns: new[] { "CourseId", "ScheduledAtUtc", "Status" },
                filter: "[Status] IN (0,1)"); // Scheduled=0, Live=1

            // StudySession - personal calendar
            migrationBuilder.CreateIndex(
                name: "IX_StudySession_StudentUserId_StartAtUtc",
                table: "StudySessions",
                columns: new[] { "StudentUserId", "StartAtUtc" });

            // Enrollment - active/pending for dashboard
            migrationBuilder.CreateIndex(
                name: "IX_Enrollment_StudentUserId_Status",
                table: "Enrollments",
                columns: new[] { "StudentUserId", "Status" },
                filter: "[Status] IN (6,7)"); // Pending=6, Active=7

            // StudentCourseGrade - released grades
            migrationBuilder.CreateIndex(
                name: "IX_StudentCourseGrade_StudentUserId_ReleaseStatus",
                table: "StudentCourseGrades",
                columns: new[] { "StudentUserId", "ReleaseStatus" },
                filter: "[ReleaseStatus] = 2"); // Released=2

            // QuizAttempt - recent attempts
            migrationBuilder.CreateIndex(
                name: "IX_QuizAttempt_StudentUserId_SubmittedAtUtc",
                table: "QuizAttempts",
                columns: new[] { "StudentUserId", "SubmittedAtUtc" },
                descending: new[] { false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_LessonProgress_StudentUserId_LastAccessedAtUtc", table: "LessonProgress");
            migrationBuilder.DropIndex(name: "IX_LessonProgress_StudentUserId_CompletedAtUtc", table: "LessonProgress");
            migrationBuilder.DropIndex(name: "IX_LessonCompletion_StudentUserId_CompletedAtUtc", table: "LessonCompletions");
            migrationBuilder.DropIndex(name: "IX_AssessmentAttempt_StudentUserId_SubmittedAtUtc", table: "AssessmentAttempts");
            migrationBuilder.DropIndex(name: "IX_ExamAttempt_StudentUserId_SubmittedAtUtc", table: "ExamAttempts");
            migrationBuilder.DropIndex(name: "IX_AssignmentSubmission_StudentUserId_SubmittedAtUtc", table: "AssignmentSubmissions");
            migrationBuilder.DropIndex(name: "IX_LiveClassAttendee_StudentUserId_JoinedAtUtc", table: "LiveClassAttendees");
            migrationBuilder.DropIndex(name: "IX_InAppNotifications_RecipientUserId_ReadAtUtc_CreatedAtUtc", table: "InAppNotifications");
            migrationBuilder.DropIndex(name: "IX_CourseAssignment_CourseId_DueAtUtc", table: "CourseAssignments");
            migrationBuilder.DropIndex(name: "IX_Exam_CourseId_AvailableFromUtc", table: "Exams");
            migrationBuilder.DropIndex(name: "IX_LiveClass_CourseId_ScheduledAtUtc_Status", table: "LiveClasses");
            migrationBuilder.DropIndex(name: "IX_StudySession_StudentUserId_StartAtUtc", table: "StudySessions");
            migrationBuilder.DropIndex(name: "IX_Enrollment_StudentUserId_Status", table: "Enrollments");
            migrationBuilder.DropIndex(name: "IX_StudentCourseGrade_StudentUserId_ReleaseStatus", table: "StudentCourseGrades");
            migrationBuilder.DropIndex(name: "IX_QuizAttempt_StudentUserId_SubmittedAtUtc", table: "QuizAttempts");
        }
    }
}