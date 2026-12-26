using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class InstructorSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountDataExportRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RequestedDataTypesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DownloadUrl = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RequestedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountDataExportRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountDataExportRequests_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AccountLifecycleRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DependenciesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountLifecycleRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountLifecycleRequests_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorAccountPreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DefaultDashboard = table.Column<int>(type: "int", nullable: false),
                    DefaultCourseId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DefaultPageSize = table.Column<int>(type: "int", nullable: false),
                    DefaultListView = table.Column<bool>(type: "bit", nullable: false),
                    DefaultDateRangeDays = table.Column<int>(type: "int", nullable: false),
                    DefaultSortField = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultSortDescending = table.Column<bool>(type: "bit", nullable: false),
                    NotificationSummaryBehavior = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ContentDensity = table.Column<int>(type: "int", nullable: false),
                    RememberLastWorkspace = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorAccountPreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorAccountPreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorAppearancePreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Theme = table.Column<int>(type: "int", nullable: false),
                    Density = table.Column<int>(type: "int", nullable: false),
                    ReducedMotion = table.Column<bool>(type: "bit", nullable: false),
                    HighContrast = table.Column<bool>(type: "bit", nullable: false),
                    LargerText = table.Column<bool>(type: "bit", nullable: false),
                    EnhancedFocusIndicators = table.Column<bool>(type: "bit", nullable: false),
                    ClearerLabels = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorAppearancePreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorAppearancePreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorCalendarPreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimeZone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WeekStartsOn = table.Column<int>(type: "int", nullable: false),
                    DefaultView = table.Column<int>(type: "int", nullable: false),
                    TimeFormat = table.Column<int>(type: "int", nullable: false),
                    DefaultEventDurationMinutes = table.Column<int>(type: "int", nullable: false),
                    DefaultReminderIntervalsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CalendarColorsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AvailabilityDisplayJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExternalCalendarEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ExternalCalendarProvider = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExternalCalendarConfigJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorCalendarPreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorCalendarPreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorCommunicationConsents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductAnnouncements = table.Column<bool>(type: "bit", nullable: false),
                    PlatformNews = table.Column<bool>(type: "bit", nullable: false),
                    EducationalUpdates = table.Column<bool>(type: "bit", nullable: false),
                    PromotionalEmails = table.Column<bool>(type: "bit", nullable: false),
                    CommunityUpdates = table.Column<bool>(type: "bit", nullable: false),
                    TeachingRecommendations = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorCommunicationConsents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorCommunicationConsents_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorLocalizationPreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreferredLanguage = table.Column<int>(type: "int", nullable: false),
                    DateFormat = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TimeFormat = table.Column<int>(type: "int", nullable: false),
                    NumberFormat = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WeekStartsOn = table.Column<int>(type: "int", nullable: false),
                    TimeZone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Use24HourClock = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorLocalizationPreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorLocalizationPreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorSavedViews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Module = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    FiltersJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SortJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ColumnVisibilityJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorSavedViews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorSavedViews_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorSettingsAuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SettingCategory = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SettingKey = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PreviousValueJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NewValueJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorSettingsAuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorSettingsAuditLogs_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorTeachingPreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreferredTeachingLanguage = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AdditionalTeachingLanguagesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AvailableDaysJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PreferredStartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    PreferredEndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    TimeZone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TemporaryUnavailabilityJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultCourseLanguage = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultLessonVisibility = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultContentOrganization = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultCommunicationSettingsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PreferredLiveSessionDurationMinutes = table.Column<int>(type: "int", nullable: false),
                    DefaultSchedulingBufferMinutes = table.Column<int>(type: "int", nullable: false),
                    DefaultCourseCategory = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultAssignmentSubmissionPreferencesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultQuizSettingsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorTeachingPreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorTeachingPreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstructorWorkspacePreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisibleWidgetsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    WidgetOrderJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QuickActionsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultDashboardLayoutJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecentlyUsedModulesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultTablePageSize = table.Column<int>(type: "int", nullable: false),
                    DefaultTableSortJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DefaultColumnVisibilityJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TableDensity = table.Column<int>(type: "int", nullable: false),
                    PreferredStartingPage = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SidebarCollapsed = table.Column<bool>(type: "bit", nullable: false),
                    RecentlyVisitedPagesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FavoriteNavigationItemsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SavedViewsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    KeyboardShortcutsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorWorkspacePreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstructorWorkspacePreferences_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SupportRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AssignedToUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DiagnosticInfoJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportRequests_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountDataExportRequests_Status",
                table: "AccountDataExportRequests",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AccountDataExportRequests_UserId",
                table: "AccountDataExportRequests",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountLifecycleRequests_Status",
                table: "AccountLifecycleRequests",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_AccountLifecycleRequests_UserId",
                table: "AccountLifecycleRequests",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorAccountPreferences_UserId",
                table: "InstructorAccountPreferences",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstructorAppearancePreferences_UserId",
                table: "InstructorAppearancePreferences",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstructorCalendarPreferences_UserId",
                table: "InstructorCalendarPreferences",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstructorCommunicationConsents_UserId",
                table: "InstructorCommunicationConsents",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstructorLocalizationPreferences_UserId",
                table: "InstructorLocalizationPreferences",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstructorSavedViews_UserId_Module",
                table: "InstructorSavedViews",
                columns: new[] { "UserId", "Module" });

            migrationBuilder.CreateIndex(
                name: "IX_InstructorSettingsAuditLogs_CreatedAtUtc",
                table: "InstructorSettingsAuditLogs",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorSettingsAuditLogs_UserId",
                table: "InstructorSettingsAuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_InstructorTeachingPreferences_UserId",
                table: "InstructorTeachingPreferences",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstructorWorkspacePreferences_UserId",
                table: "InstructorWorkspacePreferences",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportRequests_Category",
                table: "SupportRequests",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_SupportRequests_Status",
                table: "SupportRequests",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SupportRequests_UserId",
                table: "SupportRequests",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountDataExportRequests");

            migrationBuilder.DropTable(
                name: "AccountLifecycleRequests");

            migrationBuilder.DropTable(
                name: "InstructorAccountPreferences");

            migrationBuilder.DropTable(
                name: "InstructorAppearancePreferences");

            migrationBuilder.DropTable(
                name: "InstructorCalendarPreferences");

            migrationBuilder.DropTable(
                name: "InstructorCommunicationConsents");

            migrationBuilder.DropTable(
                name: "InstructorLocalizationPreferences");

            migrationBuilder.DropTable(
                name: "InstructorSavedViews");

            migrationBuilder.DropTable(
                name: "InstructorSettingsAuditLogs");

            migrationBuilder.DropTable(
                name: "InstructorTeachingPreferences");

            migrationBuilder.DropTable(
                name: "InstructorWorkspacePreferences");

            migrationBuilder.DropTable(
                name: "SupportRequests");
        }
    }
}
