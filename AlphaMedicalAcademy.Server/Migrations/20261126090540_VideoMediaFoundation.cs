using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class VideoMediaFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastPlaybackAtUtc",
                table: "LessonProgress",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LastPositionSeconds",
                table: "LessonProgress",
                type: "float(18)",
                precision: 18,
                scale: 3,
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "TotalDurationSeconds",
                table: "LessonProgress",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VideoAssetId",
                table: "LessonProgress",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "WatchedPercent",
                table: "LessonProgress",
                type: "float(5)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.CreateTable(
                name: "VideoAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ProviderAssetId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    ProviderUploadId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PlaybackId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: true),
                    ThumbnailUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    PlaybackUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DurationSeconds = table.Column<int>(type: "int", nullable: true),
                    ProcessingError = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    RawMetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoAssets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VideoBookmarks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PositionSeconds = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoBookmarks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VideoProcessingEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ProviderEventId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProviderAssetId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Processed = table.Column<bool>(type: "bit", nullable: false),
                    ProcessingError = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ReceivedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoProcessingEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LessonVideoMappings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LessonVideoMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LessonVideoMappings_CourseLessons_LessonId",
                        column: x => x.LessonId,
                        principalTable: "CourseLessons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LessonVideoMappings_VideoAssets_VideoAssetId",
                        column: x => x.VideoAssetId,
                        principalTable: "VideoAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoPlaybackSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LessonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SignedPlaybackReference = table.Column<string>(type: "nvarchar(max)", maxLength: 4096, nullable: true),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoPlaybackSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VideoPlaybackSessions_AspNetUsers_StudentUserId",
                        column: x => x.StudentUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VideoPlaybackSessions_VideoAssets_VideoAssetId",
                        column: x => x.VideoAssetId,
                        principalTable: "VideoAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoSubtitles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 200000, nullable: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoSubtitles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VideoSubtitles_VideoAssets_VideoAssetId",
                        column: x => x.VideoAssetId,
                        principalTable: "VideoAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoTranscripts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoTranscripts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VideoTranscripts_VideoAssets_VideoAssetId",
                        column: x => x.VideoAssetId,
                        principalTable: "VideoAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VideoUploads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VideoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProviderUploadId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    DirectUploadUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UploadHeadersJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VideoUploads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VideoUploads_VideoAssets_VideoAssetId",
                        column: x => x.VideoAssetId,
                        principalTable: "VideoAssets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LessonVideoMappings_LessonId_Position",
                table: "LessonVideoMappings",
                columns: new[] { "LessonId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LessonVideoMappings_VideoAssetId_LessonId",
                table: "LessonVideoMappings",
                columns: new[] { "VideoAssetId", "LessonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoAssets_Provider_ProviderAssetId",
                table: "VideoAssets",
                columns: new[] { "Provider", "ProviderAssetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoBookmarks_StudentUserId_VideoAssetId_PositionSeconds",
                table: "VideoBookmarks",
                columns: new[] { "StudentUserId", "VideoAssetId", "PositionSeconds" });

            migrationBuilder.CreateIndex(
                name: "IX_VideoPlaybackSessions_StudentUserId_VideoAssetId_IssuedAtUtc",
                table: "VideoPlaybackSessions",
                columns: new[] { "StudentUserId", "VideoAssetId", "IssuedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_VideoPlaybackSessions_VideoAssetId",
                table: "VideoPlaybackSessions",
                column: "VideoAssetId");

            migrationBuilder.CreateIndex(
                name: "IX_VideoProcessingEvents_Provider_ProviderEventId",
                table: "VideoProcessingEvents",
                columns: new[] { "Provider", "ProviderEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoSubtitles_VideoAssetId_LanguageCode",
                table: "VideoSubtitles",
                columns: new[] { "VideoAssetId", "LanguageCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoTranscripts_VideoAssetId_LanguageCode",
                table: "VideoTranscripts",
                columns: new[] { "VideoAssetId", "LanguageCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VideoUploads_VideoAssetId_CreatedAtUtc",
                table: "VideoUploads",
                columns: new[] { "VideoAssetId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LessonVideoMappings");

            migrationBuilder.DropTable(
                name: "VideoBookmarks");

            migrationBuilder.DropTable(
                name: "VideoPlaybackSessions");

            migrationBuilder.DropTable(
                name: "VideoProcessingEvents");

            migrationBuilder.DropTable(
                name: "VideoSubtitles");

            migrationBuilder.DropTable(
                name: "VideoTranscripts");

            migrationBuilder.DropTable(
                name: "VideoUploads");

            migrationBuilder.DropTable(
                name: "VideoAssets");

            migrationBuilder.DropColumn(
                name: "LastPlaybackAtUtc",
                table: "LessonProgress");

            migrationBuilder.DropColumn(
                name: "LastPositionSeconds",
                table: "LessonProgress");

            migrationBuilder.DropColumn(
                name: "TotalDurationSeconds",
                table: "LessonProgress");

            migrationBuilder.DropColumn(
                name: "VideoAssetId",
                table: "LessonProgress");

            migrationBuilder.DropColumn(
                name: "WatchedPercent",
                table: "LessonProgress");
        }
    }
}
