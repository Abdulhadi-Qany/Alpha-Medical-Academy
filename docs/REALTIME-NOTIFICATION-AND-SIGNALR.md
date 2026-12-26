# Real-Time Notification and SignalR

## SignalR Connection
- Hub registration, endpoint, authentication
- JWT handling, connection lifecycle
- Reconnection, group membership
- User targeting, authorization, CORS

## User Isolation
- Real-time delivery based on authenticated identity
- Do not trust frontend-supplied user IDs
- Server-controlled group membership
- Prevent unauthorized group access

## Real-Time Events
- New notification, read-state update, unread count update
- New message, course announcement
- Assignment grading update, examination status update
- Payment/payout status update

## Reconnection
- Automatic reconnection, backoff strategy
- Authentication refresh handling
- Duplicate-event protection
- Notification synchronization after reconnect
- Backend history remains authoritative

## Frontend Connection Management
- Centralized connection manager
- Avoid duplicate connections/subscriptions
- Memory leak prevention
- Clean up on unmount
