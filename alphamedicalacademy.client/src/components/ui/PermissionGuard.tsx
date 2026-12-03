import { type ReactNode, useMemo, useCallback } from 'react';
import { Navigate, useLocation, Outlet } from 'react-router-dom';
import { useAuth } from '../../features/auth/authContext';
import { useTranslation } from '../../i18n/LanguageContext';
import { Alert } from './Alert';

interface ProtectedRouteProps {
  children?: ReactNode;
  roles?: string[];
  permissions?: string[];
  requireAllPermissions?: boolean;
  fallback?: ReactNode;
  redirectTo?: string;
}

interface PermissionGuardProps {
  permissions: string[];
  requireAll?: boolean;
  children: ReactNode;
  fallback?: ReactNode;
}

interface RoleGuardProps {
  roles: string[];
  children: ReactNode;
  fallback?: ReactNode;
}

export function ProtectedRoute({
  children,
  roles = [],
  permissions = [],
  requireAllPermissions = false,
  fallback,
  redirectTo = '/login',
}: ProtectedRouteProps) {
  const { user, isLoading } = useAuth();
  const { t } = useTranslation();
  const location = useLocation();

  const isAuthenticated = !!user;

  const hasRole = useMemo(() => {
    if (roles.length === 0) return true;
    return user?.roles?.some((role) => roles.includes(role)) ?? false;
  }, [user?.roles, roles]);

  const hasPermissions = useMemo(() => {
    if (permissions.length === 0) return true;
    if (requireAllPermissions) {
      return permissions.every((perm) => user?.permissions?.includes(perm) ?? false);
    }
    return permissions.some((perm) => user?.permissions?.includes(perm) ?? false);
  }, [user?.permissions, permissions, requireAllPermissions]);

  if (isLoading) {
    return (
      <div className="min-h-[200px] flex items-center justify-center" role="status" aria-live="polite">
        <div className="flex flex-col items-center gap-3">
          <svg className="animate-spin h-8 w-8 text-brand-primary" viewBox="0 0 24 24" aria-hidden="true">
            <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" fill="none" />
            <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z" />
          </svg>
          <span className="text-text-tertiary">{t('common.loading')}</span>
        </div>
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to={redirectTo} state={{ from: location }} replace />;
  }

  if (!hasRole || !hasPermissions) {
    if (fallback) {
      return <>{fallback}</>;
    }
    return (
      <div className="min-h-[400px] flex items-center justify-center p-6" role="alert">
        <Alert variant="error" title={t('errors.forbidden')}>
          <p>{t('errors.unauthorized')}</p>
          <p className="mt-2 text-sm text-text-tertiary">
            {t('common.required')}:
            <ul className="list-disc list-inside mt-2 space-y-1">
              {roles.map((r) => <li key={r}>{r}</li>)}
              {permissions.map((p) => <li key={p}>{p}</li>)}
            </ul>
          </p>
        </Alert>
      </div>
    );
  }

  return children ? <>{children}</> : <Outlet />;
}

interface PermissionGuardProps {
  permissions: string[];
  requireAll?: boolean;
  children: ReactNode;
  fallback?: ReactNode;
}

export function PermissionGuard({ permissions, requireAll = false, children, fallback }: PermissionGuardProps) {
  const { user } = useAuth();

  const hasPermissions = useMemo(() => {
    if (requireAll) {
      return permissions.every((perm) => user?.permissions?.includes(perm) ?? false);
    }
    return permissions.some((perm) => user?.permissions?.includes(perm) ?? false);
  }, [user?.permissions, permissions, requireAll]);

  if (!hasPermissions) {
    return fallback ?? null;
  }

  return <>{children}</>;
}

interface RoleGuardProps {
  roles: string[];
  children: ReactNode;
  fallback?: ReactNode;
}

export function RoleGuard({ roles, children, fallback }: RoleGuardProps) {
  const { user } = useAuth();

  const hasRole = useMemo(() => {
    return roles.some((role) => user?.roles?.includes(role) ?? false);
  }, [user?.roles, roles]);

  if (!hasRole) {
    return fallback ?? null;
  }

  return <>{children}</>;
}

export function usePermissions() {
  const { user } = useAuth();

  const hasPermission = useCallback(
    (permission: string) => user?.permissions?.includes(permission) ?? false,
    [user?.permissions]
  );

  const hasAnyPermission = useCallback(
    (permissions: string[]) => permissions.some((p) => user?.permissions?.includes(p) ?? false),
    [user?.permissions]
  );

  const hasAllPermissions = useCallback(
    (permissions: string[]) => permissions.every((p) => user?.permissions?.includes(p) ?? false),
    [user?.permissions]
  );

  const hasRole = useCallback(
    (role: string) => user?.roles?.includes(role) ?? false,
    [user?.roles]
  );

  const hasAnyRole = useCallback(
    (roles: string[]) => roles.some((r) => user?.roles?.includes(r) ?? false),
    [user?.roles]
  );

  return {
    hasPermission,
    hasAnyPermission,
    hasAllPermissions,
    hasRole,
    hasAnyRole,
    permissions: user?.permissions ?? [],
    roles: user?.roles ?? [],
  };
}

export type { ProtectedRouteProps, PermissionGuardProps, RoleGuardProps };