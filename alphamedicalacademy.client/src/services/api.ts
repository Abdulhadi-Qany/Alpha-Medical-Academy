const apiBase = (import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '') || '/api/v1');
let accessToken: string | null = null;
let refreshRequest: Promise<AuthSession | null> | null = null;

export interface User {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  roles: string[];
  permissions: string[];
}

export interface AuthSession {
  accessToken: string;
  user: User;
}

export class ApiError extends Error {
  readonly status: number;

  constructor(message: string, status: number) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

export function setAccessToken(token: string | null): void {
  accessToken = token;
}

export function getAccessToken(): string | null {
  return accessToken;
}

export async function restoreSession(): Promise<AuthSession> {
  const session = await getRefreshedSession();
  if (!session) throw new ApiError('No active session was found.', 401);
  return session;
}

export async function apiRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  return request<T>(path, init, true);
}

async function request<T>(path: string, init: RequestInit, allowRefresh: boolean): Promise<T> {
  const headers = new Headers(init.headers);
  if (init.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`);
  }

  let response: Response;
  try {
    response = await fetch(`${apiBase}${path}`, {
      ...init,
      headers,
      credentials: 'include',
    });
  } catch {
    throw new ApiError('The academy service could not be reached. Check the server and try again.', 0);
  }

  if (response.status === 401 && allowRefresh && !path.startsWith('/auth/')) {
    const session = await getRefreshedSession();
    if (session) {
      setAccessToken(session.accessToken);
      return request<T>(path, init, false);
    }
    setAccessToken(null);
  }

  if (!response.ok) {
    throw new ApiError(await readErrorMessage(response), response.status);
  }
  if (response.status === 204) {
    return undefined as T;
  }
  return await response.json() as T;
}

async function getRefreshedSession(): Promise<AuthSession | null> {
  if (!refreshRequest) {
    refreshRequest = request<AuthSession>('/auth/refresh', { method: 'POST' }, false).catch((error: unknown) => {
      if (error instanceof ApiError && error.status === 401) {
        return null;
      }
      throw error;
    }).finally(() => {
      refreshRequest = null;
    });
  }
  return refreshRequest;
}

async function readErrorMessage(response: Response): Promise<string> {
  try {
    const body: unknown = await response.json();
    if (typeof body === 'object' && body !== null && 'title' in body && typeof body.title === 'string') {
      return body.title;
    }
    if (typeof body === 'object' && body !== null && 'errors' in body && typeof body.errors === 'object' && body.errors !== null) {
      const messages = Object.values(body.errors).flatMap((value) => Array.isArray(value) ? value : []);
      if (messages.length > 0) {
        return messages.join(' ');
      }
    }
  } catch {
    return `The request failed (${response.status}).`;
  }
  return `The request failed (${response.status}).`;
}
