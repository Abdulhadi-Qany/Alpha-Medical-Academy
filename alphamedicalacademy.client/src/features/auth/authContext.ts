import { createContext, useContext } from 'react';
import type { User } from '../../services/api';

export interface AuthContextValue {
  user: User | null;
  isLoading: boolean;
  serviceError: string | null;
  signIn: (email: string, password: string, rememberMe?: boolean) => Promise<boolean>;
  completeMfaLogin: (email: string, password: string, code: string, rememberMe?: boolean) => Promise<void>;
  updateProfile: (firstName: string, lastName: string) => Promise<void>;
  changePassword: (currentPassword: string, newPassword: string) => Promise<void>;
  register: (firstName: string, lastName: string, email: string, phoneNumber: string | null, password: string, confirmPassword: string, termsAccepted: boolean, country?: string | null, timeZone?: string | null, preferredLanguage?: string) => Promise<void>;
  signOut: () => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used within AuthProvider.');
  return context;
}
