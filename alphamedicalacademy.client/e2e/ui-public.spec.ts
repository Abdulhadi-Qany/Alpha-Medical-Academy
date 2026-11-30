import { test, expect } from '@playwright/test';

// Browser-level UI tests for public pages (no authentication required).
// Requires the SPA served at <base>/client (server running, default http://localhost:5294/client).

test.describe('Public UI', () => {
    test('home page renders the academy brand', async ({ page }) => {
        await page.goto('/');
        await expect(page).toHaveTitle(/Alpha Medical Academy/i);
        await expect(page.locator('body')).toBeVisible();
    });

    test('navigation exposes key public links', async ({ page }) => {
        await page.goto('/');
        // The public layout renders anchor links to courses/about/etc.
        const links = page.locator('a[href]');
        await expect(links.first()).toBeVisible();
        const hrefs = await links.evaluateAll((nodes) => nodes.map((n) => (n as HTMLAnchorElement).getAttribute('href') ?? ''));
        expect(hrefs.some((href) => href.includes('courses'))).toBeTruthy();
    });

    test('login page shows the sign-in form', async ({ page }) => {
        await page.goto('/login');
        await expect(page.getByRole('button', { name: /sign in/i }).first()).toBeVisible();
    });
});