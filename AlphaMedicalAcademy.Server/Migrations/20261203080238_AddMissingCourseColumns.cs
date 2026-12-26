using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    public partial class AddMissingCourseColumns : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BannerUrl",
                table: "Courses",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TargetAudience",
                table: "Courses",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaTitle",
                table: "Courses",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaDescription",
                table: "Courses",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Visibility",
                table: "Courses",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EnrollmentStartUtc",
                table: "Courses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EnrollmentEndUtc",
                table: "Courses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CourseStartUtc",
                table: "Courses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CourseEndUtc",
                table: "Courses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UnpublishedAtUtc",
                table: "Courses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewerComments",
                table: "Courses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Courses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAtUtc",
                table: "Courses",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Departments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAtUtc",
                table: "Departments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "CourseCategories",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAtUtc",
                table: "CourseCategories",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "CourseSubcategories",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DeletedAtUtc",
                table: "CourseSubcategories",
                type: "datetimeoffset",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "BannerUrl", table: "Courses");
            migrationBuilder.DropColumn(name: "TargetAudience", table: "Courses");
            migrationBuilder.DropColumn(name: "MetaTitle", table: "Courses");
            migrationBuilder.DropColumn(name: "MetaDescription", table: "Courses");
            migrationBuilder.DropColumn(name: "Visibility", table: "Courses");
            migrationBuilder.DropColumn(name: "EnrollmentStartUtc", table: "Courses");
            migrationBuilder.DropColumn(name: "EnrollmentEndUtc", table: "Courses");
            migrationBuilder.DropColumn(name: "CourseStartUtc", table: "Courses");
            migrationBuilder.DropColumn(name: "CourseEndUtc", table: "Courses");
            migrationBuilder.DropColumn(name: "UnpublishedAtUtc", table: "Courses");
            migrationBuilder.DropColumn(name: "ReviewerComments", table: "Courses");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "Courses");
            migrationBuilder.DropColumn(name: "DeletedAtUtc", table: "Courses");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "Departments");
            migrationBuilder.DropColumn(name: "DeletedAtUtc", table: "Departments");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "CourseCategories");
            migrationBuilder.DropColumn(name: "DeletedAtUtc", table: "CourseCategories");
            migrationBuilder.DropColumn(name: "IsDeleted", table: "CourseSubcategories");
            migrationBuilder.DropColumn(name: "DeletedAtUtc", table: "CourseSubcategories");
        }
    }
}