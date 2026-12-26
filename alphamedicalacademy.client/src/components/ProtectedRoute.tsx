import { Navigate, useLocation } from 'react-router-dom';
import type { ReactNode } from 'react';
import { useAuth } from '../features/auth/authContext';
import { getHomePathForRoles } from '../features/auth/roleHome';

export function ProtectedRoute({ children, roles, permissions }: { children: ReactNode; roles?: string[]; permissions?: string[] }) {
  const { user, isLoading } = useAuth();
  const location = useLocation();
  if (isLoading) return <div className="route-loading" role="status">Restoring your secure session…</div>;
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  const homePath = getHomePathForRoles(user.roles);
  if (roles?.length && !roles.some((role) => user.roles.includes(role))) {
    return <Navigate to={homePath} replace />;
  }
  if (permissions?.length && !permissions.some((permission) => user.permissions.includes(permission))) {
    return <Navigate to={homePath} replace />;
  }
  return children;
}
