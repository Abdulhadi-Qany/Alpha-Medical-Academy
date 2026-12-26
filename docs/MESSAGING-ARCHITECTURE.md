# Messaging Architecture

## Overview
Alpha Medical Academy's messaging system supports direct conversations, course discussions, and real-time communication through SignalR, integrated with the notification system.

## Backend Controllers
- MessagingController — conversations, messages, participants, read receipts
- MessagingAdministrationController — admin messaging management
- CourseDiscussionsController — course-specific discussions
- InstructorDiscussionController — instructor discussion management

## Frontend Pages
- MessagingPage — inbox and conversation interface
- MessagingAdministrationPage — admin messaging management

## Domain Model
- Conversation (direct, course discussion, group)
- ConversationParticipant (membership, read status, mute/archive)
- Message (content, type, sender, timestamps, attachments)
- MessageAttachment (file metadata, storage reference)
- MessageReadReceipt (read tracking)
- DiscussionTopic, DiscussionReply (course Q&A)
- ConversationReport, MessageReport (moderation)

## Real-Time
- SignalR hub for message delivery
- Authenticated connections, server-controlled group membership
- Reconnection synchronization, duplicate prevention

## Security
- Backend enforces all authorization
- Participant membership validated server-side
- Attachment access controlled
- IDOR prevention on all endpoints
