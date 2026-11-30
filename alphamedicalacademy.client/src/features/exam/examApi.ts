import { apiRequest } from '../../services/api';
import type { QuestionType, DifficultyLevel } from '../quiz/quizApi';

export type ExamStatus = 'Draft' | 'Scheduled' | 'Active' | 'Completed' | 'Archived';

export type ExamResultVisibility =
  | 'Hidden'
  | 'AfterSubmission'
  | 'AfterDeadline'
  | 'AfterGrading'
  | 'AfterPublication';

export type ExamAttemptStatus =
  | 'NotStarted'
  | 'InProgress'
  | 'Submitted'
  | 'AutoSubmitted'
  | 'Graded'
  | 'Expired'
  | 'Abandoned';

export type ExamAnswerType = QuestionType;

export interface ExamQuestionRequest {
  questionBankQuestionId: string;
  position: number;
  marks: number;
  negativeMarks?: number;
}

export interface ExamRequest {
  courseId: string;
  sectionId?: string;
  lessonId?: string;
  title: string;
  description: string;
  instructions: string;
  passingScorePercent: number;
  maximumAttempts: number;
  timeLimitMinutes: number;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc?: string;
  availableUntilUtc?: string;
  resultVisibility: ExamResultVisibility;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: number;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
  enableProctoring: boolean;
  proctoringProvider?: string;
  proctoringConfigJson?: string;
  requireFullScreen: boolean;
  preventCopyPaste: boolean;
  preventRightClick: boolean;
  maxTabSwitches: number;
  status?: ExamStatus;
}

export interface ExamOptionResponse {
  id: string;
  position: number;
  text: string;
  isCorrect: boolean;
  explanation?: string;
  imageUrl?: string;
  matchText?: string;
  orderIndex?: number;
}

export interface ExamQuestionResponse {
  id: string;
  position: number;
  marks: number;
  negativeMarks?: number;
  questionBankQuestionId: string;
  questionPrompt: string;
  questionType: QuestionType;
  difficulty: DifficultyLevel;
  options: ExamOptionResponse[];
}

export interface ExamResponse {
  id: string;
  courseId: string;
  courseTitle: string;
  sectionId?: string;
  sectionTitle?: string;
  lessonId?: string;
  lessonTitle?: string;
  title: string;
  description: string;
  instructions: string;
  passingScorePercent: number;
  maximumAttempts: number;
  timeLimitMinutes: number;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc?: string;
  availableUntilUtc?: string;
  resultVisibility: ExamResultVisibility;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: number;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
  enableProctoring: boolean;
  proctoringProvider?: string;
  proctoringConfigJson?: string;
  requireFullScreen: boolean;
  preventCopyPaste: boolean;
  preventRightClick: boolean;
  maxTabSwitches: number;
  status: ExamStatus;
  questionCount: number;
  questions: ExamQuestionResponse[];
  createdAtUtc: string;
  updatedAtUtc: string;
  createdByName: string;
}

