import { apiRequest } from '../../services/api';

export type GradeCategoryType = 'Quiz' | 'Exam' | 'Assignment' | 'Practical' | 'Participation' | 'Custom';
export type GradeScale = 'Percentage' | 'Letter' | 'Gpa4';
export type GradeCompletionStatus = 'Provisional' | 'Submitted' | 'Graded' | 'Moderated' | 'Final' | 'Completed' | 'Failed' | 'Exempt';
export type GradeReleaseStatus = 'Draft' | 'PendingRelease' | 'Released';

export type GradeModerationStatus = 'Pending' | 'Approved' | 'Rejected' | 'RequiresChanges';

export interface ModerationQueueItem {
  id: string;
  studentUserId: string;
  proposedPercentage: number;
  proposedLetterGrade: string | null;
  proposedPassed: boolean;
  proposedCompletionStatus: GradeCompletionStatus;
  status: GradeModerationStatus;
  moderatorNotes: string | null;
  reviewedByUserId: string | null;
  reviewedAtUtc: string | null;
  createdAtUtc: string;
}

export interface SubmitModerationRequest {
  studentIds?: string[];
}

export interface ModerateRequest {
  notes?: string | null;
}

export interface GradingConfig {
  id: string;
  courseId: string;
  passingScorePercent: number;
  gradeScale: GradeScale;
  latePenaltyPercent: number;
  missingCountsAsZero: boolean;
  allowExemptions: boolean;
  allowRetakes: boolean;
  retakeUsesBest: boolean;
}

export interface GradeCategory {
  id: string;
  courseId: string;
  name: string;
  type: GradeCategoryType;
  weight: number;
  position: number;
  isActive: boolean;
}

export interface ManualAssessment {
  id: string;
  courseId: string;
  categoryId: string;
  title: string;
  maxMarks: number;
  position: number;
}

export interface AssessmentRow {
  categoryId: string;
  sourceType: string;
  sourceId: string;
  title: string;
  maxMarks: number;
  obtainedMarks: number | null;
  percentage: number | null;
  isMissing: boolean;
  isExempt: boolean;
  isLate: boolean;
  isRetake: boolean;
  feedback?: string | null;
}

export interface StudentRow {
  studentUserId: string;
  firstName: string;
  lastName: string;
  email: string;
  finalPercentage: number;
  letterGrade: string | null;
  gpaPoints: number | null;
  passed: boolean;
  completionStatus: GradeCompletionStatus;
  isManuallyAdjusted: boolean;
  manualAdjustmentPercent: number;
  categoryScores: Record<string, number | null>;
  assessments: AssessmentRow[];
}

export interface GradebookResponse {
  canManage: boolean;
  config: GradingConfig;
  categories: GradeCategory[];
  manualAssessments: ManualAssessment[];
  courseAverage: number;
  categoryAverages: Record<string, number | null>;
  missingCount: number;
  pendingCount: number;
  students: StudentRow[];
  weightNormalization?: {
    applied: boolean;
    activeWeightSum: number;
    inactiveCount: number;
    normalizedWeights: Record<string, number>;
  };
}

export interface StudentResultsResponse {
  courseId: string;
  finalPercentage: number;
  letterGrade: string | null;
  gpaPoints: number | null;
  passed: boolean;
  completionStatus: GradeCompletionStatus;
  isManuallyAdjusted: boolean;
  passingScorePercent: number;
  gradeScale: GradeScale;
  categoryScores: Record<string, number | null>;
  categories: Array<{ id: string; name: string; type: GradeCategoryType; weight: number }>;
  assessments: AssessmentRow[];
}

export interface ReleaseStatusEntry {
  studentUserId: string;
  releaseStatus: GradeReleaseStatus;
  releasedAtUtc: string | null;
  releasedByUserId: string | null;
}

export interface PreviewWeightsResponse {
  impactedStudents: number;
  weightTotal: number;
  isNormalized: boolean;
  students: Array<{
    studentUserId: string;
    oldFinalPercentage: number;
    newFinalPercentage: number;
    oldLetterGrade: string | null;
    newLetterGrade: string | null;
    oldPassed: boolean;
    newPassed: boolean;
  }>;
}

export interface PreviewConfigRequest {
  passingScorePercent?: number;
  gradeScale?: GradeScale;
  latePenaltyPercent?: number;
  missingCountsAsZero?: boolean;
  allowExemptions?: boolean;
  allowRetakes?: boolean;
  retakeUsesBest?: boolean;
}

