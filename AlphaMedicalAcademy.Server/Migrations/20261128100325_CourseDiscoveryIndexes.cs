using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class CourseDiscoveryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Courses_Status_DiscountPrice",
                table: "Courses",
                columns: new[] { "Status", "DiscountPrice" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_Status_DurationMinutes",
                table: "Courses",
                columns: new[] { "Status", "DurationMinutes" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_Status_InstructorUserId",
                table: "Courses",
                columns: new[] { "Status", "InstructorUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviews_CourseId_Rating",
                table: "CourseReviews",
                columns: new[] { "CourseId", "Rating" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Courses_Status_DiscountPrice",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_Status_DurationMinutes",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_Status_InstructorUserId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_CourseReviews_CourseId_Rating",
                table: "CourseReviews");
        }
    }
}
