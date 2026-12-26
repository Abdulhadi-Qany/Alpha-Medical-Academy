using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using AlphaMedicalAcademy.Server.Data;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261224090000_AddCourseSubcategoryDisplayOrder")]
    public partial class AddCourseSubcategoryDisplayOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "CourseSubcategories",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisplayOrder",
                table: "CourseSubcategories");
        }
    }
}