export interface PagedExamResponse {
  items: ExamResponse[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface ExamDeliveryOptionResponse {
  id: string;
  position: number;
  text: string;
  imageUrl?: string;
  matchText?: string;
  orderIndex?: number;
}

export interface ExamDeliveryQuestionResponse {
  examQuestionId: string;
  position: number;
  type: QuestionType;
  prompt: string;
  marks: number;
  options: ExamDeliveryOptionResponse[];
  isMarkedForReview: boolean;
}

export interface ExamInfoResponse {
  examId: string;
  title: string;
  description: string;
  instructions: string;
  timeLimitMinutes: number;
  totalQuestions: number;
  totalMarks: number;
  maximumAttempts: number;
  attemptsUsed: number;
  enableProctoring: boolean;
  requireFullScreen: boolean;
  preventCopyPaste: boolean;
  preventRightClick: boolean;
  maxTabSwitches: number;
  availableFromUtc: string;
  availableUntilUtc: string;
}

export interface ExamAttemptStartResponse {
  attemptId: string;
  examId: string;
  examTitle: string;
  timeLimitMinutes: number;
  totalQuestions: number;
  startedAtUtc: string;
  expiresAtUtc?: string;
  questions: ExamDeliveryQuestionResponse[];
}

export interface SubmitExamAnswerRequest {
  examQuestionId: string;
  selectedOptionIds: string[];
  textAnswer?: string;
  textResponse?: string;
  matchingPairsJson?: string;
  orderingJson?: string;
  caseResponseJson?: string;
  markedForReview: boolean;
}

export interface ExamAnswerResultResponse {
  examQuestionId: string;
  position: number;
  type: QuestionType;
  prompt: string;
  selectedOptionIds: string[];
  correctOptionIds: string[];
  textAnswer?: string;
  textResponse?: string;
  matchingPairsJson?: string;
  orderingJson?: string;
  caseResponseJson?: string;
  isCorrect: boolean;
  marksObtained: number;
  negativeMarksApplied?: number;
  explanation?: string;
  gradingNotes?: string;
}

export interface ExamResultResponse {
  attemptId: string;
  scorePercent: number;
  passed: boolean;
  totalMarksObtained: number;
  totalMarksAvailable: number;
  submittedAtUtc: string;
  timeSpentSeconds: number;
  answers: ExamAnswerResultResponse[];
}

export interface ExamAttemptHistoryResponse {
  id: string;
  examId: string;
  examTitle: string;
  attemptNumber: number;
  status: ExamAttemptStatus;
  scorePercent: number;
  passed: boolean;
  startedAtUtc: string;
  submittedAtUtc?: string;
  gradedAtUtc?: string;
  timeSpentSeconds: number;
}

export interface AdminExamAttemptResponse {
  id: string;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  attemptNumber: number;
  status: ExamAttemptStatus;
  scorePercent: number;
  passed: boolean;
  totalMarksObtained: number;
  totalMarksAvailable: number;
  startedAtUtc: string;
  submittedAtUtc?: string;
  gradedAtUtc?: string;
  timeSpentSeconds: number;
}

export interface ExamAuditEventResponse {
  id: string;
  eventType: string;
  timestampUtc: string;
  detailsJson?: string;
  ipAddress?: string;
}

function buildQuery(params: Record<string, string | number | boolean | undefined>): string {
  const sp = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') {
      sp.set(key, String(value));
    }
  }
  return sp.toString();
}

// Admin management
export async function listExamsAdmin(params: {
  search?: string;
  courseId?: string;
  status?: string;
  sort?: string;
  page?: number;
  pageSize?: number;
}): Promise<PagedExamResponse> {
  const query = buildQuery({
    search: params.search,
    courseId: params.courseId,
    status: params.status,
    sort: params.sort,
    page: params.page,
    pageSize: params.pageSize,
  });
  return apiRequest<PagedExamResponse>(`/admin/exams?${query}`);
}

export async function getExamAdmin(id: string): Promise<ExamResponse> {
  return apiRequest<ExamResponse>(`/admin/exams/${id}`);
}

