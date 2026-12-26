# Notification Security and Privacy

## Security Controls
- Every notification tied to valid recipient
- User identity from authenticated context
- Users access only their own notifications
- Users modify only their own preferences
- Admins require explicit permissions for bulk delivery
- Provider credentials server-side
- Delivery events validated
- Sensitive data excluded from payloads
- Bulk sending rate-limited
- High-impact admin sends audited

## Privacy
- No unnecessary personal info in notifications
- No passwords, tokens, recovery codes
- No private message content to unauthorized users
- No financial secrets in payloads
- Safe destination route validation

## Threat Mitigations
- IDOR prevention
- Cross-user notification delivery prevention
- Account enumeration prevention
- Email/SMS injection prevention
- Template injection prevention
- Open redirect prevention
- SignalR group manipulation prevention
- Push endpoint abuse prevention
- Bulk-send abuse prevention
- Notification spam prevention
