# Course Governance Workflow

## Course Review Queue
- Pending course reviews with assigned reviewers
- Review status, submission date, instructor info
- Priority/aging indicators where supported
- Server-side filtering and pagination

## Course Review Details
- Course title, description, objectives, outcomes
- Department, category, instructor info
- Modules, lessons, resources, media metadata
- Assessment structure, pricing
- Review history and comments

## Review Actions
- Approve, Reject, Request changes, Return for revision
- Reassign reviewer, Publish, Unpublish, Archive
- Status validation, permissions, business rules
- Reason/comments required, audit logging, notifications

## Governance Protections
- No self-approval by instructors
- No invalid status transitions
- No direct DB status changes via unvalidated APIs
- Review history preserved
- Published course enrollment records protected
- Publication rules enforced server-side
