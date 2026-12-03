using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class UpdateSnapshotAfterModule12 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EducationalResources_EducationalResources_PreviousVersionId",
                table: "EducationalResources");

            migrationBuilder.AddForeignKey(
                name: "FK_EducationalResources_EducationalResources_PreviousVersionId",
                table: "EducationalResources",
                column: "PreviousVersionId",
                principalTable: "EducationalResources",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EducationalResources_EducationalResources_PreviousVersionId",
                table: "EducationalResources");

            migrationBuilder.AddForeignKey(
                name: "FK_EducationalResources_EducationalResources_PreviousVersionId",
                table: "EducationalResources",
                column: "PreviousVersionId",
                principalTable: "EducationalResources",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
