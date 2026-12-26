using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module18_InstructorProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CanonicalUrl",
                table: "InstructorProfiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "InstructorProfiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CoverImageUrl",
                table: "InstructorProfiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaDescription",
                table: "InstructorProfiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaTitle",
                table: "InstructorProfiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OpenGraphImageUrl",
                table: "InstructorProfiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreferredName",
                table: "InstructorProfiles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PublicVisibilityJson",
                table: "InstructorProfiles",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CanonicalUrl",
                table: "InstructorProfiles");

            migrationBuilder.DropColumn(
                name: "City",
                table: "InstructorProfiles");

            migrationBuilder.DropColumn(
                name: "CoverImageUrl",
                table: "InstructorProfiles");

            migrationBuilder.DropColumn(
                name: "MetaDescription",
                table: "InstructorProfiles");

            migrationBuilder.DropColumn(
                name: "MetaTitle",
                table: "InstructorProfiles");

            migrationBuilder.DropColumn(
                name: "OpenGraphImageUrl",
                table: "InstructorProfiles");

            migrationBuilder.DropColumn(
                name: "PreferredName",
                table: "InstructorProfiles");

            migrationBuilder.DropColumn(
                name: "PublicVisibilityJson",
                table: "InstructorProfiles");
        }
    }
}
