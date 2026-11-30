import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { apiRequest, ApiError, getAccessToken, setAccessToken } from './api';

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