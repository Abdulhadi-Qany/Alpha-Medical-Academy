# Admin Audit and Compliance

## Audit Events
- User creation/modification, account suspension/activation
- Role assignments, permission changes
- Course approvals/rejections, publication changes
- Academic structure changes, enrollment overrides
- Examination administration, certificate issuance/revocation
- Financial admin operations, system config changes
- Support access, impersonation events

## Audit Record Fields
- Actor ID, role, action, target type/ID, timestamp
- IP address, request/correlation ID, outcome, reason/comment
- No passwords, tokens, API keys, recovery codes recorded

## Audit Security
- Ordinary admins cannot modify audit history
- Sensitive records restricted
- Appropriate retention rules
- Tamper-evident where supported
- Failed and successful high-risk operations recorded

## Audit Interface
- Search, date/actor/action/target/outcome filters
- Server-side pagination, authorized detail views
- Secure export where supported
