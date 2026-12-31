import { test, expect } from '@playwright/test';

const INSTRUCTOR = { email: 'instructor@test.com', password: 'Password123!' };

async function login(page) {
    await page.goto('/login');
    const main = page.locator('#main-content');
    await main.locator('input[type="email"]').fill(INSTRUCTOR.email);
    await main.locator('input[type="password"]').fill(INSTRUCTOR.password);
    await main.getByRole('button', { name: /sign in/i }).click();
    await page.waitForURL(/instructor\/dashboard/, { timeout: 15000 });
}

async function ensureTwoApprovedQuestions(page) {
    await page.goto('/instructor/question-bank');
    const approvedFilter = page.getByLabel('Approved');
    await approvedFilter.selectOption('true');
    await page.waitForTimeout(500);

    let count = await page.locator('table.instructor-table tbody tr').count();
    while (count < 2) {
        await approvedFilter.selectOption('true');
        await page.waitForTimeout(300);
        await page.locator('table.instructor-table tbody tr').first().getByRole('button', { name: 'Duplicate' }).click();
        await page.waitForTimeout(500);

        await approvedFilter.selectOption('false');
        await page.waitForTimeout(500);
        await page.locator('table.instructor-table tbody tr').first().getByRole('button', { name: 'Approve' }).click();
        await page.waitForTimeout(500);

        await approvedFilter.selectOption('true');
        await page.waitForTimeout(500);
        count = await page.locator('table.instructor-table tbody tr').count();
    }
}

test('quiz drag-and-drop reorder and preview', async ({ page }) => {
    await login(page);
    await ensureTwoApprovedQuestions(page);

    await page.goto('/instructor/quizzes');
    const courseSelect = page.locator('label.form-field').filter({ hasText: 'Course' }).locator('select');
    await expect(courseSelect).toBeVisible();
    await expect.poll(async () => courseSelect.locator('option').count()).toBeGreaterThan(1);
    await courseSelect.selectOption({ index: 1 });

    // Create a quiz.
    await page.getByRole('button', { name: 'Create Quiz' }).first().click();
    const title = `E2E Reorder Quiz ${Date.now()}`;
    await page.locator('label.form-field').filter({ hasText: /^Title$/ }).locator('input').fill(title);
    await page.locator('button[type="submit"]').click();
    await page.waitForTimeout(1000);

    // Open the new quiz and add two questions.
    await page.getByRole('button', { name: 'Manage' }).first().click();
    await page.waitForTimeout(1000);
    await page.getByRole('button', { name: 'Add Questions' }).click();
    await page.waitForTimeout(1000);

    await page.locator('table.instructor-table tbody tr').first().getByRole('button', { name: 'Add' }).click();
    await page.waitForTimeout(300);
    await page.getByRole('button', { name: 'Add to Quiz' }).click();
    await page.waitForTimeout(1000);

    await page.locator('table.instructor-table tbody tr').nth(1).getByRole('button', { name: 'Add' }).click();
    await page.waitForTimeout(300);
    await page.getByRole('button', { name: 'Add to Quiz' }).click();
    await page.waitForTimeout(1000);

    await page.getByRole('button', { name: 'Back to Quiz' }).click();
    await page.waitForTimeout(1000);

    const questionRows = page.locator('table.instructor-table tbody tr');
    await expect(questionRows).toHaveCount(2);

    // Drag-and-drop reorder triggers the reorder endpoint.
    const reorderResponse = page.waitForResponse((r) => r.url().includes('/reorder') && r.request().method() === 'PUT');
    await questionRows.nth(0).dragTo(questionRows.nth(1));
    await reorderResponse;

    // Preview modal opens and closes.
    await page.getByRole('button', { name: 'Preview' }).click();
    await expect(page.getByText('Time limit:')).toBeVisible();
    await page.getByRole('button', { name: 'Close' }).click();
});
