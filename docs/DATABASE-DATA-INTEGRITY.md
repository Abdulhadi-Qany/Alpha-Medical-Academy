# Database Data Integrity

## Protected duplicates

Database/model constraints protect:

- one enrollment per student/course;
- one wishlist item per student/course;
- one manual score per assessment/student;
- one final grade per course/student;
- unique refresh-token hashes;
- unique certificate numbers;
- unique payment webhook provider/event pairs;
- unique payment provider/idempotency keys.

## Read-only diagnostics

Use `docs/DATABASE-DATA-INTEGRITY-DIAGNOSTICS.sql` against a backup or copy.

It identifies:

- duplicate enrollments and wishlist items;
- duplicate payment keys and webhook events;
- duplicate assessment scores and final grades;
- duplicate refresh-token hashes;
- negative or out-of-range financial/grading values;
- invalid subscription periods.

No diagnostic statement modifies data.

## Remediation policy

1. Export findings.
2. Determine the actual business duplicate.
3. Confirm no legitimate historical split-existence scenario.
4. Back up before repair.
5. Merge or preserve records according to the domain owner.
6. Verify constraints after repair.
7. Never delete financial, grade, certificate or audit history automatically.

## Unmeasured issues

No SQL Server backup or live database was available, so actual orphan or duplicate record counts are not claimed.
