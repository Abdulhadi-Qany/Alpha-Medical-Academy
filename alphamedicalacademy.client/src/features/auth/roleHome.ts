import type { User } from '../../services/api';

export const ROLE_HOME_PATHS = {
  SuperAdministrator: '/admin/dashboard',
  Instructor: '/instructor/dashboard',
  Student: '/student',
} as const;

export function getHomePathForRoles(roles?: readonly string[] | null): string {
  if (roles?.includes('SuperAdministrator')) return ROLE_HOME_PATHS.SuperAdministrator;
  if (roles?.includes('Instructor')) return ROLE_HOME_PATHS.Instructor;
  return ROLE_HOME_PATHS.Student;
}

export function getHomePathForUser(user: Pick<User, 'roles'> | null | undefined): string {
  return getHomePathForRoles(user?.roles);
}

function toPath(from: unknown): string | null {
  if (typeof from === 'string') return from;
  if (from && typeof from === 'object') {
    const location = from as { pathname?: unknown; search?: unknown; hash?: unknown };
    if (typeof location.pathname === 'string') {
      const search = typeof location.search === 'string' ? location.search : '';
      const hash = typeof location.hash === 'string' ? location.hash : '';
      return `${location.pathname}${search}${hash}`;
    }
  }
  return null;
}

function isPathOrChild(path: string, prefix: string): boolean {
  return path === prefix || path.startsWith(`${prefix}/`);
}

/**
 * Picks the page to open after sign-in.
 * A saved return path is used only when it belongs to the user's own workspace.
 * Otherwise the user goes to the home page for their role.
 */
export function getReturnPathForRoles(roles: readonly string[] | null | undefined, from: unknown): string {
  const home = getHomePathForRoles(roles);
  const raw = toPath(from);
  if (!raw || !raw.startsWith('/') || raw.startsWith('//')) return home;
  const path = raw.split(/[?#]/)[0];
  if (path === '/login' || path === '/register') return home;
  if (roles?.includes('SuperAdministrator')) {
    return isPathOrChild(path, '/admin') ? raw : home;
  }
  if (roles?.includes('Instructor')) {
    return isPathOrChild(path, '/instructor') ? raw : home;
  }
  if (isPathOrChild(path, '/admin') || isPathOrChild(path, '/instructor')) return home;
  return raw;
}
