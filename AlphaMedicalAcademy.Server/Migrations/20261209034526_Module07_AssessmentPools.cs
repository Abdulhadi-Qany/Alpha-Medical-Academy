using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module07_AssessmentPools : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Quizzes",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "AssessmentQuestionPools",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SelectCount = table.Column<int>(type: "int", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentQuestionPools", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssessmentQuestionPoolItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PoolId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionBankQuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MarksOverride = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssessmentQuestionPoolItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssessmentQuestionPoolItems_AssessmentQuestionPools_PoolId",
                        column: x => x.PoolId,
                        principalTable: "AssessmentQuestionPools",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AssessmentQuestionPoolItems_QuestionBankQuestions_QuestionBankQuestionId",
                        column: x => x.QuestionBankQuestionId,
                        principalTable: "QuestionBankQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentQuestionPoolItems_PoolId_QuestionBankQuestionId",
                table: "AssessmentQuestionPoolItems",
                columns: new[] { "PoolId", "QuestionBankQuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentQuestionPoolItems_QuestionBankQuestionId",
                table: "AssessmentQuestionPoolItems",
                column: "QuestionBankQuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_AssessmentQuestionPools_Kind_AssessmentId_Position",
                table: "AssessmentQuestionPools",
                columns: new[] { "Kind", "AssessmentId", "Position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssessmentQuestionPoolItems");

            migrationBuilder.DropTable(
                name: "AssessmentQuestionPools");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Quizzes");
        }
    }
}
