const apiBase = (import.meta.env.VITE_API_BASE_URL?.replace(/\/$/, '') || '/api/v1');
let accessToken: string | null = null;
let refreshRequest: Promise<AuthSession | null> | null = null;
let csrfToken: string | null = null;
let csrfRequest: Promise<string> | null = null;

export function setCsrfToken(token: string | null): void {
  csrfToken = token;
}

export interface User {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  roles: string[];
  permissions: string[];
  profileImageUrl?: string;
}

export interface AuthSession {
  accessToken: string;
  user: User;
}

export interface ApiErrorResponse {
  title: string;
  status: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export class ApiError extends Error {
  readonly status: number;
  readonly response?: ApiErrorResponse;
  readonly traceId?: string;

  constructor(message: string, status: number, response?: ApiErrorResponse) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.response = response;
    this.traceId = response?.traceId;
  }

  static fromResponse(response: Response, errorData: ApiErrorResponse): ApiError {
    return new ApiError(errorData.title || `Request failed with status ${response.status}`, response.status, errorData);
  }

  isNetworkError(): boolean {
    return this.status === 0;
  }

  isUnauthorized(): boolean {
    return this.status === 401;
  }

  isForbidden(): boolean {
    return this.status === 403;
  }

  isNotFound(): boolean {
    return this.status === 404;
  }

  isValidationError(): boolean {
    return this.status === 400 && !!this.response?.errors;
  }

  getValidationErrors(): Record<string, string[]> {
    return this.response?.errors || {};
  }

  getFirstValidationError(): string {
    const errors = this.getValidationErrors();
    const firstKey = Object.keys(errors)[0];
    return firstKey ? errors[firstKey][0] : this.message;
  }
}

export interface PaginationParams {
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortOrder?: 'asc' | 'desc';
  search?: string;
}

export interface PaginatedResponse<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface ApiResponse<T> {
  data: T;
  meta?: {
    traceId: string;
    timestamp: string;
  };
}

export function setAccessToken(token: string | null): void {
  csrfToken = null;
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

export async function apiRequestRaw(path: string, init: RequestInit = {}): Promise<Response> {
  return requestRaw(path, init, true);
}

export async function apiRequestPaginated<T>(
  path: string,
  params: PaginationParams = {},
  init: RequestInit = {}
): Promise<PaginatedResponse<T>> {
  const searchParams = new URLSearchParams();
  if (params.page) searchParams.set('page', params.page.toString());
  if (params.pageSize) searchParams.set('pageSize', params.pageSize.toString());
  if (params.sortBy) searchParams.set('sortBy', params.sortBy);
  if (params.sortOrder) searchParams.set('sortOrder', params.sortOrder);
  if (params.search) searchParams.set('search', params.search);

  const queryString = searchParams.toString();
  const fullPath = queryString ? `${path}?${queryString}` : path;

  return apiRequest<PaginatedResponse<T>>(fullPath, init);
}

async function request<T>(path: string, init: RequestInit, allowRefresh: boolean): Promise<T> {
  const response = await requestRaw(path, init, allowRefresh);

  if (response.status === 204) {
    return undefined as T;
  }

  const data = await response.json();
  return data as T;
}

async function requestRaw(path: string, init: RequestInit, allowRefresh: boolean, retriedCsrf = false): Promise<Response> {
  const headers = new Headers(init.headers);
  if (init.body && !(init.body instanceof FormData) && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`);
  }
  headers.set('Accept', 'application/json');

  const method = (init.method ?? 'GET').toUpperCase();
  const isUnsafe = method !== 'GET' && method !== 'HEAD' && method !== 'OPTIONS';
  if (path.startsWith('/auth/') && isUnsafe && !headers.has('X-CSRF-TOKEN')) {
    headers.set('X-CSRF-TOKEN', await getCsrfToken(retriedCsrf));
  }

  let response: Response;
  try {
    response = await fetch(`${apiBase}${path}`, {
      ...init,
      headers,
      credentials: 'include',
    });
  } catch (error) {
    throw new ApiError('The academy service could not be reached. Check the server and try again.', 0);
  }

  if (response.status === 403 && !retriedCsrf && isUnsafe && path.startsWith('/auth/')) {
    const errorData = await readErrorResponse(response.clone());
    if ((errorData.title ?? '').toLowerCase().includes('security token')) {
      return requestRaw(path, init, allowRefresh, true);
    }
  }

  if (response.status === 401 && allowRefresh && !path.startsWith('/auth/')) {
    const session = await getRefreshedSession();
    if (session) {
      setAccessToken(session.accessToken);
      return requestRaw(path, init, false, retriedCsrf);
    }
    setAccessToken(null);
  }

  if (!response.ok) {
    const errorData = await readErrorResponse(response);
    throw ApiError.fromResponse(response, errorData);
  }

  return response;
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

function getCsrfToken(force = false): Promise<string> {
  if (force) csrfToken = null;
  if (csrfToken) return Promise.resolve(csrfToken);
  if (!csrfRequest) {
    const headers: Record<string, string> = { Accept: 'application/json' };
    if (accessToken) headers.Authorization = `Bearer ${accessToken}`;
    csrfRequest = fetch(`${apiBase}/auth/csrf`, {
      headers,
      credentials: 'include',
    })
      .then(async (response) => {
        if (!response.ok) {
          throw ApiError.fromResponse(response, await readErrorResponse(response));
        }
        const data = (await response.json()) as { requestToken?: string };
        csrfToken = data.requestToken ?? '';
        return csrfToken;
      })
      .finally(() => {
        csrfRequest = null;
      });
  }
  return csrfRequest;
}

async function readErrorResponse(response: Response): Promise<ApiErrorResponse> {
  try {
    const body = await response.json();
    return {
      title: body.title || `Request failed with status ${response.status}`,
      status: response.status,
      detail: body.detail,
      instance: body.instance,
      traceId: body.traceId,
      errors: body.errors,
    };
  } catch {
    return {
      title: `Request failed with status ${response.status}`,
      status: response.status,
    };
  }
}

// Helper functions for common HTTP methods
export const api = {
  get: <T>(path: string, init?: RequestInit) => apiRequest<T>(path, { ...init, method: 'GET' }),
  post: <T>(path: string, body: unknown, init?: RequestInit) =>
    apiRequest<T>(path, { ...init, method: 'POST', body: JSON.stringify(body) }),
  put: <T>(path: string, body: unknown, init?: RequestInit) =>
    apiRequest<T>(path, { ...init, method: 'PUT', body: JSON.stringify(body) }),
  patch: <T>(path: string, body: unknown, init?: RequestInit) =>
    apiRequest<T>(path, { ...init, method: 'PATCH', body: JSON.stringify(body) }),
  delete: <T>(path: string, init?: RequestInit) => apiRequest<T>(path, { ...init, method: 'DELETE' }),

  getPaginated: <T>(path: string, params?: PaginationParams) => apiRequestPaginated<T>(path, params),
  postPaginated: <T>(path: string, body: unknown, params?: PaginationParams) =>
    apiRequestPaginated<T>(path, params, { method: 'POST', body: JSON.stringify(body) }),
};

export function buildQueryString(params: Record<string, unknown>): string {
  const searchParams = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') {
      if (Array.isArray(value)) {
        value.forEach((v) => searchParams.append(key, String(v)));
      } else {
        searchParams.set(key, String(value));
      }
    }
  });
  return searchParams.toString();
}

export function createApiUrl(path: string, params?: Record<string, unknown>): string {
  const queryString = params ? buildQueryString(params) : '';
  return queryString ? `${apiBase}${path}?${queryString}` : `${apiBase}${path}`;
}