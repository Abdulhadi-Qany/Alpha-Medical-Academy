using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    public partial class Module03_InstructorPortfolioFoundation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>("ProfessionalTitle", "InstructorProfiles", "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>("CurrentAcademicPosition", "InstructorProfiles", "nvarchar(200)", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<string>("ProfessionalDesignation", "InstructorProfiles", "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>("PrimarySpecialization", "InstructorProfiles", "nvarchar(150)", maxLength: 150, nullable: true);
            migrationBuilder.AddColumn<string>("SecondarySpecializationsJson", "InstructorProfiles", "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>("CurrentInstitution", "InstructorProfiles", "nvarchar(200)", maxLength: 200, nullable: true);
            migrationBuilder.AddColumn<string>("ProfessionalMission", "InstructorProfiles", "nvarchar(4000)", maxLength: 4000, nullable: true);
            migrationBuilder.AddColumn<string>("CareerOverview", "InstructorProfiles", "nvarchar(4000)", maxLength: 4000, nullable: true);
            migrationBuilder.AddColumn<string>("ClinicalInterestsJson", "InstructorProfiles", "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>("AcademicInterestsJson", "InstructorProfiles", "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>("ResearchInterestsJson", "InstructorProfiles", "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<int>("YearsOfExperience", "InstructorProfiles", "int", nullable: true);
            migrationBuilder.AddColumn<string>("CountryOfPractice", "InstructorProfiles", "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>("ShortIntroduction", "InstructorProfiles", "nvarchar(1000)", maxLength: 1000, nullable: true);
            migrationBuilder.AddColumn<string>("ShortIntroductionFa", "InstructorProfiles", "nvarchar(1000)", maxLength: 1000, nullable: true);
            migrationBuilder.AddColumn<string>("ShortIntroductionPs", "InstructorProfiles", "nvarchar(1000)", maxLength: 1000, nullable: true);
            migrationBuilder.AddColumn<string>("BioFa", "InstructorProfiles", "nvarchar(4000)", maxLength: 4000, nullable: true);
            migrationBuilder.AddColumn<string>("BioPs", "InstructorProfiles", "nvarchar(4000)", maxLength: 4000, nullable: true);
            migrationBuilder.AddColumn<string>("PublicationState", "InstructorProfiles", "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "Draft");
            migrationBuilder.AddColumn<bool>("IsVerified", "InstructorProfiles", "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<string>("VerificationNotes", "InstructorProfiles", "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<Guid>("VerifiedByUserId", "InstructorProfiles", "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>("VerifiedAtUtc", "InstructorProfiles", "datetimeoffset", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>("SubmittedForReviewAtUtc", "InstructorProfiles", "datetimeoffset", nullable: true);
            migrationBuilder.AddColumn<Guid>("PreviousApprovedRevisionId", "InstructorProfiles", "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<string>("ConcurrencyStamp", "InstructorProfiles", "nvarchar(64)", maxLength: 64, nullable: true);
            migrationBuilder.AddColumn<string>("SlugRedirectFrom", "InstructorProfiles", "nvarchar(200)", maxLength: 200, nullable: true);

            migrationBuilder.CreateTable(
                name: "InstructorResearchInterests",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    Topic = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Department = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    KeywordsJson = table.Column<string>(nullable: true),
                    ResearchFocus = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CollaborationInterest = table.Column<bool>(nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsPublic = table.Column<bool>(nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorResearchInterests", x => x.Id);
                    table.ForeignKey("FK_InstructorResearchInterests_InstructorProfiles", x => x.InstructorProfileId, "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorPublications",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    PublicationType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AuthorList = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PublicationDateUtc = table.Column<DateTimeOffset>(nullable: true),
                    JournalOrPublisher = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Volume = table.Column<string>(nullable: true),
                    Issue = table.Column<string>(nullable: true),
                    PageRange = table.Column<string>(nullable: true),
                    Doi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Pmid = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Abstract = table.Column<string>(nullable: true),
                    ExternalUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    SupportingDocumentUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsPublic = table.Column<bool>(nullable: false),
                    ReviewedByUserId = table.Column<Guid>(nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(nullable: true),
                    ReviewNotes = table.Column<string>(nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorPublications", x => x.Id);
                    table.ForeignKey("FK_InstructorPublications_InstructorProfiles", x => x.InstructorProfileId, "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_InstructorPublications_AspNetUsers", x => x.ReviewedByUserId, "AspNetUsers", "Id", onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "InstructorAchievements",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IssuingOrganization = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AchievementDateUtc = table.Column<DateTimeOffset>(nullable: true),
                    Description = table.Column<string>(nullable: true),
                    SupportingDocumentUrl = table.Column<string>(nullable: true),
                    IsAcademyIssued = table.Column<bool>(nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsPublic = table.Column<bool>(nullable: false),
                    ReviewedByUserId = table.Column<Guid>(nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorAchievements", x => x.Id);
                    table.ForeignKey("FK_InstructorAchievements_InstructorProfiles", x => x.InstructorProfileId, "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_InstructorAchievements_AspNetUsers", x => x.ReviewedByUserId, "AspNetUsers", "Id", onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "InstructorTeachingExperiences",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    Institution = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Position = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TeachingLevel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Format = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StartDateUtc = table.Column<DateTimeOffset>(nullable: true),
                    EndDateUtc = table.Column<DateTimeOffset>(nullable: true),
                    CourseOrProgram = table.Column<string>(nullable: true),
                    Description = table.Column<string>(nullable: true),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    IsPublic = table.Column<bool>(nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorTeachingExperiences", x => x.Id);
                    table.ForeignKey("FK_InstructorTeachingExperiences_InstructorProfiles", x => x.InstructorProfileId, "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorLanguages",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LanguageName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Proficiency = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsTeachingLanguage = table.Column<bool>(nullable: false),
                    IsVerified = table.Column<bool>(nullable: false),
                    IsPublic = table.Column<bool>(nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorLanguages", x => x.Id);
                    table.ForeignKey("FK_InstructorLanguages_InstructorProfiles", x => x.InstructorProfileId, "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorExternalLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    IsPublic = table.Column<bool>(nullable: false),
                    IsEnabled = table.Column<bool>(nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorExternalLinks", x => x.Id);
                    table.ForeignKey("FK_InstructorExternalLinks_InstructorProfiles", x => x.InstructorProfileId, "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorProfileRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    RevisionNumber = table.Column<int>(nullable: false),
                    SnapshotJson = table.Column<string>(nullable: false),
                    ChangeSummary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedByUserId = table.Column<Guid>(nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorProfileRevisions", x => x.Id);
                    table.ForeignKey("FK_InstructorProfileRevisions_InstructorProfiles", x => x.InstructorProfileId, "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_InstructorProfileRevisions_AspNetUsers", x => x.CreatedByUserId, "AspNetUsers", "Id", onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "InstructorProfileAnalytics",
                columns: table => new
                {
                    Id = table.Column<Guid>(nullable: false),
                    InstructorProfileId = table.Column<Guid>(nullable: false),
                    DateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProfileViews = table.Column<int>(nullable: false),
                    CourseClicks = table.Column<int>(nullable: false),
                    EnrollmentConversions = table.Column<int>(nullable: false),
                    SectionViewsJson = table.Column<string>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorProfileAnalytics", x => x.Id);
                    table.ForeignKey("FK_InstructorProfileAnalytics_InstructorProfiles", x => x.InstructorProfileId, "InstructorProfiles", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_InstructorProfiles_PublicationState_Status_IsPublished", "InstructorProfiles", new[] { "PublicationState", "Status", "IsPublished" });
            migrationBuilder.CreateIndex("IX_InstructorProfiles_VerifiedByUserId", "InstructorProfiles", "VerifiedByUserId");
            migrationBuilder.CreateIndex("IX_InstructorResearchInterests_InstructorProfileId_Status", "InstructorResearchInterests", new[] { "InstructorProfileId", "Status" });
            migrationBuilder.CreateIndex("IX_InstructorPublications_InstructorProfileId_Status_IsPublic", "InstructorPublications", new[] { "InstructorProfileId", "Status", "IsPublic" });
            migrationBuilder.CreateIndex("IX_InstructorPublications_ReviewedByUserId", "InstructorPublications", "ReviewedByUserId");
            migrationBuilder.CreateIndex("IX_InstructorAchievements_InstructorProfileId_Status_IsPublic", "InstructorAchievements", new[] { "InstructorProfileId", "Status", "IsPublic" });
            migrationBuilder.CreateIndex("IX_InstructorAchievements_ReviewedByUserId", "InstructorAchievements", "ReviewedByUserId");
            migrationBuilder.CreateIndex("IX_InstructorTeachingExperiences_InstructorProfileId_Status_IsPublic", "InstructorTeachingExperiences", new[] { "InstructorProfileId", "Status", "IsPublic" });
            migrationBuilder.CreateIndex("IX_InstructorLanguages_InstructorProfileId_LanguageCode", "InstructorLanguages", new[] { "InstructorProfileId", "LanguageCode" }, unique: true);
            migrationBuilder.CreateIndex("IX_InstructorExternalLinks_InstructorProfileId_Category", "InstructorExternalLinks", new[] { "InstructorProfileId", "Category" });
            migrationBuilder.CreateIndex("IX_InstructorProfileRevisions_InstructorProfileId_RevisionNumber", "InstructorProfileRevisions", new[] { "InstructorProfileId", "RevisionNumber" }, unique: true);
            migrationBuilder.CreateIndex("IX_InstructorProfileRevisions_CreatedByUserId", "InstructorProfileRevisions", "CreatedByUserId");
            migrationBuilder.CreateIndex("IX_InstructorProfileAnalytics_InstructorProfileId_DateUtc", "InstructorProfileAnalytics", new[] { "InstructorProfileId", "DateUtc" }, unique: true);

            migrationBuilder.Sql(@"
ALTER TABLE [dbo].[InstructorProfiles] ADD CONSTRAINT [FK_InstructorProfiles_AspNetUsers_VerifiedByUserId]
FOREIGN KEY ([VerifiedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]);");
            migrationBuilder.Sql("UPDATE InstructorProfiles SET PublicationState = CASE WHEN IsPublished = 1 THEN 'Published' ELSE 'Private' END;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("InstructorProfileAnalytics");
            migrationBuilder.DropTable("InstructorProfileRevisions");
            migrationBuilder.DropTable("InstructorExternalLinks");
            migrationBuilder.DropTable("InstructorLanguages");
            migrationBuilder.DropTable("InstructorTeachingExperiences");
            migrationBuilder.DropTable("InstructorAchievements");
            migrationBuilder.DropTable("InstructorPublications");
            migrationBuilder.DropTable("InstructorResearchInterests");
            migrationBuilder.Sql("ALTER TABLE [dbo].[InstructorProfiles] DROP CONSTRAINT [FK_InstructorProfiles_AspNetUsers_VerifiedByUserId];");
            migrationBuilder.DropIndex("IX_InstructorProfiles_VerifiedByUserId", "InstructorProfiles");
            migrationBuilder.DropIndex("IX_InstructorProfiles_PublicationState_Status_IsPublished", "InstructorProfiles");
            string[] columns =
            [
                "ProfessionalTitle","CurrentAcademicPosition","ProfessionalDesignation","PrimarySpecialization","SecondarySpecializationsJson",
                "CurrentInstitution","ProfessionalMission","CareerOverview","ClinicalInterestsJson","AcademicInterestsJson","ResearchInterestsJson",
                "YearsOfExperience","CountryOfPractice","ShortIntroduction","ShortIntroductionFa","ShortIntroductionPs","BioFa","BioPs",
                "PublicationState","IsVerified","VerificationNotes","VerifiedByUserId","VerifiedAtUtc","SubmittedForReviewAtUtc",
                "PreviousApprovedRevisionId","ConcurrencyStamp","SlugRedirectFrom"
            ];
            foreach (var column in columns) migrationBuilder.DropColumn(column, "InstructorProfiles");
        }
    }
}
