# Database Audit

## Architecture

- SQL Server with EF Core 10.0.15.
- One `ApplicationDbContext` derives from `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.
- dbo is the primary schema.
- 289 C# entity/domain/read-model class declarations were inventoried under `Data`.
- 90 migration classes are present, including integrity, refresh-family, and performance migrations.
- LocalDB is development-only. Production startup rejects LocalDB.

## Entities

Major entity domains:

- Identity, roles, permissions, refresh tokens, MFA and account security.
- Departments, courses, sections, lessons, resources and curriculum.
- Enrollments, progress, achievements and student planning.
- Quiz, exam, question bank, assignments and grading.
- Payments, subscriptions, invoices, refunds, earnings and payouts.
- Certificates, verification and revocation.
- Notifications, announcements, forum, messaging and audit.

## Relationships

- Enrollment is unique per student/course.
- Wishlist is unique per student/course.
- Manual assessment scores are unique per assessment/student.
- Student course grades are unique per course/student.
- Certificates retain a restricted relationship to enrollment.
- Student and course relationships use principal FK protection.
- Payment webhook and refresh-token identifiers use unique constraints.

## Constraints and indexes

- Foreign keys are configured by the EF model.
- Unique constraints protect known duplicate business keys.
- Check constraints protect grades, prices, watched percentages, payment amounts and subscription periods.
- Composite indexes support notifications, payments, enrollments and published courses.

## Migration strategy

- Historical migration files remain unchanged.
- Production startup migration is disabled by default.
- Migration deployment is controlled with backup and SQL script review.
- Pending model changes are treated as build defects.

## Risks remaining

- SQL Server relational execution was unavailable in the local environment.
- Restore/RPO/RTO verification requires an infrastructure owner.
- Runtime application database permissions were not verified against a live production database.
