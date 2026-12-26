using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddLocalizationColumnsToCourseAcademicPrograms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NameFa",
                table: "CourseAcademicPrograms",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NamePs",
                table: "CourseAcademicPrograms",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DescriptionFa",
                table: "CourseAcademicPrograms",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DescriptionPs",
                table: "CourseAcademicPrograms",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NameFa",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "NamePs",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "DescriptionFa",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "DescriptionPs",
                table: "CourseAcademicPrograms");
        }
    }
}