import { lazy } from 'react';

export const SettingsOverviewPage = lazy(() => import('./pages/SettingsOverviewPage').then(m => ({ default: m.SettingsOverviewPage })));
export const PersonalInformationSettingsPage = lazy(() => import('./pages/PersonalInformationSettingsPage').then(m => ({ default: m.PersonalInformationSettingsPage })));
export const AccountPreferencesPage = lazy(() => import('./pages/AccountPreferencesPage').then(m => ({ default: m.AccountPreferencesPage })));
export const AppearanceSettingsPage = lazy(() => import('./pages/AppearanceSettingsPage').then(m => ({ default: m.AppearanceSettingsPage })));
export const LanguageSettingsPage = lazy(() => import('./pages/LanguageSettingsPage').then(m => ({ default: m.LanguageSettingsPage })));
export const NotificationSettingsPage = lazy(() => import('./pages/NotificationSettingsPage').then(m => ({ default: m.NotificationSettingsPage })));
export const CommunicationPreferencesPage = lazy(() => import('./pages/CommunicationPreferencesPage').then(m => ({ default: m.CommunicationPreferencesPage })));
export const SecuritySettingsPage = lazy(() => import('./pages/SecuritySettingsPage').then(m => ({ default: m.SecuritySettingsPage })));
export const ActiveSessionsPage = lazy(() => import('./pages/ActiveSessionsPage').then(m => ({ default: m.ActiveSessionsPage })));
export const PrivacySettingsPage = lazy(() => import('./pages/PrivacySettingsPage').then(m => ({ default: m.PrivacySettingsPage })));
export const ConnectedAccountsPage = lazy(() => import('./pages/ConnectedAccountsPage').then(m => ({ default: m.ConnectedAccountsPage })));
export const TeachingPreferencesPage = lazy(() => import('./pages/TeachingPreferencesPage').then(m => ({ default: m.TeachingPreferencesPage })));
export const WorkspacePreferencesPage = lazy(() => import('./pages/WorkspacePreferencesPage').then(m => ({ default: m.WorkspacePreferencesPage })));
export const CalendarSettingsPage = lazy(() => import('./pages/CalendarSettingsPage').then(m => ({ default: m.CalendarSettingsPage })));
export const HelpSupportPage = lazy(() => import('./pages/HelpSupportPage').then(m => ({ default: m.HelpSupportPage })));
export const AccountManagementPage = lazy(() => import('./pages/AccountManagementPage').then(m => ({ default: m.AccountManagementPage })));

// Re-export all pages for easy importing
export type {
  SettingsOverviewPage as SettingsOverviewPageType,
  PersonalInformationSettingsPage as PersonalInformationSettingsPageType,
  AccountPreferencesPage as AccountPreferencesPageType,
  AppearanceSettingsPage as AppearanceSettingsPageType,
  LanguageSettingsPage as LanguageSettingsPageType,
  NotificationSettingsPage as NotificationSettingsPageType,
  CommunicationPreferencesPage as CommunicationPreferencesPageType,
  SecuritySettingsPage as SecuritySettingsPageType,
  ActiveSessionsPage as ActiveSessionsPageType,
  PrivacySettingsPage as PrivacySettingsPageType,
  ConnectedAccountsPage as ConnectedAccountsPageType,
  TeachingPreferencesPage as TeachingPreferencesPageType,
  WorkspacePreferencesPage as WorkspacePreferencesPageType,
  CalendarSettingsPage as CalendarSettingsPageType,
  HelpSupportPage as HelpSupportPageType,
  AccountManagementPage as AccountManagementPageType,
};