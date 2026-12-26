import { apiRequest } from '../../../../services/api';
import type {
  InstructorAccountPreference,
  InstructorAppearancePreference,
  InstructorLocalizationPreference,
  InstructorTeachingPreference,
  InstructorWorkspacePreference,
  InstructorCalendarPreference,
  InstructorCommunicationConsent,
  InstructorSavedView,
  InstructorSettingsAuditLog,
  AccountDataExportRequest,
  AccountLifecycleRequest,
  SupportRequest,
  ConnectedAccount,
  PrivacySettings,
  AccountStatus
} from '../types';

export type {
  InstructorAccountPreference,
  InstructorAppearancePreference,
  InstructorLocalizationPreference,
  InstructorTeachingPreference,
  InstructorWorkspacePreference,
  InstructorCalendarPreference,
  InstructorCommunicationConsent,
  InstructorSavedView,
  InstructorSettingsAuditLog,
  AccountDataExportRequest,
  AccountLifecycleRequest,
  SupportRequest,
  ConnectedAccount,
  PrivacySettings,
  AccountStatus
};

const base = '/instructor/settings';

export async function getAccountPreferences() {
  return apiRequest<InstructorAccountPreference>(`${base}/preferences/account`);
}

export async function updateAccountPreferences(input: Partial<InstructorAccountPreference>) {
  return apiRequest<InstructorAccountPreference>(`${base}/preferences/account`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function getAppearancePreferences() {
  return apiRequest<InstructorAppearancePreference>(`${base}/preferences/appearance`);
}

export async function updateAppearancePreferences(input: Partial<InstructorAppearancePreference>) {
  return apiRequest<InstructorAppearancePreference>(`${base}/preferences/appearance`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function getLocalizationPreferences() {
  return apiRequest<InstructorLocalizationPreference>(`${base}/preferences/localization`);
}

export async function updateLocalizationPreferences(input: Partial<InstructorLocalizationPreference>) {
  return apiRequest<InstructorLocalizationPreference>(`${base}/preferences/localization`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function getTeachingPreferences() {
  return apiRequest<InstructorTeachingPreference>(`${base}/preferences/teaching`);
}

export async function updateTeachingPreferences(input: Partial<InstructorTeachingPreference>) {
  return apiRequest<InstructorTeachingPreference>(`${base}/preferences/teaching`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function getWorkspacePreferences() {
  return apiRequest<InstructorWorkspacePreference>(`${base}/preferences/workspace`);
}

export async function updateWorkspacePreferences(input: Partial<InstructorWorkspacePreference>) {
  return apiRequest<InstructorWorkspacePreference>(`${base}/preferences/workspace`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function getCalendarPreferences() {
  return apiRequest<InstructorCalendarPreference>(`${base}/preferences/calendar`);
}

export async function updateCalendarPreferences(input: Partial<InstructorCalendarPreference>) {
  return apiRequest<InstructorCalendarPreference>(`${base}/preferences/calendar`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function getCommunicationConsent() {
  return apiRequest<InstructorCommunicationConsent>(`${base}/preferences/communications`);
}

export async function updateCommunicationConsent(input: Partial<InstructorCommunicationConsent>) {
  return apiRequest<InstructorCommunicationConsent>(`${base}/preferences/communications`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function getSavedViews() {
  return apiRequest<InstructorSavedView[]>(`${base}/saved-views`);
}

export async function createSavedView(input: Omit<InstructorSavedView, 'id' | 'userId' | 'createdAtUtc' | 'updatedAtUtc'>) {
  return apiRequest<InstructorSavedView>(`${base}/saved-views`, {
    method: 'POST',
    body: JSON.stringify(input)
  });
}

export async function updateSavedView(id: string, input: Partial<InstructorSavedView>) {
  return apiRequest<InstructorSavedView>(`${base}/saved-views/${id}`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function deleteSavedView(id: string) {
  return apiRequest<void>(`${base}/saved-views/${id}`, { method: 'DELETE' });
}

export async function getAuditLog(page = 1, pageSize = 20) {
  return apiRequest<{ items: InstructorSettingsAuditLog[]; page: number; pageSize: number; total: number }>(
    `${base}/audit-log?page=${page}&pageSize=${pageSize}`
  );
}

export async function getPrivacySettings() {
  return apiRequest<PrivacySettings>(`${base}/privacy`);
}

export async function updatePrivacySettings(input: Partial<PrivacySettings>) {
  return apiRequest<PrivacySettings>(`${base}/privacy`, {
    method: 'PUT',
    body: JSON.stringify(input)
  });
}

export async function requestDataExport(dataTypes: string[]) {
  return apiRequest<AccountDataExportRequest>(`${base}/data-export`, {
    method: 'POST',
    body: JSON.stringify({ dataTypes })
  });
}

export async function getDataExportStatus(requestId: string) {
  return apiRequest<AccountDataExportRequest>(`${base}/data-export/${requestId}`);
}

export async function requestAccountDeactivation(reason: string) {
  return apiRequest<AccountLifecycleRequest>(`${base}/account/deactivation`, {
    method: 'POST',
    body: JSON.stringify({ reason })
  });
}

export async function requestAccountDeletion(reason: string) {
  return apiRequest<AccountLifecycleRequest>(`${base}/account/deletion`, {
    method: 'POST',
    body: JSON.stringify({ reason })
  });
}

export async function getLifecycleRequests() {
  return apiRequest<AccountLifecycleRequest[]>(`${base}/account/lifecycle-requests`);
}

export async function getAccountStatus() {
  return apiRequest<AccountStatus>(`${base}/account/status`);
}

export async function getConnectedAccounts() {
  return apiRequest<ConnectedAccount[]>(`${base}/connections`);
}

export async function disconnectAccount(provider: string) {
  return apiRequest<void>(`${base}/connections/${provider}`, { method: 'DELETE' });
}

export async function createSupportRequest(input: {
  subject: string;
  description: string;
  category: string;
  priority: string;
  includeDiagnostics: boolean;
}) {
  return apiRequest<SupportRequest>(`${base}/support`, {
    method: 'POST',
    body: JSON.stringify(input)
  });
}

export async function getSupportRequests(status?: string) {
  const params = new URLSearchParams();
  if (status) params.set('status', status);
  return apiRequest<SupportRequest[]>(`${base}/support?${params.toString()}`);
}

export async function getSupportRequest(id: string) {
  return apiRequest<SupportRequest>(`${base}/support/${id}`);
}