import { test, expect, type Page } from '@playwright/test';

const STUDENT = { email: 'student@test.com', password: 'Password123!' };

async function loginAsStudent(page: Page) {
    await page.goto('/login');
    const main = page.locator('#main-content');
    await main.locator('input[type="email"]').fill(STUDENT.email);
    await main.locator('input[type="password"]').fill(STUDENT.password);
    await main.getByRole('button', { name: /sign in/i }).click();
    await expect(page).toHaveURL(/\/student$/);
    await expect(page.locator('.student-dashboard-shell')).toBeVisible();
}

test.describe('Student dashboard redesign', () => {
    test('shows grouped navigation, topbar shortcuts, authenticated search and new student pages', async ({ page }) => {
        await loginAsStudent(page);

        await expect(page.locator('.dashboard-hero-art img')).toHaveAttribute('src', '/images/student-learning-hero.png');
        await expect(page.locator('.dashboard-kpi-grid')).toBeVisible();

        const sidebar = page.getByRole('complementary', { name: 'Student portal navigation' });
        for (const group of ['Learning', 'Academic activities', 'Communication', 'Account']) {
            await expect(sidebar.getByText(group, { exact: true })).toBeVisible();
        }
        await expect(sidebar.getByRole('link', { name: 'Certificates' })).toHaveAttribute('href', '/student/certificates');
        await expect(sidebar.getByRole('link', { name: 'Announcements' })).toHaveAttribute('href', '/student/announcements');
        await expect(sidebar.getByRole('button', { name: 'Sign out' })).toBeVisible();

        await expect(page.getByRole('link', { name: 'Open messages' })).toHaveAttribute('href', '/messages');
        await expect(page.getByRole('link', { name: 'Open help and support' })).toHaveAttribute('href', '/faq');
        await expect(page.getByLabel('Theme preference')).toBeVisible();

        await page.getByRole('button', { name: 'Open profile menu' }).click();
        await expect(page.getByRole('menuitem', { name: 'View profile' })).toHaveAttribute('href', '/student/account');
        await expect(page.getByRole('menuitem', { name: 'Account settings' })).toBeVisible();
        await expect(page.getByRole('menuitem', { name: 'Preferences' })).toBeVisible();
        await expect(page.getByRole('menuitem', { name: 'Sign out' })).toBeVisible();
        await page.keyboard.press('Escape');

        const searchResponsePromise = page.waitForResponse((response) =>
            response.url().includes('/api/v1/search?') && response.request().method() === 'GET');
        await page.getByLabel('Search courses, lessons, assignments, and resources').fill('anatomy');
        const searchResponse = await searchResponsePromise;
        expect(searchResponse.status()).toBe(200);
        await expect(page.locator('#search-results')).toBeVisible();
        await page.keyboard.press('Escape');

        await sidebar.getByRole('link', { name: 'Certificates' }).click();
        await expect(page).toHaveURL(/\/student\/certificates$/);
        await expect(page.getByRole('heading', { name: 'My certificates', level: 1 })).toBeVisible();

        await sidebar.getByRole('link', { name: 'Announcements' }).click();
        await expect(page).toHaveURL(/\/student\/announcements$/);
        await expect(page.getByRole('heading', { name: 'Announcements', level: 1 })).toBeVisible();
    });

    test('has no horizontal overflow at 1920, 1440, 1024, 768, 390 and 360 widths', async ({ page }) => {
        await loginAsStudent(page);
        const viewports = [
            { width: 1920, height: 1080 },
            { width: 1440, height: 900 },
            { width: 1024, height: 768 },
            { width: 768, height: 1024 },
            { width: 390, height: 844 },
            { width: 360, height: 800 },
        ];
        for (const viewport of viewports) {
            await page.setViewportSize(viewport);
            await expect(page.locator('.dashboard-hero-art img')).toBeVisible();
            const sizes = await page.evaluate(() => ({
                scrollWidth: document.documentElement.scrollWidth,
                clientWidth: document.documentElement.clientWidth,
                bodyScrollWidth: document.body.scrollWidth,
            }));
            expect(sizes.scrollWidth, `${viewport.width}px page scrollWidth`).toBeLessThanOrEqual(sizes.clientWidth + 1);
            expect(sizes.bodyScrollWidth, `${viewport.width}px body scrollWidth`).toBeLessThanOrEqual(sizes.clientWidth + 1);
            await page.screenshot({ path: `${process.env.TEMP ?? '/tmp'}/student-dashboard-${viewport.width}.png` });
        }
    });

    test('supports RTL Dari layout and dark theme on a mobile viewport', async ({ page }) => {
        await loginAsStudent(page);
        await page.setViewportSize({ width: 390, height: 844 });

        await page.getByRole('button', { name: 'Open navigation menu' }).click();
        const drawer = page.locator('#mobile-drawer');
        await expect(drawer).toHaveClass(/mobile-open/);
        await expect(drawer.getByText('Student workspace')).toBeVisible();
        await expect(drawer.getByRole('button', { name: 'Sign out' })).toBeVisible();
        await page.keyboard.press('Escape');

        await page.getByRole('button', { name: 'Select language' }).click();
        await page.getByRole('menuitem', { name: /دری/ }).click();
        await expect(page.locator('html')).toHaveAttribute('dir', 'rtl');
        await expect(page.getByPlaceholder('جستجو در دوره‌ها و منابع یادگیری شما…')).toBeVisible();
        await expect(page.getByRole('link', { name: 'داشبورد' })).toBeVisible();

        const rtlSizes = await page.evaluate(() => ({
            scrollWidth: document.documentElement.scrollWidth,
            clientWidth: document.documentElement.clientWidth,
        }));
        expect(rtlSizes.scrollWidth).toBeLessThanOrEqual(rtlSizes.clientWidth + 1);

        await page.getByLabel('ترجیح پوسته').selectOption('dark');
        await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
        await page.screenshot({ path: `${process.env.TEMP ?? '/tmp'}/student-dashboard-390-rtl-dark.png` });
    });
});