export interface PreviewConfigResponse {
  totalStudents: number;
  impactedCount: number;
  proposedConfig: {
    passingScorePercent: number;
    gradeScale: GradeScale;
    latePenaltyPercent: number;
    missingCountsAsZero: boolean;
    allowExemptions: boolean;
    allowRetakes: boolean;
    retakeUsesBest: boolean;
  };
  impactedStudents: Array<{
    studentUserId: string;
    firstName: string;
    lastName: string;
    email: string;
    oldFinalPercentage: number;
    newFinalPercentage: number;
    difference: number;
    oldLetterGrade: string | null;
    newLetterGrade: string | null;
    oldPassed: boolean;
    newPassed: boolean;
  }>;
}

const base = (courseId: string) => `/instructor/courses/${encodeURIComponent(courseId)}/gradebook`;

export async function getGradebook(courseId: string): Promise<GradebookResponse> {
  return apiRequest<GradebookResponse>(base(courseId));
}

export async function updateConfig(courseId: string, config: Omit<GradingConfig, 'id' | 'courseId'>): Promise<GradingConfig> {
  return apiRequest<GradingConfig>(`${base(courseId)}/config`, { method: 'PUT', body: JSON.stringify(config) });
}

export async function createCategory(courseId: string, request: { name: string; type: GradeCategoryType; weight: number; position: number; isActive: boolean }): Promise<GradeCategory> {
  return apiRequest<GradeCategory>(`${base(courseId)}/categories`, { method: 'POST', body: JSON.stringify(request) });
}

export async function updateCategory(courseId: string, categoryId: string, request: { name: string; type: GradeCategoryType; weight: number; position: number; isActive: boolean }): Promise<GradeCategory> {
  return apiRequest<GradeCategory>(`${base(courseId)}/categories/${categoryId}`, { method: 'PUT', body: JSON.stringify(request) });
}

export async function deleteCategory(courseId: string, categoryId: string): Promise<void> {
  await apiRequest<void>(`${base(courseId)}/categories/${categoryId}`, { method: 'DELETE' });
}

export async function createManualAssessment(courseId: string, request: { title: string; categoryId: string; maxMarks: number; position: number }): Promise<ManualAssessment> {
  return apiRequest<ManualAssessment>(`${base(courseId)}/manual-assessments`, { method: 'POST', body: JSON.stringify(request) });
}

export async function updateManualAssessment(courseId: string, assessmentId: string, request: { title: string; categoryId: string; maxMarks: number; position: number }): Promise<ManualAssessment> {
  return apiRequest<ManualAssessment>(`${base(courseId)}/manual-assessments/${assessmentId}`, { method: 'PUT', body: JSON.stringify(request) });
}

export async function deleteManualAssessment(courseId: string, assessmentId: string): Promise<void> {
  await apiRequest<void>(`${base(courseId)}/manual-assessments/${assessmentId}`, { method: 'DELETE' });
}

export async function upsertScore(courseId: string, assessmentId: string, studentId: string, request: { obtainedMarks: number | null; isExempt: boolean; feedback?: string | null }): Promise<void> {
  await apiRequest<void>(`${base(courseId)}/manual-assessments/${assessmentId}/scores/${studentId}`, { method: 'PUT', body: JSON.stringify(request) });
}

export async function adjustGrade(courseId: string, studentId: string, request: { adjustmentPercent: number; reason?: string | null }): Promise<void> {
  await apiRequest<void>(`${base(courseId)}/grades/${studentId}/adjust`, { method: 'POST', body: JSON.stringify(request) });
}

export interface GradeHistoryEntry {
  id: string;
  oldPercentage: number;
  newPercentage: number;
  reason: string;
  createdAtUtc: string;
  adjustedByUserId: string;
}

export async function getGradeHistory(courseId: string, studentId: string): Promise<GradeHistoryEntry[]> {
  return apiRequest<GradeHistoryEntry[]>(`${base(courseId)}/grades/${studentId}/history`);
}

export async function recalculate(courseId: string): Promise<{ recalculated: number }> {
  return apiRequest<{ recalculated: number }>(`${base(courseId)}/grades/recalculate`, { method: 'POST' });
}

export async function getReleaseStatus(courseId: string): Promise<ReleaseStatusEntry[]> {
  return apiRequest<ReleaseStatusEntry[]>(`${base(courseId)}/grades/release-status`);
}

