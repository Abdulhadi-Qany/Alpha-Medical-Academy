# Email Notification Integration

## Email Provider
- SMTP or configured provider (SendGrid, SES, etc.)
- TLS configuration, authentication
- Sender address and display name
- Provider timeout, error handling, retry logic

## Email Templates
- Welcome, verification, password reset
- Course enrollment, publication, updates
- Assignment reminders, grading
- Examination reminders, results
- Course completion, certificate issuance
- Payment confirmation, failure, refund
- Subscription renewal, cancellation
- Instructor payout status

## Email Design
- Responsive layout, consistent branding
- Primary teal #0B6F6A, gold #D9A441
- Plain-text alternative, safe link generation
- No sensitive info in URLs

## Delivery Tracking
- Queued, Sending, Accepted, Delivered (provider-confirmed)
- Bounced, Rejected, Failed, Deferred
- Do not mark delivered on SMTP send success alone

## Security
- Header injection prevention
- HTML sanitization, template injection prevention
- Open redirect prevention
- Account enumeration prevention
- Expiring single-use tokens
