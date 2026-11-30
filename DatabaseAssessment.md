# Database Assessment

## Current database

The solution uses SQL Server with EF Core migrations and ASP.NET Core Identity. Local development uses `(localdb)\MSSQLLocalDB`, database `AlphaMedicalAcademy`. The `ApplicationDbContext` currently exposes 29 DbSets.

## Entity areas

- Identity and refresh sessions: ASP.NET Identity tables, `RefreshToken`.
- Catalog: `Department`, `CourseCategory`, `Course`, objectives, sections, lessons.
- Learning: `Enrollment`, `LessonProgress`, assessments/questions/options/attempts/answers.
- Certification: `CourseCertificate`.
- Collaboration: discussion posts/replies, notifications.
- Assignments: course assignments/submissions.
- Wishlist: course wishlist item.
- Media: video assets/uploads/mappings/subtitles/transcripts/playback sessions/bookmarks/processing events.

## Migration inventory

The following migrations are present:

1. `20261126070402_InitialIdentity`
2. `20261126072218_CourseCatalog`
3. `20261126072804_StudentEnrollments`
4. `20261126073223_CourseLearningContent`
5. `20261126074330_LessonAssessments`
6. `20261126075007_CourseCertificates`
7. `20261126080732_CourseDiscussions`
8. `20261126082413_CourseAssignments`
9. `20261126082805_CourseWishlist`
10. `20261126083336_InAppNotifications`
11. `20261126090540_VideoMediaFoundation`

## Strengths

- Normalized entities for courses, lessons, enrollments, assessments, assignments, and video metadata.
- Unique indexes for critical relationships such as wishlist entries and submission attempts.
- Explicit delete behavior and cascade restriction to prevent ambiguous or unsafe SQL Server cascade paths.
- Indexed notification, enrollment, analytics, and lesson relationship fields.
- UTC `DateTimeOffset` timestamps are used across new domains.
- Provider files and raw videos are not stored in SQL Server.

## Findings and risks

### High priority

- Startup automatically calls migrations and database seeding. Production deployments may need migration as a separate release step with a dedicated migration identity.
- No rollback, backup, disaster recovery, or migration-test process is documented.
- No database testcontainer or EF integration-test setup exists.
- Raw webhook payload is stored in `VideoProcessingEvents.PayloadJson`; retention and sensitive-data handling need policy and purge/archival behavior.
- `VideoBookmark` and playback session entities exist, but relationships and retention policies should be reviewed before production scale.

### Medium priority

- `LessonProgress.CompletedAtUtc` is currently always initialized and is also used for completion state; video fields extend this model. Completion semantics should be explicit with a nullable completed timestamp rather than defaulting a record timestamp.
- `VideoAsset.RawMetadataJson` and webhook payload storage can grow; size limits and retention should be defined.
- `VideoSubtitle.Content` and `VideoTranscript.Content` add potentially large text data to SQL. This is acceptable for moderate use, but CDN/object storage and database search alternatives should be considered at scale.
- Several high-volume tables need query-plan and index validation before production load.

## Normalization assessment

The model is generally normalized. The media entities are appropriately provider-neutral, and provider-specific IDs are metadata rather than provider secrets. The main concern is not normalization but missing data lifecycle and integration-test coverage.

## Recommended database tasks

1. Separate migration execution from application startup in production.
2. Add integration tests with an isolated SQL Server environment or SQL-compatible test strategy.
3. Add explicit migration rollback smoke tests.
4. Standardize nullable completion timestamps and avoid overloaded timestamp semantics.
5. Add retention jobs for playback sessions, processing events, refresh tokens, and old webhook payloads.
6. Review indexes using SQL Server query plans for notification pagination, progress aggregation, and course catalog search.
7. Add `JsonDocument`/bounded payload validation only if supported data needs remain and purge policies are documented.