# Notification Delivery and Retry

## Delivery Records
- Notification ID, recipient ID, channel, provider
- Provider message reference, delivery status
- Created/sent/delivered timestamps, failure category, retry count

## Background Processing
- Bulk email/SMS/push delivery
- Scheduled reminders, retry processing
- Delivery-status synchronization
- Announcement distribution, notification cleanup

## Queue Safety
- Durable processing, safe retry behavior
- Duplicate prevention, failure classification
- Retry limits, backoff strategy
- Dead-letter/failed-job handling
- Don't retry permanent failures indefinitely

## Scheduled Notifications
- Assignment/examination reminders
- Live-class reminders, subscription renewals
- Course activity reminders
- Time-zone-aware scheduling
- Avoid duplicate reminder delivery

## Administrative Delivery Dashboard
- Total/queued/sent/delivered/failed notifications
- Bounced emails, SMS/push failures
- Retry counts, provider status
- Server-side filtering and pagination
- Safe failure details (no secrets/tokens)
