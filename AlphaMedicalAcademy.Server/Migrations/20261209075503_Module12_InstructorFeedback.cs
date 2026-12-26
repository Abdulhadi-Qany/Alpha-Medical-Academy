using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module12_InstructorFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAnonymous",
                table: "CourseReviews",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "CourseReviews",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "CourseEvaluationSurveys",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedByInstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsAnonymous = table.Column<bool>(type: "bit", nullable: false),
                    OpensAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ClosesAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseEvaluationSurveys", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseEvaluationSurveys_AspNetUsers_CreatedByInstructorUserId",
                        column: x => x.CreatedByInstructorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseEvaluationSurveys_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseReviewResponses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    Visibility = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseReviewResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseReviewResponses_AspNetUsers_InstructorUserId",
                        column: x => x.InstructorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseReviewResponses_CourseReviews_ReviewId",
                        column: x => x.ReviewId,
                        principalTable: "CourseReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackAttentionRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FeedbackType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    FeedbackReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AssignedToUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EscalationReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResolutionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EscalatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AssignedToId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackAttentionRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedbackAttentionRecords_AspNetUsers_AssignedToId",
                        column: x => x.AssignedToId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FeedbackAttentionRecords_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackAuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntityType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PreviousState = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    NewState = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackAuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedbackAuditLogs_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedbackCategories_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    WrittenFeedbackEnabled = table.Column<bool>(type: "bit", nullable: false),
                    InstructorResponsesEnabled = table.Column<bool>(type: "bit", nullable: false),
                    SurveysEnabled = table.Column<bool>(type: "bit", nullable: false),
                    EditingPeriodDays = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedbackSettings_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseEvaluationQuestions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SurveyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionText = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    QuestionType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    ConfigurationJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseEvaluationQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseEvaluationQuestions_CourseEvaluationSurveys_SurveyId",
                        column: x => x.SurveyId,
                        principalTable: "CourseEvaluationSurveys",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseEvaluationResponses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SurveyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsComplete = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseEvaluationResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseEvaluationResponses_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseEvaluationResponses_CourseEvaluationSurveys_SurveyId",
                        column: x => x.SurveyId,
                        principalTable: "CourseEvaluationSurveys",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseImprovementActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelatedFeedbackId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AssignedToUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DueAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ResolutionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AssignedToId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseImprovementActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseImprovementActions_AspNetUsers_AssignedToId",
                        column: x => x.AssignedToId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseImprovementActions_AspNetUsers_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseImprovementActions_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseImprovementActions_FeedbackCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "FeedbackCategories",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseReviewCategoryAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassificationSource = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AssignedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AssignedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseReviewCategoryAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseReviewCategoryAssignments_AspNetUsers_AssignedById",
                        column: x => x.AssignedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseReviewCategoryAssignments_CourseReviews_ReviewId",
                        column: x => x.ReviewId,
                        principalTable: "CourseReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseReviewCategoryAssignments_FeedbackCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "FeedbackCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseSuggestions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    InternalNote = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseSuggestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseSuggestions_AspNetUsers_StudentId",
                        column: x => x.StudentId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseSuggestions_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseSuggestions_FeedbackCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "FeedbackCategories",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseEvaluationAnswers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ResponseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnswerValue = table.Column<string>(type: "nvarchar(max)", maxLength: 20000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseEvaluationAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseEvaluationAnswers_CourseEvaluationQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "CourseEvaluationQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseEvaluationAnswers_CourseEvaluationResponses_ResponseId",
                        column: x => x.ResponseId,
                        principalTable: "CourseEvaluationResponses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseEvaluationAnswers_QuestionId",
                table: "CourseEvaluationAnswers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseEvaluationAnswers_ResponseId_QuestionId",
                table: "CourseEvaluationAnswers",
                columns: new[] { "ResponseId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseEvaluationQuestions_SurveyId_DisplayOrder",
                table: "CourseEvaluationQuestions",
                columns: new[] { "SurveyId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseEvaluationResponses_StudentUserId",
                table: "CourseEvaluationResponses",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseEvaluationResponses_SurveyId_SubmittedAtUtc",
                table: "CourseEvaluationResponses",
                columns: new[] { "SurveyId", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseEvaluationSurveys_CourseId_Status_CreatedAtUtc",
                table: "CourseEvaluationSurveys",
                columns: new[] { "CourseId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseEvaluationSurveys_CreatedByInstructorUserId",
                table: "CourseEvaluationSurveys",
                column: "CreatedByInstructorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseImprovementActions_AssignedToId",
                table: "CourseImprovementActions",
                column: "AssignedToId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseImprovementActions_CategoryId",
                table: "CourseImprovementActions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseImprovementActions_CourseId_Status_DueAtUtc",
                table: "CourseImprovementActions",
                columns: new[] { "CourseId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseImprovementActions_CreatedById",
                table: "CourseImprovementActions",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewCategoryAssignments_AssignedById",
                table: "CourseReviewCategoryAssignments",
                column: "AssignedById");

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewCategoryAssignments_CategoryId",
                table: "CourseReviewCategoryAssignments",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewCategoryAssignments_ReviewId_CategoryId",
                table: "CourseReviewCategoryAssignments",
                columns: new[] { "ReviewId", "CategoryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewResponses_InstructorUserId",
                table: "CourseReviewResponses",
                column: "InstructorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseReviewResponses_ReviewId_CreatedAtUtc",
                table: "CourseReviewResponses",
                columns: new[] { "ReviewId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSuggestions_CategoryId",
                table: "CourseSuggestions",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSuggestions_CourseId_Status_CreatedAtUtc",
                table: "CourseSuggestions",
                columns: new[] { "CourseId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSuggestions_StudentId",
                table: "CourseSuggestions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackAttentionRecords_AssignedToId",
                table: "FeedbackAttentionRecords",
                column: "AssignedToId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackAttentionRecords_CourseId_Status_CreatedAtUtc",
                table: "FeedbackAttentionRecords",
                columns: new[] { "CourseId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackAuditLogs_ActorId",
                table: "FeedbackAuditLogs",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackAuditLogs_EntityType_EntityId_CreatedAtUtc",
                table: "FeedbackAuditLogs",
                columns: new[] { "EntityType", "EntityId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackCategories_CourseId_Name",
                table: "FeedbackCategories",
                columns: new[] { "CourseId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackSettings_CourseId",
                table: "FeedbackSettings",
                column: "CourseId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseEvaluationAnswers");

            migrationBuilder.DropTable(
                name: "CourseImprovementActions");

            migrationBuilder.DropTable(
                name: "CourseReviewCategoryAssignments");

            migrationBuilder.DropTable(
                name: "CourseReviewResponses");

            migrationBuilder.DropTable(
                name: "CourseSuggestions");

            migrationBuilder.DropTable(
                name: "FeedbackAttentionRecords");

            migrationBuilder.DropTable(
                name: "FeedbackAuditLogs");

            migrationBuilder.DropTable(
                name: "FeedbackSettings");

            migrationBuilder.DropTable(
                name: "CourseEvaluationQuestions");

            migrationBuilder.DropTable(
                name: "CourseEvaluationResponses");

            migrationBuilder.DropTable(
                name: "FeedbackCategories");

            migrationBuilder.DropTable(
                name: "CourseEvaluationSurveys");

            migrationBuilder.DropColumn(
                name: "IsAnonymous",
                table: "CourseReviews");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "CourseReviews");
        }
    }
}
