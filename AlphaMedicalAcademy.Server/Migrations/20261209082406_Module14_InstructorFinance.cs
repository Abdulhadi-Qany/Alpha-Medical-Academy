using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class Module14_InstructorFinance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ApprovedAtUtc",
                table: "InstructorPayouts",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CanceledAtUtc",
                table: "InstructorPayouts",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FeeAmount",
                table: "InstructorPayouts",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NetAmount",
                table: "InstructorPayouts",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "PayoutMethodId",
                table: "InstructorPayouts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderReference",
                table: "InstructorPayouts",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RejectedAtUtc",
                table: "InstructorPayouts",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InstructorFinancialAuditEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorFinancialAuditEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorFinancialAuditEvents_InstructorProfiles_InstructorProfileId",
                        column: x => x.InstructorProfileId,
                        principalTable: "InstructorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorFinancialLedgerEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PaymentOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PayoutId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EntryType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorFinancialLedgerEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorFinancialLedgerEntries_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InstructorFinancialLedgerEntries_InstructorPayouts_PayoutId",
                        column: x => x.PayoutId,
                        principalTable: "InstructorPayouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InstructorFinancialLedgerEntries_InstructorProfiles_InstructorProfileId",
                        column: x => x.InstructorProfileId,
                        principalTable: "InstructorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InstructorFinancialLedgerEntries_PaymentOrders_PaymentOrderId",
                        column: x => x.PaymentOrderId,
                        principalTable: "PaymentOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InstructorFinancialStatements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PeriodFromUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    PeriodToUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    GrossSales = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Discounts = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Refunds = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Fees = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Commission = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    NetEarnings = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Payouts = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    ClosingBalance = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    GeneratedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorFinancialStatements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorFinancialStatements_InstructorProfiles_InstructorProfileId",
                        column: x => x.InstructorProfileId,
                        principalTable: "InstructorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorPayoutMethods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ProviderName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AccountHolderName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    MaskedDestination = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ProviderDestinationToken = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorPayoutMethods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorPayoutMethods_InstructorProfiles_InstructorProfileId",
                        column: x => x.InstructorProfileId,
                        principalTable: "InstructorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorTaxProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstructorProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CountryCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    TaxResidency = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TaxIdentificationMasked = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorTaxProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorTaxProfiles_InstructorProfiles_InstructorProfileId",
                        column: x => x.InstructorProfileId,
                        principalTable: "InstructorProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InstructorPayouts_PayoutMethodId",
                table: "InstructorPayouts",
                column: "PayoutMethodId");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorFinancialAuditEvents_InstructorProfileId_OccurredAtUtc",
                table: "InstructorFinancialAuditEvents",
                columns: new[] { "InstructorProfileId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InstructorFinancialLedgerEntries_CourseId",
                table: "InstructorFinancialLedgerEntries",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorFinancialLedgerEntries_InstructorProfileId_RecordedAtUtc",
                table: "InstructorFinancialLedgerEntries",
                columns: new[] { "InstructorProfileId", "RecordedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InstructorFinancialLedgerEntries_PaymentOrderId",
                table: "InstructorFinancialLedgerEntries",
                column: "PaymentOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorFinancialLedgerEntries_PayoutId",
                table: "InstructorFinancialLedgerEntries",
                column: "PayoutId");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorFinancialStatements_InstructorProfileId_PeriodFromUtc_PeriodToUtc",
                table: "InstructorFinancialStatements",
                columns: new[] { "InstructorProfileId", "PeriodFromUtc", "PeriodToUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InstructorPayoutMethods_InstructorProfileId_IsDefault",
                table: "InstructorPayoutMethods",
                columns: new[] { "InstructorProfileId", "IsDefault" });

            migrationBuilder.CreateIndex(
                name: "IX_InstructorTaxProfiles_InstructorProfileId",
                table: "InstructorTaxProfiles",
                column: "InstructorProfileId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_InstructorPayouts_InstructorPayoutMethods_PayoutMethodId",
                table: "InstructorPayouts",
                column: "PayoutMethodId",
                principalTable: "InstructorPayoutMethods",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InstructorPayouts_InstructorPayoutMethods_PayoutMethodId",
                table: "InstructorPayouts");

            migrationBuilder.DropTable(
                name: "InstructorFinancialAuditEvents");

            migrationBuilder.DropTable(
                name: "InstructorFinancialLedgerEntries");

            migrationBuilder.DropTable(
                name: "InstructorFinancialStatements");

            migrationBuilder.DropTable(
                name: "InstructorPayoutMethods");

            migrationBuilder.DropTable(
                name: "InstructorTaxProfiles");

            migrationBuilder.DropIndex(
                name: "IX_InstructorPayouts_PayoutMethodId",
                table: "InstructorPayouts");

            migrationBuilder.DropColumn(
                name: "ApprovedAtUtc",
                table: "InstructorPayouts");

            migrationBuilder.DropColumn(
                name: "CanceledAtUtc",
                table: "InstructorPayouts");

            migrationBuilder.DropColumn(
                name: "FeeAmount",
                table: "InstructorPayouts");

            migrationBuilder.DropColumn(
                name: "NetAmount",
                table: "InstructorPayouts");

            migrationBuilder.DropColumn(
                name: "PayoutMethodId",
                table: "InstructorPayouts");

            migrationBuilder.DropColumn(
                name: "ProviderReference",
                table: "InstructorPayouts");

            migrationBuilder.DropColumn(
                name: "RejectedAtUtc",
                table: "InstructorPayouts");
        }
    }
}
