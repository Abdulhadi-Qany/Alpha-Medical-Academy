# Module 03 - Instructor Profile and Public Portfolio Audit

## Existing functionality
- `InstructorProfile` is the existing approved profile entity.
- `InstructorProfileController` provides authenticated private GET/PUT and public slug GET.
- `InstructorProfileService` provides profile ownership and course-assignment data.
- Module 02 provides application credentials and verification records.
- `InstructorsPage` provides public directory/detail routes and basic filtering.
- `ContentController` exposes `/api/v1/content/instructors` and public instructor detail.
- The existing course catalog and `CourseInstructor` assignment provide real course ownership.
- The storage abstraction supports local, Azure Blob and S3 uploads.
- `HtmlSanitizerService` provides server-side rich-text sanitization.
- Existing department/category taxonomy is administrator-managed.

## Gaps
- Profile publication is only a boolean and bypasses a review lifecycle.
- Public profile DTOs are too basic and currently derive courses by display-name matching.
- No public profile fields for title, career, mission, verification, visibility, publication review or localized biography.
- No dedicated research, publication, achievement, teaching-experience, language or external-link entities.
- No profile revision or profile analytics entities.
- No image upload endpoint for instructor portraits.
- Private profile UI is JSON-field based and not structured.
- No administrator profile publication review or hide/correction workflow.
- Slug generation lacks accent-safe normalized slugs and redirect history.
- Public profile currently lacks reviews, verified credential/publication sections and real course assignments.

## Implementation
1. Extend `InstructorProfile` with professional identity, publication state, visibility, completion and audit fields.
2. Add structured portfolio entities for research interests, publications, achievements, teaching experience, languages and external links.
3. Add revision and analytics entities.
4. Add profile image upload with server-side MIME/signature validation and private/public storage handling.
5. Extend profile service/controller for completion, preview, publication review and admin actions.
6. Replace public content lookup with dedicated public DTOs using `InstructorProfile` and `CourseInstructor` assignments.
7. Rebuild private profile UI into organized sections using existing patterns.
8. Extend public profile UI and directory filtering.
9. Add migration, tests and final report.

## Security
- Private profile endpoints derive identity from claims.
- Public DTOs serialize only approved fields.
- Sensitive credential numbers and application documents remain private.
- Admin publication actions require manage/approve permissions.
- External links and rich text are validated/sanitized.
- Slugs are server-generated and unique.
