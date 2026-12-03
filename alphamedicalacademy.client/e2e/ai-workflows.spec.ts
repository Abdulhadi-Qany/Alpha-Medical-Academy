import { test, expect, type APIRequestContext } from '@playwright/test';

// AI workflow E2E tests - runs against a live, seeded server with heuristic AI provider.

const STUDENT = { email: 'student@test.com', password: 'Password123!' };
const ADMIN = { email: 'admin@test.com', password: 'Password123!' };

async function login(request: APIRequestContext, email: string, password: string): Promise<string> {
    const response = await request.post('/api/v1/auth/login', { data: { email, password, rememberMe: false } });
    expect(response.ok(), `login failed for ${email}: ${response.status()}`).toBeTruthy();
    const body = await response.json();
    const token = body.accessToken as string;
    expect(token).toBeTruthy();
    return token;
}

function auth(token: string): Record<string, string> {
    return { Authorization: `Bearer ${token}` };
}

test.describe('AI Assistant Workflows', () => {
    test('AI availability endpoint returns features', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.get('/api/v1/ai/availability', { headers: auth(token) });
        expect(response.ok()).toBeTruthy();

        const body = await response.json();
        expect(body.features).toBeDefined();
        expect(Array.isArray(body.features)).toBeTruthy();
        expect(body.features.length).toBeGreaterThan(0);

        // Verify expected features exist
        const featureKeys = body.features.map((f: any) => f.key);
        expect(featureKeys).toContain('ai.feature.quiz');
        expect(featureKeys).toContain('ai.feature.lessonSummary');
        expect(featureKeys).toContain('ai.feature.examPrep');
        expect(featureKeys).toContain('ai.feature.courseQa');
    });

    test('AI generate - quiz generation works', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/ai.feature.quiz', {
            headers: auth(token),
            data: { prompt: 'Create a quiz about cardiology', context: 'Cardiology module, week 3' }
        });
        expect(response.ok()).toBeTruthy();

        const body = await response.json();
        expect(body.result).toBeDefined();
        expect(typeof body.result).toBe('string');
        expect(body.result.length).toBeGreaterThan(0);
    });

    test('AI generate - lesson summary works', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/ai.feature.lessonSummary', {
            headers: auth(token),
            data: { prompt: 'Summarize this lesson', context: 'Introduction to Anatomy, Chapter 1' }
        });
        expect(response.ok()).toBeTruthy();

        const body = await response.json();
        expect(body.result).toBeDefined();
    });

    test('AI generate - exam prep works', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/ai.feature.examPrep', {
            headers: auth(token),
            data: { prompt: 'Prepare me for the cardiology exam', context: 'Cardiology final exam' }
        });
        expect(response.ok()).toBeTruthy();

        const body = await response.json();
        expect(body.result).toBeDefined();
    });

    test('AI generate - diff explain works', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/ai.feature.diffExplain', {
            headers: auth(token),
            data: { prompt: 'Explain the difference', context: 'Old: Systolic pressure. New: Diastolic pressure.' }
        });
        expect(response.ok()).toBeTruthy();

        const body = await response.json();
        expect(body.result).toBeDefined();
    });

    test('AI generate - study plan works', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/ai.feature.studyPlan', {
            headers: auth(token),
            data: { prompt: 'Create a 2-week study plan', context: 'Medical biochemistry course' }
        });
        expect(response.ok()).toBeTruthy();

        const body = await response.json();
        expect(body.result).toBeDefined();
    });

    test('AI generate - clinical reasoning works', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/ai.feature.clinicalReasoning', {
            headers: auth(token),
            data: { prompt: 'Diagnose this case', context: 'Patient presents with chest pain, ST elevation on ECG' }
        });
        expect(response.ok()).toBeTruthy();

        const body = await response.json();
        expect(body.result).toBeDefined();
    });

    test('AI Course Q&A - search across course content', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/course-qa', {
            headers: auth(token),
            data: { question: 'What is the treatment for myocardial infarction?', maxResults: 5 }
        });
        expect(response.ok()).toBeTruthy();

        const body = await response.json();
        expect(body.answer).toBeDefined();
        expect(body.sources).toBeDefined();
        expect(Array.isArray(body.sources)).toBeTruthy();
        expect(body.totalMatches).toBeDefined();
        expect(typeof body.totalMatches).toBe('number');
    });

    test('AI Course Q&A - requires authentication', async ({ request }) => {
        const response = await request.post('/api/v1/ai/course-qa', {
            data: { question: 'Test question', maxResults: 5 }
        });
        expect(response.status()).toBe(401);
    });

    test('AI Course Q&A - validates question parameter', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/course-qa', {
            headers: auth(token),
            data: { question: '', maxResults: 5 }
        });
        expect(response.status()).toBe(400);
    });

    test('AI admin usage endpoint - requires SuperAdministrator role', async ({ request }) => {
        const adminToken = await login(request, ADMIN.email, ADMIN.password);
        const response = await request.get('/api/v1/ai/admin/usage?take=10', { headers: auth(adminToken) });
        // Admin (not SuperAdministrator) should be forbidden
        expect(response.status()).toBe(403);
    });

    test('AI admin availability update - requires SuperAdministrator role', async ({ request }) => {
        const adminToken = await login(request, ADMIN.email, ADMIN.password);
        const response = await request.put('/api/v1/ai/admin/availability', {
            headers: auth(adminToken),
            data: { 'ai.feature.quiz': false }
        });
        // Admin (not SuperAdministrator) should be forbidden
        expect(response.status()).toBe(403);
    });

    test('AI disabled feature returns 503', async ({ request }) => {
        const token = await login(request, STUDENT.email, STUDENT.password);
        const response = await request.post('/api/v1/ai/ai.feature.nonexistent', {
            headers: auth(token),
            data: { prompt: 'Test' }
        });
        expect(response.status()).toBe(503);
    });
});