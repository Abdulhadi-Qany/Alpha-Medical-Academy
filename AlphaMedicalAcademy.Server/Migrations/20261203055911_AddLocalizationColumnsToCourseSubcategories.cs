using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddLocalizationColumnsToCourseSubcategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NameFa",
                table: "CourseSubcategories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "NamePs",
                table: "CourseSubcategories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DescriptionFa",
                table: "CourseSubcategories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DescriptionPs",
                table: "CourseSubcategories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NameFa",
                table: "CourseSubcategories");

            migrationBuilder.DropColumn(
                name: "NamePs",
                table: "CourseSubcategories");

            migrationBuilder.DropColumn(
                name: "DescriptionFa",
                table: "CourseSubcategories");

            migrationBuilder.DropColumn(
                name: "DescriptionPs",
                table: "CourseSubcategories");
        }
    }
}
