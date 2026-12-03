import { apiRequest } from '../../services/api';

export type AccountLifecycleState = 'PendingVerification' | 'Active' | 'Suspended' | 'DeletionRequested' | 'Deleted';
export type ProfileVisibility = 'Private' | 'VisibleToInstructors' | 'VisibleToClassmates' | 'Public';

export interface Profile {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  profileImageUrl: string | null;
  phoneNumber: string | null;
  country: string | null;
  address: string | null;
  dateOfBirth: string | null;
  biography: string | null;
  preferredLanguage: string | null;
  timeZone: string | null;
  educationBackground: string | null;
  institution: string | null;
  academicLevel: string | null;
  areasOfInterest: string | null;
  specializationInterests: string | null;
  learningGoals: string | null;
  professionalBiography: string | null;
  qualifications: string | null;
  degrees: string | null;
  teachingExperience: string | null;
  medicalSpecialization: string | null;
  professionalCredentials: string | null;
  introductoryVideoUrl: string | null;
  socialLinksJson: string | null;
  instructorVerified: boolean;
  instructorVerifiedAtUtc: string | null;
  instructorVerificationNotes: string | null;
  notificationPreferencesJson: string | null;
  dashboardPreferencesJson: string | null;
  preferredTheme: string | null;
  isDeactivated: boolean;
  deactivatedAtUtc: string | null;
  deletionRequestedAtUtc: string | null;
  deletionScheduledForUtc: string | null;
  lifecycleState: AccountLifecycleState;
  profileVisibility: ProfileVisibility;
  publicProfileFieldsJson: string | null;
  roles: string[];
}

export interface ProfileUpdate {
  firstName: string;
  lastName: string;
  phoneNumber: string | null;
  country: string | null;
  address: string | null;
  dateOfBirth: string | null;
  biography: string | null;
  preferredLanguage: string | null;
  timeZone: string | null;
  educationBackground: string | null;
  institution: string | null;
  academicLevel: string | null;
  areasOfInterest: string | null;
  specializationInterests: string | null;
  learningGoals: string | null;
  professionalBiography: string | null;
  qualifications: string | null;
  degrees: string | null;
  teachingExperience: string | null;
  medicalSpecialization: string | null;
  professionalCredentials: string | null;
  introductoryVideoUrl: string | null;
  socialLinksJson: string | null;
  notificationPreferencesJson: string | null;
  dashboardPreferencesJson: string | null;
  preferredTheme: string | null;
  profileVisibility: ProfileVisibility;
  publicProfileFieldsJson: string | null;
}

export interface SecurityHistoryEntry {
  eventType: string;
  ipAddress: string | null;
  userAgent: string | null;
  detail: string | null;
  succeeded: boolean;
  createdAtUtc: string;
}

export interface ProfileMessage {
  message: string;
}

export interface DataExport {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  phoneNumber: string | null;
  country: string | null;
  address: string | null;
  dateOfBirth: string | null;
  biography: string | null;
  preferredLanguage: string | null;
  timeZone: string | null;
  educationBackground: string | null;
  institution: string | null;
  academicLevel: string | null;
  areasOfInterest: string | null;
  specializationInterests: string | null;
  learningGoals: string | null;
  professionalBiography: string | null;
  qualifications: string | null;
  degrees: string | null;
  teachingExperience: string | null;
  medicalSpecialization: string | null;
  professionalCredentials: string | null;
  introductoryVideoUrl: string | null;
  socialLinksJson: string | null;
  instructorVerified: boolean;
  instructorVerifiedAtUtc: string | null;
  instructorVerificationNotes: string | null;
  notificationPreferencesJson: string | null;
  dashboardPreferencesJson: string | null;
  preferredTheme: string | null;
  profileVisibility: ProfileVisibility;
  publicProfileFieldsJson: string | null;
  lifecycleState: AccountLifecycleState;
  isDeactivated: boolean;
  deactivatedAtUtc: string | null;
  deletionRequestedAtUtc: string | null;
  deletionScheduledForUtc: string | null;
  createdAtUtc: string;
  termsAccepted: boolean;
  termsAcceptedAtUtc: string | null;
  roles: string[];
  securityHistory: SecurityHistoryEntry[];
  enrollments: EnrollmentExport[];
  exportGeneratedAtUtc: string;
}

export interface EnrollmentExport {
  courseId: string;
  title: string;
  status: string;
  enrolledAtUtc: string;
  completedAtUtc: string | null;
  method: string;
  amountPaid: number;
  currency: string;
}

export async function getProfile(): Promise<Profile> {
  return apiRequest<Profile>('/profile');
}

export async function updateProfile(payload: ProfileUpdate): Promise<Profile> {
  return apiRequest<Profile>('/profile', {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function uploadProfileImage(imageDataUrl: string): Promise<{ url: string }> {
  return apiRequest<{ url: string }>('/profile/image', {
    method: 'POST',
    body: JSON.stringify({ imageDataUrl }),
  });
}

export async function deactivateAccount(): Promise<ProfileMessage> {
  return apiRequest<ProfileMessage>('/profile/deactivate', { method: 'POST' });
}

export async function requestAccountDeletion(): Promise<ProfileMessage> {
  return apiRequest<ProfileMessage>('/profile/deletion-request', { method: 'POST' });
}

export async function cancelAccountDeletion(): Promise<ProfileMessage> {
  return apiRequest<ProfileMessage>('/profile/cancel-deletion', { method: 'POST' });
}

export async function confirmAccountDeletion(password: string): Promise<ProfileMessage> {
  return apiRequest<ProfileMessage>('/auth/deletion/confirm', {
    method: 'POST',
    body: JSON.stringify({ password })
  });
}

export async function getSecurityHistory(): Promise<SecurityHistoryEntry[]> {
  return apiRequest<SecurityHistoryEntry[]>('/profile/security-history');
}

export async function exportProfileData(): Promise<DataExport> {
  return apiRequest<DataExport>('/profile/export');
}

export function toProfileUpdate(profile: Profile): ProfileUpdate {
  return {
    firstName: profile.firstName,
    lastName: profile.lastName,
    phoneNumber: profile.phoneNumber,
    country: profile.country,
    address: profile.address,
    dateOfBirth: profile.dateOfBirth,
    biography: profile.biography,
    preferredLanguage: profile.preferredLanguage,
    timeZone: profile.timeZone,
    educationBackground: profile.educationBackground,
    institution: profile.institution,
    academicLevel: profile.academicLevel,
    areasOfInterest: profile.areasOfInterest,
    specializationInterests: profile.specializationInterests,
    learningGoals: profile.learningGoals,
    professionalBiography: profile.professionalBiography,
    qualifications: profile.qualifications,
    degrees: profile.degrees,
    teachingExperience: profile.teachingExperience,
    medicalSpecialization: profile.medicalSpecialization,
    professionalCredentials: profile.professionalCredentials,
    introductoryVideoUrl: profile.introductoryVideoUrl,
    socialLinksJson: profile.socialLinksJson,
    notificationPreferencesJson: profile.notificationPreferencesJson,
    dashboardPreferencesJson: profile.dashboardPreferencesJson,
    preferredTheme: profile.preferredTheme,
    profileVisibility: profile.profileVisibility,
    publicProfileFieldsJson: profile.publicProfileFieldsJson,
  };
}