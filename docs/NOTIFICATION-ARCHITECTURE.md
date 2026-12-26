# Notification Architecture

## Overview
Alpha Medical Academy's notification system spans in-app, email, SMS, push, and real-time delivery channels, integrated with platform events.

## Backend Controllers
- NotificationsController — user notifications, preferences, read/unread
- AdminNotificationsController — admin notification management, templates, bulk sends

## Frontend Components
- NotificationsPage — notification center
- NotificationProvider — real-time connection management
- NotificationLink — notification navigation

## Delivery Channels
- In-app (notification center, dropdown)
- Email (SMTP/provider-based)
- SMS (provider-based, where configured)
- Browser push (PWA service worker)
- Real-time (SignalR, where configured)

## Notification Categories
- Account & security
- Academic (enrollment, courses, lessons)
- Assessment & examination
- Instructor notifications
- Financial notifications
- Communication notifications
- Certificate notifications

## Notification Lifecycle
Created → Queued → Processing → Sent → Delivered → Read → Failed → Cancelled → Expired
Backend remains authoritative for all delivery states
