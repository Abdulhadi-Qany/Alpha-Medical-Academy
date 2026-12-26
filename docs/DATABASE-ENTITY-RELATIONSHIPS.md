# Database Entity Relationships

## Identity

- User 1 -> many refresh tokens.
- User 1 -> many password history records.
- User 1 -> many security audit events.
- User many -> many roles through Identity `AspNetUserRoles`.
- Role many -> many permissions through role claims.

## Academic

- Department 1 -> many courses.
- Category 1 -> many courses/subcategories.
- Course 1 -> many sections, lessons, assignments, quizzes, exams and resources.
- Course many -> many instructors through explicit course-instructor entities.

## Enrollment

- Student 1 -> many enrollments.
- Course 1 -> many enrollments.
- Enrollment is unique by `(StudentUserId, CourseId)`.
- Enrollment 1 -> many status history records.

## Assessment and grading

- Course 1 -> many grade categories and manual assessments.
- Manual assessment 1 -> many student scores.
- Manual assessment/student score is unique.
- Course/student 1 -> one final course grade.
- Assessment attempts and grades remain separate historical records.

## Payments

- Student 1 -> many payment orders.
- Payment order 1 -> many order items and transactions.
- Payment transaction 1 -> many refunds.
- Provider/idempotency uniqueness protects duplicate transaction initiation.

## Certificates

- Certificate 1 -> one enrollment in the existing model.
- Certificate verification is unique by certificate number and verification code where present.
- Certificate and verification history are retained.
