import { test, expect } from '@playwright/test';

async function login(page, email, password) {
  await page.goto('/login');
  const main = page.locator('#main-content');
  await main.locator('input[type="email"]').fill(email);
  await main.locator('input[type="password"]').fill(password);
  await main.getByRole('button', { name: /sign in/i }).click();
  await page.waitForURL(/instructor\/dashboard/, { timeout: 15000 });
}

test('instructor notifications smoke', async ({ page }) => {
  await login(page, 'instructor@test.com', 'Password123!');
  await page.goto('/instructor/notifications');
  await expect(page.getByRole('heading', { name: 'Notifications' })).toBeVisible();
  await page.screenshot({ path: process.env.TEMP + '/instructor-notifications.png', fullPage: true });
});
