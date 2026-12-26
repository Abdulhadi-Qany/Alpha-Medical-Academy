# Notification Templates and Preferences

## User Preferences
- In-app, email, SMS, browser push toggles
- Academic, announcements, assessment, exam reminders
- Financial, security notifications
- Marketing/promotional (with consent)
- Mandatory security communications cannot be disabled

## Preference Enforcement
- Backend enforces preferences, not just frontend
- Email preference affects actual email delivery
- SMS preference affects actual SMS delivery
- Push preference affects push delivery

## Default Preferences
- Reasonable defaults per product rules
- No optional marketing without consent
- Mandatory account-security preserved
- Applied only when no explicit preference exists

## Template Management (Admin)
- Template CRUD, activation, versioning
- Template preview with non-production data
- Template variables validation
- HTML safety, length restrictions
- Template change history and audit
- Prevent template injection
