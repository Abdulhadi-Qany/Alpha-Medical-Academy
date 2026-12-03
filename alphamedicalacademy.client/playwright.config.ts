import { defineConfig, devices } from '@playwright/test';

// End-to-end tests run against a live, seeded server (default http://localhost:5294).
// Seeded users:
//   student@test.com / Password123!  (Student)
//   admin@test.com   / Password123!  (SuperAdministrator)
// For the registration workflow, configure EmailDelivery (otherwise /auth/register returns 503).
//
// Projects:
//   - api: API workflow tests (request fixture, no browser needed).
//   - ui:  Browser UI tests against the SPA served at <base>/client.
//
// Install browsers once: npx playwright install chromium
export default defineConfig({
    testDir: './e2e',
    fullyParallel: false,
    workers: 1,
    timeout: 60_000,
    expect: { timeout: 10_000 },
    reporter: [['list']],
    use: {
        trace: 'on-first-retry',
    },
    projects: [
        {
            name: 'api',
            use: { ...devices['Desktop Chrome'], baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5294' },
            testMatch: /workflows\.spec\.ts/,
        },
        {
            name: 'ai-api',
            use: { ...devices['Desktop Chrome'], baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5294' },
            testMatch: /ai-workflows\.spec\.ts/,
        },
        {
            name: 'ui',
            use: { ...devices['Desktop Chrome'], baseURL: process.env.E2E_UI_BASE_URL ?? 'http://localhost:5294/client' },
            testMatch: /ui-.*\.spec\.ts/,
        },
    ],
});