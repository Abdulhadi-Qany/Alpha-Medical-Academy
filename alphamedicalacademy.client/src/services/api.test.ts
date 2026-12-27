import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { apiRequest, ApiError, getAccessToken, setAccessToken } from './api';

function jsonResponse(body: unknown, status = 200): Response {
    return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

describe('apiRequest', () => {
    beforeEach(() => {
        setAccessToken(null);
        vi.restoreAllMocks();
    });

    afterEach(() => {
        vi.unstubAllGlobals();
    });

    it('sends JSON content-type and bearer token and returns parsed body', async () => {
        setAccessToken('token-123');
        const fetchMock = vi.fn().mockResolvedValue(
            new Response(JSON.stringify({ ok: true }), { status: 200, headers: { 'Content-Type': 'application/json' } }),
        );
        vi.stubGlobal('fetch', fetchMock);

        const result = await apiRequest<{ ok: boolean }>('/courses', { method: 'POST', body: '{}' });

        expect(result).toEqual({ ok: true });
        const [, init] = fetchMock.mock.calls[0];
        const headers = init.headers as Headers;
        expect(headers.get('Authorization')).toBe('Bearer token-123');
        expect(headers.get('Content-Type')).toBe('application/json');
    });

    it('returns undefined for 204 responses', async () => {
        vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })));
        const result = await apiRequest<void>('/x', { method: 'DELETE' });
        expect(result).toBeUndefined();
    });

    it('throws ApiError with server title on failure', async () => {
        vi.stubGlobal('fetch', vi.fn().mockResolvedValue(
            new Response(JSON.stringify({ title: 'Bad request' }), { status: 400, headers: { 'Content-Type': 'application/json' } }),
        ));

        await expect(apiRequest('/x')).rejects.toMatchObject({ name: 'ApiError', status: 400, message: 'Bad request' });
    });

    it('throws ApiError status 0 when the network is unreachable', async () => {
        vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('network')));
        await expect(apiRequest('/x')).rejects.toBeInstanceOf(ApiError);
    });

    it('exposes the current access token', () => {
        expect(getAccessToken()).toBeNull();
        setAccessToken('abc');
        expect(getAccessToken()).toBe('abc');
    });
});

describe('sign-out security token', () => {
    beforeEach(() => {
        setAccessToken(null);
        vi.restoreAllMocks();
    });

    afterEach(() => {
        vi.unstubAllGlobals();
    });

    it('fetches the CSRF token with the current bearer token and sends it on sign-out', async () => {
        setAccessToken('session-token');
        const fetchMock = vi.fn()
            .mockResolvedValueOnce(jsonResponse({ requestToken: 'csrf-session' }))
            .mockResolvedValueOnce(new Response(null, { status: 204 }));
        vi.stubGlobal('fetch', fetchMock);

        await apiRequest<void>('/auth/logout', { method: 'POST' });

        expect(fetchMock).toHaveBeenCalledTimes(2);
        expect(String(fetchMock.mock.calls[0][0])).toContain('/auth/csrf');
        expect((fetchMock.mock.calls[0][1].headers as Record<string, string>).Authorization).toBe('Bearer session-token');
        expect(String(fetchMock.mock.calls[1][0])).toContain('/auth/logout');
        const logoutHeaders = fetchMock.mock.calls[1][1].headers as Headers;
        expect(logoutHeaders.get('Authorization')).toBe('Bearer session-token');
        expect(logoutHeaders.get('X-CSRF-TOKEN')).toBe('csrf-session');
    });

    it('refreshes the CSRF token and retries sign-out once after a security-token 403', async () => {
        setAccessToken('session-token');
        const fetchMock = vi.fn()
            .mockResolvedValueOnce(jsonResponse({ requestToken: 'csrf-stale' }))
            .mockResolvedValueOnce(jsonResponse({ status: 403, title: 'The security token is missing or invalid.' }, 403))
            .mockResolvedValueOnce(jsonResponse({ requestToken: 'csrf-fresh' }))
            .mockResolvedValueOnce(new Response(null, { status: 204 }));
        vi.stubGlobal('fetch', fetchMock);

        await apiRequest<void>('/auth/logout', { method: 'POST' });

        expect(fetchMock).toHaveBeenCalledTimes(4);
        expect(String(fetchMock.mock.calls[2][0])).toContain('/auth/csrf');
        expect((fetchMock.mock.calls[2][1].headers as Record<string, string>).Authorization).toBe('Bearer session-token');
        const retryHeaders = fetchMock.mock.calls[3][1].headers as Headers;
        expect(retryHeaders.get('X-CSRF-TOKEN')).toBe('csrf-fresh');
    });

    it('fetches a fresh CSRF token after the access token changes', async () => {
        setAccessToken('token-a');
        const fetchMock = vi.fn()
            .mockResolvedValueOnce(jsonResponse({ requestToken: 'csrf-a' }))
            .mockResolvedValueOnce(new Response(null, { status: 204 }))
            .mockResolvedValueOnce(jsonResponse({ requestToken: 'csrf-b' }))
            .mockResolvedValueOnce(new Response(null, { status: 204 }));
        vi.stubGlobal('fetch', fetchMock);

        await apiRequest<void>('/auth/change-password', { method: 'POST', body: '{}' });
        setAccessToken('token-b');
        await apiRequest<void>('/auth/change-password', { method: 'POST', body: '{}' });

        expect(fetchMock).toHaveBeenCalledTimes(4);
        expect((fetchMock.mock.calls[2][1].headers as Record<string, string>).Authorization).toBe('Bearer token-b');
        expect((fetchMock.mock.calls[3][1].headers as Headers).get('X-CSRF-TOKEN')).toBe('csrf-b');
    });
});