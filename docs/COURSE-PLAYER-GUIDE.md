# Course Player Guide

## Architecture
The course player is built in `src/features/learning/` and provides structured module/lesson navigation.

## Module and Lesson Navigation
- Modules expand/collapse
- Lessons listed per module
- Current lesson highlighted
- Completed lessons distinguished
- Locked lessons not accessible
- Previous/Next navigation
- Browser refresh restores learning context

## Supported Content Types
- Video (external media URLs)
- Text content
- PDF/document resources
- External learning links
- Quiz/assignment integration points

## Media Delivery
- External storage (Azure Blob, Cloudinary, external links)
- No large video files in SQL Server
- Backend-generated media access permissions respected
- Playback errors handled gracefully

## Playback Progress
- Saved according to backend support
- Resume learning opens last accessible lesson

## Completion Behavior
- Mark complete only when backend rules satisfied
- Required vs optional lessons distinguished

## Error States
- Media unavailable → clear unavailable state
- Network error → retry option
- Access denied → appropriate message
- Lesson locked → lock indicator