export async function createExam(request: ExamRequest): Promise<{ id: string }> {
  return apiRequest<{ id: string }>('/admin/exams', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function updateExam(id: string, request: ExamRequest): Promise<void> {
  await apiRequest<void>(`/admin/exams/${id}`, {
    method: 'PUT',
    body: JSON.stringify(request),
  });
}

export async function deleteExam(id: string): Promise<void> {
  await apiRequest<void>(`/admin/exams/${id}`, { method: 'DELETE' });
}

export async function addExamQuestion(quizId: string, request: ExamQuestionRequest): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`/admin/exams/${quizId}/questions`, {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function removeExamQuestion(examId: string, questionId: string): Promise<void> {
  await apiRequest<void>(`/admin/exams/${examId}/questions/${questionId}`, { method: 'DELETE' });
}

export async function reorderExamQuestion(examId: string, questionId: string, newPosition: number): Promise<void> {
  await apiRequest<void>(`/admin/exams/${examId}/questions/${questionId}/reorder`, {
    method: 'PUT',
    body: JSON.stringify(newPosition),
  });
}

export async function updateExamQuestionMarks(
  examId: string,
  questionId: string,
  marks: number,
  negativeMarks?: number,
): Promise<void> {
  await apiRequest<void>(`/admin/exams/${examId}/questions/${questionId}/marks`, {
    method: 'PUT',
    body: JSON.stringify({ marks, negativeMarks }),
  });
}

// Student delivery
export async function getExamInfo(id: string): Promise<ExamInfoResponse> {
  return apiRequest<ExamInfoResponse>(`/exams/${id}/info`);
}

export async function startExam(id: string): Promise<ExamAttemptStartResponse> {
  return apiRequest<ExamAttemptStartResponse>(`/exams/${id}/start`, { method: 'POST' });
}

export async function getExamAttempt(
  id: string,
  attemptId: string,
): Promise<{
  id: string;
  examId: string;
  attemptNumber: number;
  status: ExamAttemptStatus;
  startedAtUtc: string;
  expiresAtUtc?: string;
  timeSpentSeconds: number;
  scorePercent: number;
  passed: boolean;
  answers: Array<{
    examQuestionId: string;
    selectedOptionIds: string[];
    textAnswer?: string;
    textResponse?: string;
    matchingPairsJson?: string;
    orderingJson?: string;
    caseResponseJson?: string;
    isMarkedForReview: boolean;
  }>;
}> {
  return apiRequest(`/exams/${id}/attempt/${attemptId}`);
}

export async function submitExamAnswer(
  id: string,
  attemptId: string,
  answer: SubmitExamAnswerRequest,
): Promise<void> {
  await apiRequest<void>(`/exams/${id}/attempt/${attemptId}/answer`, {
    method: 'POST',
    body: JSON.stringify(answer),
  });
}

export async function submitExam(id: string, attemptId: string): Promise<ExamResultResponse> {
  return apiRequest<ExamResultResponse>(`/exams/${id}/attempt/${attemptId}/submit`, { method: 'POST' });
}

export async function recordExamEvent(
  id: string,
  attemptId: string,
  eventType: string,
  detailsJson?: string,
): Promise<void> {
  await apiRequest<void>(`/exams/${id}/attempt/${attemptId}/event`, {
    method: 'POST',
    body: JSON.stringify({ eventType, detailsJson }),
  });
}

export async function getExamResult(id: string, attemptId: string): Promise<ExamResultResponse> {
  return apiRequest<ExamResultResponse>(`/exams/${id}/attempt/${attemptId}/result`);
}

export async function getMyExamAttempts(params: {
  examId?: string;
  page?: number;
  pageSize?: number;
}): Promise<{ items: ExamAttemptHistoryResponse[]; page: number; pageSize: number; totalCount: number }> {
  const query = buildQuery({ examId: params.examId, page: params.page, pageSize: params.pageSize });
  return apiRequest(`/exams/my-attempts?${query}`);
}

// Admin results & grading
export async function listExamAttempts(
  id: string,
  params: { status?: string; page?: number; pageSize?: number },
): Promise<{ items: AdminExamAttemptResponse[]; page: number; pageSize: number; totalCount: number }> {
  const query = buildQuery({ status: params.status, page: params.page, pageSize: params.pageSize });
  return apiRequest(`/admin/exams/${id}/attempts?${query}`);
}

export async function gradeExamAttempt(
  id: string,
  attemptId: string,
  request: { gradingNotes?: string; answers?: Array<{ examAnswerId: string; marksObtained: number; gradingNotes?: string }> },
): Promise<{ id: string; scorePercent: number; passed: boolean }> {
  return apiRequest(`/admin/exams/${id}/attempts/${attemptId}/grade`, {
    method: 'PUT',
    body: JSON.stringify(request),
  });
}

export async function listExamEvents(id: string, attemptId: string): Promise<ExamAuditEventResponse[]> {
  return apiRequest<ExamAuditEventResponse[]>(`/admin/exams/${id}/attempts/${attemptId}/events`);
}