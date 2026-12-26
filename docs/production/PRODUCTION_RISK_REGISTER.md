# Production Risk Register

| ID | Risk | Severity | Likelihood | Impact | Module | Mitigation | Status |
|---|------|----------|------------|--------|--------|------------|--------|
| R1 | External payment provider not configured | High | Medium | High | Payments | Configure Stripe/PayPal in production; verify webhook signatures | Open |
| R2 | External email provider not configured | Medium | Medium | Medium | Notifications | Configure SMTP/SendGrid/SES | Open |
| R3 | External video provider not configured | High | Medium | High | Live Classes | Configure Zoom/Teams/Google Meet or document unavailability | Open |
| R4 | Backup restoration not tested | High | Low | High | Database | Perform restore test in isolated environment | Open |
| R5 | SignalR multi-instance deployment | Medium | Low | Medium | Real-Time | Add Redis backplane for multi-instance | Open |
| R6 | HTTPS/TLS not configured | High | Low | High | Deployment | Obtain TLS certificate; enforce HTTPS | Open |
| R7 | Playwright E2E not run | Medium | Low | Medium | Testing | Run E2E against staging with seeded DB | Open |
| R8 | RPO/RTO not defined | Medium | N/A | Medium | Disaster Recovery | Obtain business approval for RPO/RTO values | Open |
| R9 | Penetration testing not performed | Medium | N/A | Medium | Security | Engage external security firm for penetration test | Open |
| R10 | 6 ESLint warnings in large pages | Low | Low | Low | Frontend | Resolve warnings in InstructorProfilePage and large feature pages | Open |

## Risk Priorities

### Immediate (before production)
- R1, R2, R3, R4, R6 — External service configuration and backup verification

### Short-term (post-deployment)
- R5, R7, R8, R9 — Operational readiness and security validation

### Ongoing
- R10 — Code quality maintenance
