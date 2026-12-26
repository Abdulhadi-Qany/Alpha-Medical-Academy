# Instructor Course Management

## Course Creation
- Create course with real backend DTOs
- Fields: title, description, department, level, language, objectives, prerequisites
- Thumbnail upload via external storage

## Course Editing
- Edit course information without overwriting unrelated data
- Save draft / resume editing
- Unsaved changes warning
- Validation failure handling

## Module Management
- Create/edit/delete/reorder modules
- Persist ordering via backend
- Module → Lesson hierarchy

## Lesson Management
- Create/edit/delete/reorder lessons
- Supported types: video, text, PDF, external links, quiz, assignment
- Media via external storage (not SQL Server)

## Draft Management
- Save draft, resume editing
- Prevent duplicate creation
- Preserve unsaved changes

## Course Submission
- Submit for review → backend records submission
- Status: Draft → Pending Review → Approved/Rejected → Published

## Approval Workflow
- Instructors cannot approve own courses
- Rejection includes feedback
- Resubmission permitted per rules
- Review history preserved

## Publication Rules
- Approval ≠ publication (separate step)
- Published courses visible to students
- Draft content not exposed to students
