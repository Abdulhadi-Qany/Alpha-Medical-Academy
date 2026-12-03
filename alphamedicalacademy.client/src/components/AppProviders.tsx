import type { ReactNode } from 'react';
import { AuthProvider } from '../features/auth/AuthProvider';
import { NotificationProvider } from '../features/notifications/NotificationProvider';
import { ThemeProvider } from '../theme/ThemeProvider';
import { LanguageProvider } from '../i18n/LanguageContext';
import { ToastProvider } from './ui/ToastProvider';

export function AppProviders({ children }: { children: ReactNode }) {
  return (
    <ThemeProvider>
      <LanguageProvider>
        <ToastProvider>
          <AuthProvider>
            <NotificationProvider>{children}</NotificationProvider>
          </AuthProvider>
        </ToastProvider>
      </LanguageProvider>
    </ThemeProvider>
  );
}
