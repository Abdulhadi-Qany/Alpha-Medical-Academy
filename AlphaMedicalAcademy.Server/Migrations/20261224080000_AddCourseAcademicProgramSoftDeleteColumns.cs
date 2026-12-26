using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using AlphaMedicalAcademy.Server.Data;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261224080000_AddCourseAcademicProgramSoftDeleteColumns")]
    public partial class AddCourseAcademicProgramSoftDeleteColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAtUtc",
                table: "CourseAcademicPrograms",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "CourseAcademicPrograms",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletedAtUtc",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "CourseAcademicPrograms");
        }
    }
}
