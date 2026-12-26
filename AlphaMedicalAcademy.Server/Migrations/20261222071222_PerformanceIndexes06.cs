using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class PerformanceIndexes06 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransactions_Status_CreatedAtUtc",
                table: "PaymentTransactions",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InAppNotifications_RecipientUserId_IsArchived_CreatedAtUtc",
                table: "InAppNotifications",
                columns: new[] { "RecipientUserId", "IsArchived", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseId_Status_StudentUserId",
                table: "Enrollments",
                columns: new[] { "CourseId", "Status", "StudentUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_Status_PublishedAtUtc_Id",
                table: "Courses",
                columns: new[] { "Status", "PublishedAtUtc", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentTransactions_Status_CreatedAtUtc",
                table: "PaymentTransactions");

            migrationBuilder.DropIndex(
                name: "IX_InAppNotifications_RecipientUserId_IsArchived_CreatedAtUtc",
                table: "InAppNotifications");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_CourseId_Status_StudentUserId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Courses_Status_PublishedAtUtc_Id",
                table: "Courses");
        }
    }
}
