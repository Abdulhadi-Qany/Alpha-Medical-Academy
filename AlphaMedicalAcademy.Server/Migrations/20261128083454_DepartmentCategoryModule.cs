using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class DepartmentCategoryModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                table: "Departments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                table: "Departments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentHeadId",
                table: "Departments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "Departments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Departments",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OfficeLocation",
                table: "Departments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CategoryImageUrl",
                table: "CourseCategories",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "CourseCategories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "MetaDescription",
                table: "CourseCategories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaKeywords",
                table: "CourseCategories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetaTitle",
                table: "CourseCategories",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentCategoryId",
                table: "CourseCategories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "CourseAcademicPrograms",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "CourseAcademicPrograms",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DurationYears",
                table: "CourseAcademicPrograms",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ProgramImageUrl",
                table: "CourseAcademicPrograms",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalCredits",
                table: "CourseAcademicPrograms",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "DepartmentId",
                table: "AspNetUsers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Departments_DepartmentHeadId",
                table: "Departments",
                column: "DepartmentHeadId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseCategories_ParentCategoryId",
                table: "CourseCategories",
                column: "ParentCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseAcademicPrograms_DepartmentId_Slug",
                table: "CourseAcademicPrograms",
                columns: new[] { "DepartmentId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_DepartmentId",
                table: "AspNetUsers",
                column: "DepartmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Departments_DepartmentId",
                table: "AspNetUsers",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CourseAcademicPrograms_Departments_DepartmentId",
                table: "CourseAcademicPrograms",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseCategories_CourseCategories_ParentCategoryId",
                table: "CourseCategories",
                column: "ParentCategoryId",
                principalTable: "CourseCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Departments_AspNetUsers_DepartmentHeadId",
                table: "Departments",
                column: "DepartmentHeadId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Departments_DepartmentId",
                table: "AspNetUsers");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseAcademicPrograms_Departments_DepartmentId",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseCategories_CourseCategories_ParentCategoryId",
                table: "CourseCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_Departments_AspNetUsers_DepartmentHeadId",
                table: "Departments");

            migrationBuilder.DropIndex(
                name: "IX_Departments_DepartmentHeadId",
                table: "Departments");

            migrationBuilder.DropIndex(
                name: "IX_CourseCategories_ParentCategoryId",
                table: "CourseCategories");

            migrationBuilder.DropIndex(
                name: "IX_CourseAcademicPrograms_DepartmentId_Slug",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_DepartmentId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ContactEmail",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "DepartmentHeadId",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "DisplayOrder",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "OfficeLocation",
                table: "Departments");

            migrationBuilder.DropColumn(
                name: "CategoryImageUrl",
                table: "CourseCategories");

            migrationBuilder.DropColumn(
                name: "DisplayOrder",
                table: "CourseCategories");

            migrationBuilder.DropColumn(
                name: "MetaDescription",
                table: "CourseCategories");

            migrationBuilder.DropColumn(
                name: "MetaKeywords",
                table: "CourseCategories");

            migrationBuilder.DropColumn(
                name: "MetaTitle",
                table: "CourseCategories");

            migrationBuilder.DropColumn(
                name: "ParentCategoryId",
                table: "CourseCategories");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "DisplayOrder",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "DurationYears",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "ProgramImageUrl",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "TotalCredits",
                table: "CourseAcademicPrograms");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "AspNetUsers");
        }
    }
}
