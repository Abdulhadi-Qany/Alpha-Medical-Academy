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
