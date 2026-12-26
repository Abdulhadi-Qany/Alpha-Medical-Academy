using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClinicalCases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    PatientInitials = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PatientAge = table.Column<int>(type: "int", nullable: false),
                    PatientGender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Specialty = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ChiefComplaint = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    HistoryOfPresentIllness = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    PastMedicalHistory = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Medications = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Allergies = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    FamilyHistory = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SocialHistory = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ReviewOfSystems = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    PhysicalExamination = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Assessment = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    DifferentialDiagnosis = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Plan = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    FollowUp = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Reflection = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    Tags = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewerComments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsAnonymized = table.Column<bool>(type: "bit", nullable: false),
                    AllowPeerReview = table.Column<bool>(type: "bit", nullable: false),
                    ViewCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicalCases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicalCases_AspNetUsers_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ClinicalCases_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_ClinicalCases_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "CompetencyFrameworks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Version = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetencyFrameworks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CompetencyMilestones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Domain = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TargetLevel = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    TargetDateUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AchievedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetencyMilestones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetencyMilestones_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "QuestionBankItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Question = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: true),
                    Explanation = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Difficulty = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Tags = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionBankItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionBankItems_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_QuestionBankItems_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "SpacedRepetitionSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Algorithm = table.Column<int>(type: "int", nullable: false),
                    InitialEaseFactor = table.Column<double>(type: "float", nullable: false),
                    MinIntervalDays = table.Column<int>(type: "int", nullable: false),
                    MaxIntervalDays = table.Column<int>(type: "int", nullable: false),
                    EasyBonus = table.Column<double>(type: "float", nullable: false),
                    HardPenalty = table.Column<double>(type: "float", nullable: false),
                    NewCardsPerDay = table.Column<int>(type: "int", nullable: false),
                    MaxReviewsPerDay = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpacedRepetitionSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpacedRepetitionSettings_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudyGroups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CourseId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    MaxMembers = table.Column<int>(type: "int", nullable: false),
                    IsPrivate = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyGroups", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyGroups_AspNetUsers_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudyPlans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    StartDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TargetMinutesPerWeek = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyPlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyPlans_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudySessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StartAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudySessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudySessions_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudySessions_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ClinicalCaseAttachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClinicalCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StoragePath = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UploadedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicalCaseAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicalCaseAttachments_ClinicalCases_ClinicalCaseId",
                        column: x => x.ClinicalCaseId,
                        principalTable: "ClinicalCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "ClinicalCaseComments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClinicalCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                    IsInstructorFeedback = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicalCaseComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicalCaseComments_AspNetUsers_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_ClinicalCaseComments_ClinicalCases_ClinicalCaseId",
                        column: x => x.ClinicalCaseId,
                        principalTable: "ClinicalCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "Competencies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FrameworkId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentCompetencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Domain = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    MinAssessmentsRequired = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Competencies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Competencies_Competencies_ParentCompetencyId",
                        column: x => x.ParentCompetencyId,
                        principalTable: "Competencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Competencies_CompetencyFrameworks_FrameworkId",
                        column: x => x.FrameworkId,
                        principalTable: "CompetencyFrameworks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "QuestionReviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuestionBankItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quality = table.Column<int>(type: "int", nullable: false),
                    IntervalDays = table.Column<int>(type: "int", nullable: false),
                    EaseFactor = table.Column<double>(type: "float", nullable: false),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    NextReviewAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RepetitionCount = table.Column<int>(type: "int", nullable: false),
                    Lapses = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestionReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestionReviews_QuestionBankItems_QuestionBankItemId",
                        column: x => x.QuestionBankItemId,
                        principalTable: "QuestionBankItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudyGroupEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    StartsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsVirtual = table.Column<bool>(type: "bit", nullable: false),
                    MeetingUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyGroupEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyGroupEvents_AspNetUsers_CreatorUserId",
                        column: x => x.CreatorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudyGroupEvents_StudyGroups_StudyGroupId",
                        column: x => x.StudyGroupId,
                        principalTable: "StudyGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudyGroupMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    JoinedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyGroupMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyGroupMembers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudyGroupMembers_StudyGroups_StudyGroupId",
                        column: x => x.StudyGroupId,
                        principalTable: "StudyGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudyGroupPosts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    ParentPostId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyGroupPosts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyGroupPosts_AspNetUsers_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudyGroupPosts_StudyGroupPosts_ParentPostId",
                        column: x => x.ParentPostId,
                        principalTable: "StudyGroupPosts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudyGroupPosts_StudyGroups_StudyGroupId",
                        column: x => x.StudyGroupId,
                        principalTable: "StudyGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "CompetencyAssessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompetencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ExpectedLevel = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Weight = table.Column<int>(type: "int", nullable: false),
                    IsFormative = table.Column<bool>(type: "bit", nullable: false),
                    AvailableFromUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AvailableToUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetencyAssessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetencyAssessments_Competencies_CompetencyId",
                        column: x => x.CompetencyId,
                        principalTable: "Competencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudentCompetencyProgress",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompetencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrentLevel = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    OverallScore = table.Column<double>(type: "float", nullable: false),
                    AssessmentsCompleted = table.Column<int>(type: "int", nullable: false),
                    AssessmentsRequired = table.Column<int>(type: "int", nullable: false),
                    LastAssessedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AchievedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentCompetencyProgress", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentCompetencyProgress_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudentCompetencyProgress_Competencies_CompetencyId",
                        column: x => x.CompetencyId,
                        principalTable: "Competencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudyGroupEventAttendees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyGroupEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RespondedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsAttending = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyGroupEventAttendees", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyGroupEventAttendees_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudyGroupEventAttendees_StudyGroupEvents_StudyGroupEventId",
                        column: x => x.StudyGroupEventId,
                        principalTable: "StudyGroupEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "StudentCompetencyAssessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompetencyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssessedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssessedLevel = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Score = table.Column<double>(type: "float", nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Evidence = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AssessedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StudentCompetencyProgressId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentCompetencyAssessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentCompetencyAssessments_AspNetUsers_AssessedByUserId",
                        column: x => x.AssessedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentCompetencyAssessments_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudentCompetencyAssessments_Competencies_CompetencyId",
                        column: x => x.CompetencyId,
                        principalTable: "Competencies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudentCompetencyAssessments_CompetencyAssessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "CompetencyAssessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_StudentCompetencyAssessments_StudentCompetencyProgress_StudentCompetencyProgressId",
                        column: x => x.StudentCompetencyProgressId,
                        principalTable: "StudentCompetencyProgress",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCaseAttachments_ClinicalCaseId",
                table: "ClinicalCaseAttachments",
                column: "ClinicalCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCaseComments_AuthorUserId",
                table: "ClinicalCaseComments",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCaseComments_ClinicalCaseId",
                table: "ClinicalCaseComments",
                column: "ClinicalCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCaseComments_CreatedAtUtc",
                table: "ClinicalCaseComments",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCases_CourseId",
                table: "ClinicalCases",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCases_CreatedAtUtc",
                table: "ClinicalCases",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCases_ReviewedByUserId",
                table: "ClinicalCases",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCases_Specialty",
                table: "ClinicalCases",
                column: "Specialty");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCases_Status",
                table: "ClinicalCases",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicalCases_StudentUserId",
                table: "ClinicalCases",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Competencies_Code",
                table: "Competencies",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Competencies_Domain",
                table: "Competencies",
                column: "Domain");

            migrationBuilder.CreateIndex(
                name: "IX_Competencies_FrameworkId",
                table: "Competencies",
                column: "FrameworkId");

            migrationBuilder.CreateIndex(
                name: "IX_Competencies_ParentCompetencyId",
                table: "Competencies",
                column: "ParentCompetencyId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyAssessments_CompetencyId",
                table: "CompetencyAssessments",
                column: "CompetencyId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyFrameworks_IsActive",
                table: "CompetencyFrameworks",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyMilestones_Domain",
                table: "CompetencyMilestones",
                column: "Domain");

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyMilestones_StudentUserId",
                table: "CompetencyMilestones",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionBankItems_CourseId",
                table: "QuestionBankItems",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionBankItems_StudentUserId",
                table: "QuestionBankItems",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionBankItems_StudentUserId_CourseId",
                table: "QuestionBankItems",
                columns: new[] { "StudentUserId", "CourseId" });

            migrationBuilder.CreateIndex(
                name: "IX_QuestionReviews_NextReviewAtUtc",
                table: "QuestionReviews",
                column: "NextReviewAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionReviews_QuestionBankItemId",
                table: "QuestionReviews",
                column: "QuestionBankItemId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestionReviews_QuestionBankItemId_ReviewedAtUtc",
                table: "QuestionReviews",
                columns: new[] { "QuestionBankItemId", "ReviewedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SpacedRepetitionSettings_StudentUserId",
                table: "SpacedRepetitionSettings",
                column: "StudentUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentCompetencyAssessments_AssessedByUserId",
                table: "StudentCompetencyAssessments",
                column: "AssessedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCompetencyAssessments_AssessmentId",
                table: "StudentCompetencyAssessments",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCompetencyAssessments_CompetencyId",
                table: "StudentCompetencyAssessments",
                column: "CompetencyId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCompetencyAssessments_StudentCompetencyProgressId",
                table: "StudentCompetencyAssessments",
                column: "StudentCompetencyProgressId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCompetencyAssessments_StudentUserId",
                table: "StudentCompetencyAssessments",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCompetencyProgress_CompetencyId",
                table: "StudentCompetencyProgress",
                column: "CompetencyId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCompetencyProgress_StudentUserId",
                table: "StudentCompetencyProgress",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentCompetencyProgress_StudentUserId_CompetencyId",
                table: "StudentCompetencyProgress",
                columns: new[] { "StudentUserId", "CompetencyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupEventAttendees_StudyGroupEventId",
                table: "StudyGroupEventAttendees",
                column: "StudyGroupEventId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupEventAttendees_StudyGroupEventId_UserId",
                table: "StudyGroupEventAttendees",
                columns: new[] { "StudyGroupEventId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupEventAttendees_UserId",
                table: "StudyGroupEventAttendees",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupEvents_CreatorUserId",
                table: "StudyGroupEvents",
                column: "CreatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupEvents_StartsAtUtc",
                table: "StudyGroupEvents",
                column: "StartsAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupEvents_StudyGroupId",
                table: "StudyGroupEvents",
                column: "StudyGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupMembers_StudyGroupId",
                table: "StudyGroupMembers",
                column: "StudyGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupMembers_StudyGroupId_UserId",
                table: "StudyGroupMembers",
                columns: new[] { "StudyGroupId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupMembers_UserId",
                table: "StudyGroupMembers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupPosts_AuthorUserId",
                table: "StudyGroupPosts",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupPosts_ParentPostId",
                table: "StudyGroupPosts",
                column: "ParentPostId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroupPosts_StudyGroupId",
                table: "StudyGroupPosts",
                column: "StudyGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroups_OwnerUserId",
                table: "StudyGroups",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroups_Status",
                table: "StudyGroups",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_StudyGroups_Subject",
                table: "StudyGroups",
                column: "Subject");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlans_StudentUserId",
                table: "StudyPlans",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyPlans_StudentUserId_StartDate_EndDate",
                table: "StudyPlans",
                columns: new[] { "StudentUserId", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_CourseId",
                table: "StudySessions",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_StartAtUtc",
                table: "StudySessions",
                column: "StartAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_StudentUserId",
                table: "StudySessions",
                column: "StudentUserId");

            migrationBuilder.CreateIndex(
                name: "IX_StudySessions_StudentUserId_StartAtUtc",
                table: "StudySessions",
                columns: new[] { "StudentUserId", "StartAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClinicalCaseAttachments");

            migrationBuilder.DropTable(
                name: "ClinicalCaseComments");

            migrationBuilder.DropTable(
                name: "CompetencyMilestones");

            migrationBuilder.DropTable(
                name: "QuestionReviews");

            migrationBuilder.DropTable(
                name: "SpacedRepetitionSettings");

            migrationBuilder.DropTable(
                name: "StudentCompetencyAssessments");

            migrationBuilder.DropTable(
                name: "StudyGroupEventAttendees");

            migrationBuilder.DropTable(
                name: "StudyGroupMembers");

            migrationBuilder.DropTable(
                name: "StudyGroupPosts");

            migrationBuilder.DropTable(
                name: "StudyPlans");

            migrationBuilder.DropTable(
                name: "StudySessions");

            migrationBuilder.DropTable(
                name: "ClinicalCases");

            migrationBuilder.DropTable(
                name: "QuestionBankItems");

            migrationBuilder.DropTable(
                name: "CompetencyAssessments");

            migrationBuilder.DropTable(
                name: "StudentCompetencyProgress");

            migrationBuilder.DropTable(
                name: "StudyGroupEvents");

            migrationBuilder.DropTable(
                name: "Competencies");

            migrationBuilder.DropTable(
                name: "StudyGroups");

            migrationBuilder.DropTable(
                name: "CompetencyFrameworks");
        }
    }
}
