using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    public partial class Module02_InstructorApplicationFoundation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "InstructorApplications",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(24)",
                oldMaxLength: 24);

            migrationBuilder.AddColumn<string>(
                name: "ApplicationReference",
                table: "InstructorApplications",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");
            migrationBuilder.AddColumn<string>(
                name: "DraftDataJson",
                table: "InstructorApplications",
                type: "nvarchar(max)",
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "ReviewStage",
                table: "InstructorApplications",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
            migrationBuilder.AddColumn<Guid>(
                name: "AssignedReviewerUserId",
                table: "InstructorApplications",
                type: "uniqueidentifier",
                nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "SubmittedAtUtc",
                table: "InstructorApplications",
                type: "datetimeoffset",
                nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ResubmittedAtUtc",
                table: "InstructorApplications",
                type: "datetimeoffset",
                nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "WithdrawnAtUtc",
                table: "InstructorApplications",
                type: "datetimeoffset",
                nullable: true);
            migrationBuilder.AddColumn<int>(
                name: "RevisionNumber",
                table: "InstructorApplications",
                type: "int",
                nullable: false,
                defaultValue: 1);
            migrationBuilder.AddColumn<string>(
                name: "ConcurrencyStamp",
                table: "InstructorApplications",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE InstructorApplications
SET ApplicationReference = 'IMA-' + LEFT(CONVERT(varchar(36), Id), 8)
WHERE ApplicationReference IS NULL OR ApplicationReference = '';
UPDATE InstructorApplications SET RevisionNumber = 1 WHERE RevisionNumber = 0;");

            migrationBuilder.CreateTable(
                name: "InstructorApplicationDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    ApplicationId = table.Column<Guid>(nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FileSizeBytes = table.Column<long>(nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReviewComments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReviewedByUserId = table.Column<Guid>(nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(nullable: true),
                    UploadedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                    ReplacedAtUtc = table.Column<DateTimeOffset>(nullable: true),
                    ReplacedByDocumentId = table.Column<Guid>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorApplicationDocuments", x => x.Id);
                    table.ForeignKey("FK_InstructorApplicationDocuments_InstructorApplications", x => x.ApplicationId,
                        "InstructorApplications", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_InstructorApplicationDocuments_AspNetUsers", x => x.ReviewedByUserId,
                        "AspNetUsers", "Id", onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "InstructorApplicationReviewActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    ApplicationId = table.Column<Guid>(nullable: false),
                    ActorUserId = table.Column<Guid>(nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Target = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RequestedChangesJson = table.Column<string>(nullable: true),
                    VisibleToApplicant = table.Column<bool>(nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorApplicationReviewActions", x => x.Id);
                    table.ForeignKey("FK_InstructorApplicationReviewActions_InstructorApplications", x => x.ApplicationId,
                        "InstructorApplications", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_InstructorApplicationReviewActions_AspNetUsers", x => x.ActorUserId,
                        "AspNetUsers", "Id", onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InstructorApplicationRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    ApplicationId = table.Column<Guid>(nullable: false),
                    RevisionNumber = table.Column<int>(nullable: false),
                    SnapshotJson = table.Column<string>(nullable: false),
                    CreatedByUserId = table.Column<Guid>(nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorApplicationRevisions", x => x.Id);
                    table.ForeignKey("FK_InstructorApplicationRevisions_InstructorApplications", x => x.ApplicationId,
                        "InstructorApplications", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_InstructorApplicationRevisions_AspNetUsers", x => x.CreatedByUserId,
                        "AspNetUsers", "Id", onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationConsentRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    ApplicationId = table.Column<Guid>(nullable: false),
                    PolicyType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PolicyVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Accepted = table.Column<bool>(nullable: false),
                    AcceptedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationConsentRecords", x => x.Id);
                    table.ForeignKey("FK_ApplicationConsentRecords_InstructorApplications", x => x.ApplicationId,
                        "InstructorApplications", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorApplicationCredentials",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    ApplicationId = table.Column<Guid>(nullable: false),
                    DocumentId = table.Column<Guid>(nullable: true),
                    CredentialType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IssuingOrganization = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LicenseNumber = table.Column<string>(nullable: true),
                    Jurisdiction = table.Column<string>(nullable: true),
                    IssueDateUtc = table.Column<DateTimeOffset>(nullable: true),
                    ExpirationDateUtc = table.Column<DateTimeOffset>(nullable: true),
                    VerificationReference = table.Column<string>(nullable: true),
                    VerificationMethod = table.Column<string>(nullable: true),
                    VerificationEvidence = table.Column<string>(nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReviewedByUserId = table.Column<Guid>(nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(nullable: true),
                    Explanation = table.Column<string>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorApplicationCredentials", x => x.Id);
                    table.ForeignKey("FK_InstructorApplicationCredentials_InstructorApplications", x => x.ApplicationId,
                        "InstructorApplications", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_InstructorApplicationCredentials_Documents", x => x.DocumentId,
                        "InstructorApplicationDocuments", "Id", onDelete: ReferentialAction.NoAction);
                    table.ForeignKey("FK_InstructorApplicationCredentials_AspNetUsers", x => x.ReviewedByUserId,
                        "AspNetUsers", "Id", onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "InstructorOnboardings",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    ApplicationId = table.Column<Guid>(nullable: false),
                    IsCompleted = table.Column<bool>(nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorOnboardings", x => x.Id);
                    table.ForeignKey("FK_InstructorOnboardings_InstructorProfiles", x => x.InstructorProfileId,
                        "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_InstructorOnboardings_InstructorApplications", x => x.ApplicationId,
                        "InstructorApplications", "Id", onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InstructorOnboardingTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    OnboardingId = table.Column<Guid>(nullable: false),
                    TaskKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsRequired = table.Column<bool>(nullable: false),
                    IsCompleted = table.Column<bool>(nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(nullable: true),
                    SortOrder = table.Column<int>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorOnboardingTasks", x => x.Id);
                    table.ForeignKey("FK_InstructorOnboardingTasks_InstructorOnboardings", x => x.OnboardingId,
                        "InstructorOnboardings", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_InstructorApplications_AssignedReviewerUserId", "InstructorApplications", "AssignedReviewerUserId");
            migrationBuilder.CreateIndex("IX_InstructorApplications_ApplicationReference", "InstructorApplications", "ApplicationReference", unique: true);
            migrationBuilder.CreateIndex("IX_InstructorApplicationDocuments_ApplicationId_Status", "InstructorApplicationDocuments", new[] { "ApplicationId", "Status" });
            migrationBuilder.CreateIndex("IX_InstructorApplicationCredentials_ApplicationId_Status", "InstructorApplicationCredentials", new[] { "ApplicationId", "Status" });
            migrationBuilder.CreateIndex("IX_InstructorApplicationReviewActions_ApplicationId_CreatedAtUtc", "InstructorApplicationReviewActions", new[] { "ApplicationId", "CreatedAtUtc" });
            migrationBuilder.CreateIndex("IX_InstructorApplicationRevisions_ApplicationId_RevisionNumber", "InstructorApplicationRevisions", new[] { "ApplicationId", "RevisionNumber" }, unique: true);
            migrationBuilder.CreateIndex("IX_InstructorOnboardings_InstructorProfileId", "InstructorOnboardings", "InstructorProfileId", unique: true);
            migrationBuilder.CreateIndex("IX_InstructorOnboardingTasks_OnboardingId_TaskKey", "InstructorOnboardingTasks", new[] { "OnboardingId", "TaskKey" }, unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_InstructorApplications_AspNetUsers_AssignedReviewerUserId",
                table: "InstructorApplications",
                column: "AssignedReviewerUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey("FK_InstructorApplications_AspNetUsers_AssignedReviewerUserId", "InstructorApplications");
            migrationBuilder.DropTable("InstructorOnboardingTasks");
            migrationBuilder.DropTable("InstructorOnboardings");
            migrationBuilder.DropTable("InstructorApplicationCredentials");
            migrationBuilder.DropTable("ApplicationConsentRecords");
            migrationBuilder.DropTable("InstructorApplicationRevisions");
            migrationBuilder.DropTable("InstructorApplicationReviewActions");
            migrationBuilder.DropTable("InstructorApplicationDocuments");
            migrationBuilder.DropIndex("IX_InstructorApplications_ApplicationReference", "InstructorApplications");
            migrationBuilder.DropIndex("IX_InstructorApplications_AssignedReviewerUserId", "InstructorApplications");
            migrationBuilder.DropColumn("ConcurrencyStamp", "InstructorApplications");
            migrationBuilder.DropColumn("RevisionNumber", "InstructorApplications");
            migrationBuilder.DropColumn("WithdrawnAtUtc", "InstructorApplications");
            migrationBuilder.DropColumn("ResubmittedAtUtc", "InstructorApplications");
            migrationBuilder.DropColumn("SubmittedAtUtc", "InstructorApplications");
            migrationBuilder.DropColumn("AssignedReviewerUserId", "InstructorApplications");
            migrationBuilder.DropColumn("ReviewStage", "InstructorApplications");
            migrationBuilder.DropColumn("DraftDataJson", "InstructorApplications");
            migrationBuilder.DropColumn("ApplicationReference", "InstructorApplications");
            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "InstructorApplications",
                type: "nvarchar(24)",
                maxLength: 24,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40);
        }
    }
}
