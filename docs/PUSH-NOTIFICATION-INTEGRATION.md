# Push Notification Integration

## Browser Permission
- User-controlled permission workflow
- Explain purpose before requesting
- Don't repeatedly prompt after denial
- Handle unsupported browsers, revoked permission
- Don't auto-request on every page load

## Push Subscriptions
- Persist user ID, endpoint, encryption keys
- Device/browser metadata, created date
- Last successful use, subscription status
- Users manage only their own subscriptions

## Push Delivery
- Secure delivery via configured provider
- Handle expired subscriptions, invalid endpoints
- Permission revocation, delivery failure
- Remove/deactivate invalid subscriptions

## Push Content
- Concise payloads
- No sensitive personal info, payment secrets
- No confidential exam results, password-reset tokens
- Safe notification text and authorized routes
