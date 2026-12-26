export type InstructorDashboardDefault = 'Dashboard' | 'Courses' | 'Students' | 'Earnings' | 'Calendar';
export type InterfaceDensity = 'Comfortable' | 'Compact';
export type ThemeMode = 'Light' | 'Dark' | 'System';
export type SupportedLocale = 'en' | 'fa' | 'ps';
export type TimeFormat = 'Hour12' | 'Hour24';
export type WeekStartDay = 'Sunday' | 'Monday' | 'Saturday';
export type CalendarView = 'Month' | 'Week' | 'Day' | 'Agenda';
export type ProfileVisibility = 'public' | 'enrolled' | 'private';

export interface InstructorAccountPreference {
  id: string;
  userId: string;
  defaultDashboard: InstructorDashboardDefault;
  defaultCourseId?: string;
  defaultPageSize: number;
  defaultListView: boolean;
  defaultDateRangeDays: number;
  defaultSortField: string;
  defaultSortDescending: boolean;
  notificationSummaryBehavior: string;
  contentDensity: InterfaceDensity;
  rememberLastWorkspace: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorAppearancePreference {
  id: string;
  userId: string;
  theme: ThemeMode;
  density: InterfaceDensity;
  reducedMotion: boolean;
  highContrast: boolean;
  largerText: boolean;
  enhancedFocusIndicators: boolean;
  clearerLabels: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorLocalizationPreference {
  id: string;
  userId: string;
  preferredLanguage: SupportedLocale;
  dateFormat: string;
  timeFormat: TimeFormat;
  numberFormat: string;
  weekStartsOn: WeekStartDay;
  timeZone: string;
  use24HourClock: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorTeachingPreference {
  id: string;
  userId: string;
  preferredTeachingLanguage: string;
  additionalTeachingLanguagesJson: string;
  availableDaysJson: string;
  preferredStartTime: string;
  preferredEndTime: string;
  timeZone: string;
  temporaryUnavailabilityJson: string;
  defaultCourseLanguage: string;
  defaultLessonVisibility: string;
  defaultContentOrganization: string;
  defaultCommunicationSettingsJson: string;
  preferredLiveSessionDurationMinutes: number;
  defaultSchedulingBufferMinutes: number;
  defaultCourseCategory: string;
  defaultAssignmentSubmissionPreferencesJson: string;
  defaultQuizSettingsJson: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorWorkspacePreference {
  id: string;
  userId: string;
  visibleWidgetsJson: string;
  widgetOrderJson: string;
  quickActionsJson: string;
  defaultDashboardLayoutJson: string;
  recentlyUsedModulesJson: string;
  defaultTablePageSize: number;
  defaultTableSortJson: string;
  defaultColumnVisibilityJson: string;
  tableDensity: InterfaceDensity;
  preferredStartingPage: string;
  sidebarCollapsed: boolean;
  recentlyVisitedPagesJson: string;
  favoriteNavigationItemsJson: string;
  savedViewsJson: string;
  keyboardShortcutsEnabled: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorCalendarPreference {
  id: string;
  userId: string;
  timeZone: string;
  weekStartsOn: WeekStartDay;
  defaultView: CalendarView;
  timeFormat: TimeFormat;
  defaultEventDurationMinutes: number;
  defaultReminderIntervalsJson: string;
  calendarColorsJson: string;
  availabilityDisplayJson: string;
  externalCalendarEnabled: boolean;
  externalCalendarProvider: string;
  externalCalendarConfigJson: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorCommunicationConsent {
  id: string;
  userId: string;
  productAnnouncements: boolean;
  platformNews: boolean;
  educationalUpdates: boolean;
  promotionalEmails: boolean;
  communityUpdates: boolean;
  teachingRecommendations: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorSavedView {
  id: string;
  userId: string;
  name: string;
  module: string;
  filtersJson: string;
  sortJson: string;
  columnVisibilityJson: string;
  isDefault: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorSettingsAuditLog {
  id: string;
  userId: string;
  settingCategory: string;
  settingKey: string;
  previousValueJson: string;
  newValueJson: string;
  ipAddress?: string;
  userAgent?: string;
  createdAtUtc: string;
}

export interface AccountDataExportRequest {
  id: string;
  userId: string;
  status: string;
  requestedDataTypesJson: string;
  downloadUrl?: string;
  expiresAtUtc?: string;
  requestedAtUtc: string;
  completedAtUtc?: string;
  errorMessage?: string;
}

export interface AccountLifecycleRequest {
  id: string;
  userId: string;
  requestType: string;
  status: string;
  reason: string;
  dependenciesJson: string;
  reviewedAtUtc?: string;
  reviewedByUserId?: string;
  reviewNotes?: string;
  processedAtUtc?: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface SupportRequest {
  id: string;
  userId: string;
  subject: string;
  description: string;
  category: string;
  priority: string;
  status: string;
  assignedToUserId?: string;
  resolvedAtUtc?: string;
  resolutionNotes?: string;
  diagnosticInfoJson?: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface ConnectedAccount {
  provider: string;
  providerDisplayName: string;
  isConnected: boolean;
  connectedAt?: string;
  scopes?: string[];
}

export interface PrivacySettings {
  profileVisibility: ProfileVisibility;
  publicProfileFieldsJson: string;
  instructorProfileVisibilityJson: string;
}

export interface AccountStatus {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  createdAtUtc: string;
  lifecycleState: number;
  isDeactivated: boolean;
  deactivatedAtUtc?: string;
  deletionRequestedAtUtc?: string;
  deletionScheduledForUtc?: string;
  emailConfirmed: boolean;
  publicationState?: string;
  isVerified?: boolean;
  ownedCourses: number;
  activeEnrollments: number;
  pendingPayouts: number;
  upcomingLiveClasses: number;
}