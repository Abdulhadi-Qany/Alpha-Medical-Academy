# In-App Notifications

## Notification Center
- Notification dropdown with unread count
- Full notification center page
- Notification history with pagination
- Category filters, read/unread filters
- Mark as read, mark all as read
- Delete/archive where supported

## Notification Cards
- Title, message, category, creation date
- Read/unread styling
- Associated resource link (validated)
- Relative timestamps

## Unread Count
- Retrieved from backend
- Updated after read actions
- Consistent across application
- Correctly isolated by user

## User Isolation
- Users access only their own notifications
- Backend enforces ownership
- Frontend cannot bypass authorization
