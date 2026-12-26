# Platform Operations and Settings

## System Configuration
- General: platform name, description, branding, logo, language, timezone
- Academic: enrollment, publication, assessment, certificate settings
- Security: password policy, session policy, MFA, lockout, allowed origins
- Integration: email, SMS, payment, video, media storage, Redis, background jobs

## Safe Configuration Updates
- Validate requested values
- Enforce correct permissions
- Prevent admin lockout
- Record changes with audit
- Never expose secrets in responses/logs
- No generic arbitrary property update endpoints

## Integration Monitoring
- Display connection status only when verifiable
- Never display raw secrets, API keys, passwords
- Use environment variables or secret management
- Distinguish operational vs configuration vs connectivity status
