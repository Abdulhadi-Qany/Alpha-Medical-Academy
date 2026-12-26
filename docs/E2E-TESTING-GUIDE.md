# End-to-End Testing Guide

Install the browser once:

```powershell
npx playwright install chromium
```

Start a live seeded server, then run:

```powershell
npm run e2e
```

Required environment:

- `E2E_BASE_URL`
- `E2E_UI_BASE_URL`
- isolated SQL Server
- seeded student/admin accounts
- email provider configuration for registration tests

Do not use fixed sleeps for application waits. Use Playwright auto-waits and explicit assertions.
