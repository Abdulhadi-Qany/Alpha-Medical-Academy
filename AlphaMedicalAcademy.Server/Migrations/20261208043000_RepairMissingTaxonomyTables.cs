using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261208043000_RepairMissingTaxonomyTables")]
public sealed class RepairMissingTaxonomyTables : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Tags",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NameFa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                NamePs = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Slug = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                DescriptionFa = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                DescriptionPs = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Type = table.Column<int>(type: "int", nullable: false),
                Color = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                IsSystem = table.Column<bool>(type: "bit", nullable: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Tags", x => x.Id));

        migrationBuilder.CreateTable(
            name: "TaxonomyAudits",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                EntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                OldValueJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                NewValueJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ChangedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ChangedByUserName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                IpAddress = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UserAgent = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_TaxonomyAudits", x => x.Id));

        migrationBuilder.CreateTable(
            name: "TaxonomyMergeRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EntityType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SourceEntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SourceEntityName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                TargetEntityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TargetEntityName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                AffectedCourseCount = table.Column<int>(type: "int", nullable: false),
                MergedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                MergedByUserName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                MergedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_TaxonomyMergeRecords", x => x.Id));

        migrationBuilder.CreateTable(
            name: "CourseTags",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CourseTags", x => x.Id);
                table.ForeignKey(
                    name: "FK_CourseTags_Courses_CourseId",
                    column: x => x.CourseId,
                    principalTable: "Courses",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_CourseTags_Tags_TagId",
                    column: x => x.TagId,
                    principalTable: "Tags",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(name: "IX_Tags_Slug", table: "Tags", column: "Slug", unique: true);
        migrationBuilder.CreateIndex(name: "IX_Tags_Type_IsActive", table: "Tags", columns: new[] { "Type", "IsActive" });
        migrationBuilder.CreateIndex(name: "IX_Tags_DisplayOrder", table: "Tags", column: "DisplayOrder");
        migrationBuilder.CreateIndex(name: "IX_CourseTags_CourseId_TagId", table: "CourseTags", columns: new[] { "CourseId", "TagId" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_CourseTags_TagId", table: "CourseTags", column: "TagId");
        migrationBuilder.CreateIndex(name: "IX_TaxonomyAudits_EntityType_EntityId_CreatedAtUtc", table: "TaxonomyAudits", columns: new[] { "EntityType", "EntityId", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(name: "IX_TaxonomyAudits_CreatedAtUtc", table: "TaxonomyAudits", column: "CreatedAtUtc");
        migrationBuilder.CreateIndex(name: "IX_TaxonomyMergeRecords_EntityType_SourceEntityId", table: "TaxonomyMergeRecords", columns: new[] { "EntityType", "SourceEntityId" });
        migrationBuilder.CreateIndex(name: "IX_TaxonomyMergeRecords_MergedAtUtc", table: "TaxonomyMergeRecords", column: "MergedAtUtc");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "CourseTags");
        migrationBuilder.DropTable(name: "TaxonomyAudits");
        migrationBuilder.DropTable(name: "TaxonomyMergeRecords");
        migrationBuilder.DropTable(name: "Tags");
    }
}
