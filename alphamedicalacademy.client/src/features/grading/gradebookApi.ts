import { apiRequest } from '../../services/api';

export type GradeCategoryType = 'Quiz' | 'Exam' | 'Assignment' | 'Practical' | 'Participation' | 'Custom';
export type GradeScale = 'Percentage' | 'Letter' | 'Gpa4';
export type GradeCompletionStatus = 'InProgress' | 'Completed' | 'Failed' | 'Exempt';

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

export function reportUrl(courseId: string): string {
  return `/api/v1/instructor/courses/${encodeURIComponent(courseId)}/gradebook/report?format=csv`;
}

export async function getStudentResults(courseId: string): Promise<StudentResultsResponse> {
  return apiRequest<StudentResultsResponse>(`/learning/courses/${encodeURIComponent(courseId)}/results`);
}