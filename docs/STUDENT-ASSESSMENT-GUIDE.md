# Student Assessment Guide

## Quizzes
- Quiz instructions, attempts, time limits
- Question types: single/multiple choice, true/false, short answer, essay (per backend support)
- Answer persistence and submission confirmation
- Automatic and manual grading
- Result display per release rules

## Examinations
- Separate from ordinary quizzes where distinguished
- Attempt creation, timing enforcement
- Duplicate submission prevention
- Result release rules

## Assignments
- Assignment details: title, description, instructions, due date, max marks
- Submission workflow with file uploads
- File size/extension/MIME validation (backend-enforced)
- Status tracking: NotSubmitted, Submitted, Late, Graded, etc.
- Resubmission rules per academic policy

## Submission
- Backend validates eligibility
- Secure file storage (external, not SQL Server)
- Upload failure handling and retry

## Grading
- Marks from actual backend records
- Grade calculations follow established rules
- Unreleased results not exposed
- Feedback visible per release rules

## Result Release
- Results released according to instructor/admin rules
- Ungraded work not shown as zero unless policy requires

## Security Rules
- Attempt ownership enforced
- Exam availability windows enforced
- Answer keys not exposed prematurely
- Students cannot modify grades
