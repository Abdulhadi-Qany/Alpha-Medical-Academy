import { test, expect } from '@playwright/test';

// Browser-level authentication UI tests against the running SPA.
// Requires a seeded server with EmailDelivery configured for full login.

const STUDENT = { email: 'student@test.com', password: 'Password123!' };

test.describe('Authentication UI', () => {
    test('unauthenticated access to a protected route redirects to login', async ({ page }) => {
        await page.goto('/student');
        await expect(page).toHaveURL(/\/login$/);
    });

    test('invalid credentials show an error', async ({ page }) => {
        await page.goto('/login');
        await page.getByLabel('Email address').fill('nobody@test.com');
        await page.getByLabel('Password').fill('WrongPassword1!');
        await page.getByRole('button', { name: /sign in/i }).click();
        await expect(page.getByRole('alert')).toBeVisible();
    });

    test('valid student login reaches the dashboard', async ({ page }) => {
        await page.goto('/login');
        await page.getByLabel('Email address').fill(STUDENT.email);
        await page.getByLabel('Password').fill(STUDENT.password);
        await page.getByRole('button', { name: /sign in/i }).click();
        // On success the SPA navigates away from /login (to /student or the originating page).
        await expect(page).not.toHaveURL(/\/login$/);
    });
});