export async function releaseGrades(courseId: string, studentIds?: string[]): Promise<{ released: number; total: number }> {
  return apiRequest<{ released: number; total: number }>(`${base(courseId)}/grades/release`, { method: 'POST', body: JSON.stringify({ studentIds }) });
}

export async function markPending(courseId: string, studentIds?: string[]): Promise<{ marked: number; total: number }> {
  return apiRequest<{ marked: number; total: number }>(`${base(courseId)}/grades/pending`, { method: 'POST', body: JSON.stringify({ studentIds }) });
}

export async function unreleaseGrades(courseId: string, studentIds?: string[]): Promise<{ unreleased: number; total: number }> {
  return apiRequest<{ unreleased: number; total: number }>(`${base(courseId)}/grades/unrelease`, { method: 'POST', body: JSON.stringify({ studentIds }) });
}

export async function getImportTemplate(courseId: string): Promise<Blob> {
  const token = await (await import('../../services/api')).getAccessToken();
  const response = await fetch(`/api/v1${base(courseId)}/import-template`, {
    method: 'GET',
    credentials: 'include',
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
  if (!response.ok) throw new Error(`Failed to download template (${response.status})`);
  return response.blob();
}

export async function importScores(courseId: string, file: File): Promise<{ imported: number; skipped: number; errors: string[] }> {
  const formData = new FormData();
  formData.append('file', file);
  const token = await (await import('../../services/api')).getAccessToken();
  const response = await fetch(`/api/v1${base(courseId)}/import-scores`, {
    method: 'POST',
    credentials: 'include',
    headers: token ? { Authorization: `Bearer ${token}` } : {},
    body: formData
  });
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: 'Import failed' }));
    throw new Error(error.message || `Import failed (${response.status})`);
  }
  return response.json();
}

export async function previewWeights(courseId: string, weights: Record<string, number>): Promise<PreviewWeightsResponse> {
  return apiRequest<PreviewWeightsResponse>(`${base(courseId)}/preview-weights`, { method: 'POST', body: JSON.stringify({ categoryWeights: weights }) });
}

export async function previewConfig(courseId: string, request: PreviewConfigRequest): Promise<PreviewConfigResponse> {
  return apiRequest<PreviewConfigResponse>(`${base(courseId)}/preview-config`, { method: 'POST', body: JSON.stringify(request) });
}

export function reportUrl(courseId: string): string {
  return `/api/v1/instructor/courses/${encodeURIComponent(courseId)}/gradebook/report?format=csv`;
}

export async function getStudentResults(courseId: string): Promise<StudentResultsResponse> {
  return apiRequest<StudentResultsResponse>(`/learning/courses/${encodeURIComponent(courseId)}/results`);
}

// Grade Moderation
export async function getModerationQueue(courseId: string, status?: GradeModerationStatus): Promise<ModerationQueueItem[]> {
  const params = status ? `?status=${status}` : '';
  return apiRequest<ModerationQueueItem[]>(`${base(courseId)}/moderation/queue${params}`);
}

export async function submitForModeration(courseId: string, request: SubmitModerationRequest): Promise<{ submitted: number; total: number }> {
  return apiRequest<{ submitted: number; total: number }>(`${base(courseId)}/moderation/submit`, { method: 'POST', body: JSON.stringify(request) });
}

export async function approveModeration(courseId: string, moderationId: string, request: ModerateRequest): Promise<{ id: string; status: GradeModerationStatus }> {
  return apiRequest<{ id: string; status: GradeModerationStatus }>(`${base(courseId)}/moderation/${moderationId}/approve`, { method: 'POST', body: JSON.stringify(request) });
}

export async function rejectModeration(courseId: string, moderationId: string, request: ModerateRequest): Promise<{ id: string; status: GradeModerationStatus }> {
  return apiRequest<{ id: string; status: GradeModerationStatus }>(`${base(courseId)}/moderation/${moderationId}/reject`, { method: 'POST', body: JSON.stringify(request) });
}

export async function requestChangesModeration(courseId: string, moderationId: string, request: ModerateRequest): Promise<{ id: string; status: GradeModerationStatus }> {
  return apiRequest<{ id: string; status: GradeModerationStatus }>(`${base(courseId)}/moderation/${moderationId}/request-changes`, { method: 'POST', body: JSON.stringify(request) });
}