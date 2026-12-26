# Live Classes Architecture

## Overview
Alpha Medical Academy's live class system supports scheduling, virtual classroom, attendance tracking, recording, and calendar integration through configured video conferencing providers.

## Backend Controllers
- LiveClassesController — student-facing live class operations
- InstructorLiveClassController — instructor scheduling and management
- LiveClassWebhooksController — provider webhook processing

## Frontend Pages
- LiveClassesPage — student live class listing
- LiveClassManagementPage — instructor management
- InstructorLiveClassDashboard — instructor dashboard

## Domain Model
- LiveClass (title, course, instructor, schedule, status, provider)
- LiveClassParticipant (registration, join/leave times)
- LiveClassAttendance (duration, status, source)
- LiveClassRecording (metadata, storage, publication)
- LiveClassMaterial (resources)

## Session Lifecycle
Draft → Scheduled → Published → Starting → Live → Ended → Completed
Cancelled, Failed (terminal states)

## Provider Integration
- Provider abstraction for meeting creation, join access, webhooks
- Secure credential storage via environment variables
- Short-lived join tokens
- Webhook signature verification

## Calendar Integration
- Student calendar shows authorized course sessions
- Instructor calendar shows managed sessions
- Time-zone-aware scheduling and display
- Event synchronization on changes

## Notification Integration
- Live class scheduled, starting soon, rescheduled, cancelled
- Recording available, session materials published
- Uses Prompt 15 notification infrastructure
- Duplicate prevention, time-zone correctness
