import { useEffect, useMemo, useState, type ReactNode } from 'react';
import { apiRequest, ApiError, restoreSession, setAccessToken, setCsrfToken, type AuthSession, type User } from '../../services/api';
import { AuthContext, type AuthContextValue } from './authContext';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [serviceError, setServiceError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    apiRequest<{ requestToken: string }>('/auth/csrf')
      .then((csrf) => {
        setCsrfToken(csrf.requestToken);
        return restoreSession();
      })
      .then((session) => {
        if (active) acceptSession(session, setUser);
      })
      .catch((error: unknown) => {
        if (active && !(error instanceof ApiError && error.status === 401)) {
          setServiceError(error instanceof Error ? error.message : 'Unable to restore your session.');
        }
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });
    return () => { active = false; };
  }, []);

  const value = useMemo<AuthContextValue>(() => ({
    user,
    isLoading,
    serviceError,
    async signIn(email, password, rememberMe = false) {
      setServiceError(null);
      const result = await apiRequest<AuthSession | { requiresTwoFactor: true }>('/auth/login', {
        method: 'POST',
        body: JSON.stringify({ email, password, rememberMe }),
      });
      if ('requiresTwoFactor' in result) return true;
      acceptSession(result, setUser);
      return false;
    },
    async completeMfaLogin(email, password, code, rememberMe = false) {
      setServiceError(null);
      const session = await apiRequest<AuthSession>('/auth/login/mfa', {
        method: 'POST',
        body: JSON.stringify({ email, password, code, rememberMe }),
      });
      acceptSession(session, setUser);
    },
    async updateProfile(firstName, lastName) {
      const updatedUser = await apiRequest<User>('/auth/profile', {
        method: 'PUT',
        body: JSON.stringify({ firstName, lastName }),
      });
      setUser(updatedUser);
    },
    async changePassword(currentPassword, newPassword) {
      await apiRequest<void>('/auth/change-password', {
        method: 'POST',
        body: JSON.stringify({ currentPassword, newPassword }),
      });
      setAccessToken(null);
      setUser(null);
    },
    async register(firstName, lastName, email, phoneNumber, password, confirmPassword, termsAccepted, country, timeZone, preferredLanguage) {
      setServiceError(null);
      await apiRequest<void>('/auth/register', {
        method: 'POST',
        body: JSON.stringify({ firstName, lastName, email, phoneNumber, password, confirmPassword, termsAccepted, country, timeZone, preferredLanguage }),
      });
    },
    async signOut() {
      try {
        await apiRequest<void>('/auth/logout', { method: 'POST' });
      } finally {
        setAccessToken(null);
        setUser(null);
      }
    },
  }), [isLoading, serviceError, user]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

function acceptSession(session: AuthSession, setUser: (user: User) => void): void {
  setAccessToken(session.accessToken);
  setUser(session.user);
}
