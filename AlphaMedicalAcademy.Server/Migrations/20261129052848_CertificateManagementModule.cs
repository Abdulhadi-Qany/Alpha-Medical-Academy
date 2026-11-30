using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class CertificateManagementModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CompletionDateUtc",
                table: "CourseCertificates",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InstructorName",
                table: "CourseCertificates",
                type: "nvarchar(201)",
                maxLength: 201,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsReissued",
                table: "CourseCertificates",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastVerifiedAtUtc",
                table: "CourseCertificates",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReissuedFromCertificateId",
                table: "CourseCertificates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RevocationReason",
                table: "CourseCertificates",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RevokedAtUtc",
                table: "CourseCertificates",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevokedByUserId",
                table: "CourseCertificates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "CourseCertificates",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "TemplateId",
                table: "CourseCertificates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAtUtc",
                table: "CourseCertificates",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "VerificationCode",
                table: "CourseCertificates",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VerificationCount",
                table: "CourseCertificates",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CertificateEligibilityRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RequirementType = table.Column<int>(type: "int", nullable: false),
                    Threshold = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificateEligibilityRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CertificateEligibilityRules_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CertificateTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    AcademyLogo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Heading = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Subheading = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TemplateDesignJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StudentNamePlacement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CourseTitlePlacement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InstructorDetails = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CompletionDatePlacement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CertificateNumberPlacement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SignatureFieldsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QrPlacement = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BackgroundColor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BorderColor = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BorderWidth = table.Column<int>(type: "int", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificateTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CertificateVerificationLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CertificateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CertificateNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Result = table.Column<int>(type: "int", nullable: false),
                    Method = table.Column<int>(type: "int", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    VerifiedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CertificateVerificationLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CertificateVerificationLogs_CourseCertificates_CertificateId",
                        column: x => x.CertificateId,
                        principalTable: "CourseCertificates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseCertificates_Status",
                table: "CourseCertificates",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CourseCertificates_TemplateId",
                table: "CourseCertificates",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseCertificates_VerificationCode",
                table: "CourseCertificates",
                column: "VerificationCode",
                unique: true,
                filter: "[VerificationCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CertificateEligibilityRules_CourseId_RequirementType",
                table: "CertificateEligibilityRules",
                columns: new[] { "CourseId", "RequirementType" });

            migrationBuilder.CreateIndex(
                name: "IX_CertificateTemplates_IsDefault",
                table: "CertificateTemplates",
                column: "IsDefault");

            migrationBuilder.CreateIndex(
                name: "IX_CertificateVerificationLogs_CertificateId",
                table: "CertificateVerificationLogs",
                column: "CertificateId");

            migrationBuilder.CreateIndex(
                name: "IX_CertificateVerificationLogs_CertificateNumber",
                table: "CertificateVerificationLogs",
                column: "CertificateNumber");

            migrationBuilder.CreateIndex(
                name: "IX_CertificateVerificationLogs_VerifiedAtUtc",
                table: "CertificateVerificationLogs",
                column: "VerifiedAtUtc");

            migrationBuilder.AddForeignKey(
                name: "FK_CourseCertificates_CertificateTemplates_TemplateId",
                table: "CourseCertificates",
                column: "TemplateId",
                principalTable: "CertificateTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CourseCertificates_CertificateTemplates_TemplateId",
                table: "CourseCertificates");

            migrationBuilder.DropTable(
                name: "CertificateEligibilityRules");

            migrationBuilder.DropTable(
                name: "CertificateTemplates");

            migrationBuilder.DropTable(
                name: "CertificateVerificationLogs");

            migrationBuilder.DropIndex(
                name: "IX_CourseCertificates_Status",
                table: "CourseCertificates");

            migrationBuilder.DropIndex(
                name: "IX_CourseCertificates_TemplateId",
                table: "CourseCertificates");

            migrationBuilder.DropIndex(
                name: "IX_CourseCertificates_VerificationCode",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "CompletionDateUtc",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "InstructorName",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "IsReissued",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "LastVerifiedAtUtc",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "ReissuedFromCertificateId",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "RevocationReason",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "RevokedAtUtc",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "RevokedByUserId",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "TemplateId",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "VerificationCode",
                table: "CourseCertificates");

            migrationBuilder.DropColumn(
                name: "VerificationCount",
                table: "CourseCertificates");
        }
    }
}
