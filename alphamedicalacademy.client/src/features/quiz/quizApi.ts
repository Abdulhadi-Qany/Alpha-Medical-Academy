import { apiRequest } from '../../services/api';

export type QuestionType =
  | 'SingleChoice'
  | 'MultipleSelect'
  | 'TrueFalse'
  | 'FillInTheBlank'
  | 'ShortAnswer'
  | 'Matching'
  | 'Ordering'
  | 'ImageBased'
  | 'CaseBased';

export type DifficultyLevel = 'Beginner' | 'Intermediate' | 'Advanced' | 'Expert';

export type GradingMode = 'Automatic' | 'Manual' | 'Hybrid';

export type ResultVisibility = 'Hidden' | 'AfterSubmission' | 'AfterDeadline' | 'AfterGrading';

export type QuizAttemptStatus = 'InProgress' | 'Submitted' | 'Graded' | 'Expired' | 'Abandoned';

export type BookmarkType = 'Lesson' | 'Resource' | 'VideoPosition';

export interface QuizRequest {
  title: string;
  description: string;
  instructions: string;
  courseId: string;
  sectionId?: string;
  lessonId?: string;
  passingScorePercent: number;
  maximumAttempts: number;
  timeLimitMinutes?: number;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc?: string;
  availableUntilUtc?: string;
  resultVisibility: ResultVisibility;
  gradingMode: GradingMode;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: number;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
}

export interface QuizResponse {
  id: string;
  title: string;
  description: string;
  instructions: string;
  courseId: string;
  courseTitle: string;
  sectionId?: string;
  sectionTitle?: string;
  lessonId?: string;
  lessonTitle?: string;
  passingScorePercent: number;
  maximumAttempts: number;
  timeLimitMinutes?: number;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc?: string;
  availableUntilUtc?: string;
  resultVisibility: ResultVisibility;
  gradingMode: GradingMode;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: number;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
  questionCount: number;
  questions: QuizQuestionResponse[];
  createdAtUtc: string;
  updatedAtUtc: string;
  createdByName: string;
}

export interface PagedQuizResponse {
  items: QuizResponse[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface QuizQuestionRequest {
  questionBankQuestionId: string;
  position: number;
  marks: number;
  negativeMarks?: number;
}

export interface QuizQuestionResponse {
  id: string;
  position: number;
  marks: number;
  negativeMarks?: number;
  questionBankQuestionId: string;
  questionPrompt: string;
  questionType: QuestionType;
  difficulty: DifficultyLevel;
  options: QuestionBankOptionResponse[];
}

export interface QuestionBankOptionResponse {
  id: string;
  position: number;
  text: string;
  isCorrect: boolean;
  explanation?: string;
  imageUrl?: string;
  matchText?: string;
  orderIndex?: number;
}

export interface QuestionBankQuestionRequest {
  categoryId?: string;
  topicId?: string;
  type: QuestionType;
  difficulty: DifficultyLevel;
  prompt: string;
  explanation?: string;
  reference?: string;
  imageUrl?: string;
  marks: number;
  negativeMarks?: number;
  estimatedTimeSeconds: number;
  options: QuestionBankOptionRequest[];
  tagIds?: string[];
}

export interface QuestionBankOptionRequest {
  position: number;
  text: string;
  isCorrect: boolean;
  explanation?: string;
  imageUrl?: string;
  matchText?: string;
  orderIndex?: number;
}

export interface QuestionBankQuestionResponse {
  id: string;
  categoryId?: string;
  categoryName?: string;
  topicId?: string;
  topicName?: string;
  type: QuestionType;
  difficulty: DifficultyLevel;
  prompt: string;
  explanation?: string;
  reference?: string;
  imageUrl?: string;
  marks: number;
  negativeMarks?: number;
  estimatedTimeSeconds: number;
  version: number;
  isActive: boolean;
  isApproved: boolean;
  options: QuestionBankOptionResponse[];
  tags: QuestionTagResponse[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface QuestionCategoryResponse {
  id: string;
  name: string;
  description: string;
  iconUrl?: string;
  position: number;
  isActive: boolean;
}

export interface QuestionTopicResponse {
  id: string;
  categoryId: string;
  categoryName: string;
  name: string;
  description: string;
  position: number;
  isActive: boolean;
}

export interface QuestionTagResponse {
  id: string;
  name: string;
  color?: string;
}

export interface PagedQuestionBankResponse {
  items: QuestionBankQuestionResponse[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface QuizAttemptStartResponse {
  attemptId: string;
  quizId: string;
  quizTitle: string;
  timeLimitMinutes: number;
  totalQuestions: number;
  startedAtUtc: string;
  expiresAtUtc?: string;
  questions: QuizDeliveryQuestionResponse[];
}

export interface QuizDeliveryQuestionResponse {
  quizQuestionId: string;
  position: number;
  type: QuestionType;
  prompt: string;
  marks: number;
  options: QuizDeliveryOptionResponse[];
  isMarkedForReview: boolean;
}

export interface QuizDeliveryOptionResponse {
  id: string;
  position: number;
  text: string;
  imageUrl?: string;
  matchText?: string;
  orderIndex?: number;
}

export interface SubmitQuizAnswerRequest {
  quizQuestionId: string;
  selectedOptionIds: string[];
  textAnswer?: string;
  textResponse?: string;
  matchingPairsJson?: string;
  orderingJson?: string;
  caseResponseJson?: string;
  markedForReview: boolean;
}

export interface SubmitQuizRequest {
  answers: SubmitQuizAnswerRequest[];
}

export interface QuizResultResponse {
  attemptId: string;
  scorePercent: number;
  passed: boolean;
  totalMarksObtained: number;
  totalMarksAvailable: number;
  submittedAtUtc: string;
  timeSpentSeconds: number;
  answers: QuizAnswerResultResponse[];
}

export interface QuizAnswerResultResponse {
  quizQuestionId: string;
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

export interface QuizAttemptHistoryResponse {
  id: string;
  quizId: string;
  quizTitle: string;
  attemptNumber: number;
  status: QuizAttemptStatus;
  scorePercent: number;
  passed: boolean;
  startedAtUtc: string;
  submittedAtUtc?: string;
  gradedAtUtc?: string;
  timeSpentSeconds: number;
}

export interface CreateCategoryRequest {
  name: string;
  description: string;
  iconUrl?: string;
  position: number;
}

export interface UpdateCategoryRequest {
  name?: string;
  description?: string;
  iconUrl?: string;
  position?: number;
  isActive?: boolean;
}

export interface CreateTopicRequest {
  categoryId: string;
  name: string;
  description: string;
  position: number;
}

export interface CreateTagRequest {
  name: string;
  color?: string;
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

// Quiz Management (Admin)
export async function listQuizzesAdmin(params: {
  search?: string;
  courseId?: string;
  sectionId?: string;
  lessonId?: string;
  status?: string;
  sort?: string;
  page?: number;
  pageSize?: number;
}): Promise<{ items: QuizResponse[]; page: number; pageSize: number; totalCount: number }> {
  const query = buildQuery({
    search: params.search,
    courseId: params.courseId,
    sectionId: params.sectionId,
    lessonId: params.lessonId,
    status: params.status,
    sort: params.sort,
    page: params.page,
    pageSize: params.pageSize,
  });
  return apiRequest<{ items: QuizResponse[]; page: number; pageSize: number; totalCount: number }>(`/admin/quizzes?${query}`);
}

export async function getQuizAdmin(id: string): Promise<QuizResponse> {
  return apiRequest<QuizResponse>(`/admin/quizzes/${id}`);
}

export async function createQuiz(request: QuizRequest): Promise<{ id: string }> {
  return apiRequest<{ id: string }>('/admin/quizzes', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function updateQuiz(id: string, request: QuizRequest): Promise<void> {
  await apiRequest<void>(`/admin/quizzes/${id}`, {
    method: 'PUT',
    body: JSON.stringify(request),
  });
}

export async function deleteQuiz(id: string): Promise<void> {
  await apiRequest<void>(`/admin/quizzes/${id}`, { method: 'DELETE' });
}

export async function addQuizQuestion(quizId: string, request: { questionBankQuestionId: string; position: number; marks: number; negativeMarks?: number }): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`/admin/quizzes/${quizId}/questions`, {
    method: 'POST',
    body: JSON.stringify({
      questionBankQuestionId: request.questionBankQuestionId,
      position: request.position,
      marks: request.marks,
      negativeMarks: request.negativeMarks,
    }),
  });
}

export async function removeQuizQuestion(quizId: string, questionId: string): Promise<void> {
  await apiRequest<void>(`/admin/quizzes/${quizId}/questions/${questionId}`, { method: 'DELETE' });
}

export async function reorderQuizQuestion(quizId: string, questionId: string, newPosition: number): Promise<void> {
  await apiRequest<void>(`/admin/quizzes/${quizId}/questions/${questionId}/reorder`, {
    method: 'PUT',
    body: JSON.stringify(newPosition),
  });
}

export async function updateQuizQuestionMarks(quizId: string, questionId: string, marks: number, negativeMarks?: number): Promise<void> {
  await apiRequest<void>(`/admin/quizzes/${quizId}/questions/${questionId}/marks`, {
    method: 'PUT',
    body: JSON.stringify({ marks, negativeMarks }),
  });
}

// Quiz Delivery (Student)
export async function startQuiz(quizId: string): Promise<QuizAttemptStartResponse> {
  return apiRequest<QuizAttemptStartResponse>(`/quizzes/${quizId}/start`, { method: 'POST' });
}

export async function getQuizAttempt(quizId: string, attemptId: string): Promise<any> {
  return apiRequest<any>(`/quizzes/${quizId}/attempt/${attemptId}`);
}

export async function submitQuizAnswer(quizId: string, attemptId: string, answer: {
  quizQuestionId: string;
  selectedOptionIds: string[];
  textAnswer?: string;
  textResponse?: string;
  matchingPairsJson?: string;
  orderingJson?: string;
  caseResponseJson?: string;
  markedForReview: boolean;
}): Promise<void> {
  await apiRequest<void>(`/quizzes/${quizId}/attempt/${attemptId}/answer`, {
    method: 'POST',
    body: JSON.stringify({
      quizQuestionId: answer.quizQuestionId,
      selectedOptionIds: answer.selectedOptionIds,
      textAnswer: answer.textAnswer,
      textResponse: answer.textResponse,
      matchingPairsJson: answer.matchingPairsJson,
      orderingJson: answer.orderingJson,
      caseResponseJson: answer.caseResponseJson,
      markedForReview: answer.markedForReview,
    }),
  });
}

export async function submitQuiz(quizId: string, attemptId: string): Promise<any> {
  return apiRequest<any>(`/quizzes/${quizId}/attempt/${attemptId}/submit`, { method: 'POST' });
}

export async function getMyQuizAttempts(params: {
  quizId?: string;
  page?: number;
  pageSize?: number;
}): Promise<{ items: any[]; page: number; pageSize: number; totalCount: number }> {
  const query = buildQuery({
    quizId: params.quizId,
    page: params.page,
    pageSize: params.pageSize,
  });
  return apiRequest<{ items: any[]; page: number; pageSize: number; totalCount: number }>(`/quizzes/my-attempts?${query}`);
}

// Question Bank (Admin)
export async function listQuestionCategories(): Promise<any[]> {
  return apiRequest<any[]>('/admin/question-bank/categories');
}

export async function createCategory(request: CreateCategoryRequest): Promise<{ id: string }> {
  return apiRequest<{ id: string }>('/admin/question-bank/categories', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function updateCategory(id: string, request: any): Promise<void> {
  await apiRequest<void>(`/admin/question-bank/categories/${id}`, {
    method: 'PUT',
    body: JSON.stringify(request),
  });
}

export async function deleteCategory(id: string): Promise<void> {
  await apiRequest<void>(`/admin/question-bank/categories/${id}`, { method: 'DELETE' });
}

export async function getTopics(categoryId: string): Promise<any[]> {
  return apiRequest<any[]>(`/admin/question-bank/categories/${categoryId}/topics`);
}

export async function createTopic(request: CreateTopicRequest): Promise<{ id: string }> {
  return apiRequest<{ id: string }>('/admin/question-bank/topics', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function listQuestionBankQuestions(params: {
  search?: string;
  categoryId?: string;
  topicId?: string;
  type?: string;
  difficulty?: string;
  isApproved?: boolean;
  tag?: string;
  sort?: string;
  page?: number;
  pageSize?: number;
}): Promise<{ items: any[]; page: number; pageSize: number; totalCount: number }> {
  const query = buildQuery({
    search: params.search,
    categoryId: params.categoryId,
    topicId: params.topicId,
    type: params.type,
    difficulty: params.difficulty,
    isApproved: params.isApproved,
    tag: params.tag,
    sort: params.sort,
    page: params.page,
    pageSize: params.pageSize,
  });
  return apiRequest<{ items: any[]; page: number; pageSize: number; totalCount: number }>(`/admin/question-bank/questions?${query}`);
}

export async function getQuestionBankQuestion(id: string): Promise<any> {
  return apiRequest<any>(`/admin/question-bank/questions/${id}`);
}

export async function createQuestionBankQuestion(request: any): Promise<{ id: string }> {
  return apiRequest<{ id: string }>('/admin/question-bank/questions', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function updateQuestionBankQuestion(id: string, request: any): Promise<void> {
  await apiRequest<void>(`/admin/question-bank/questions/${id}`, {
    method: 'PUT',
    body: JSON.stringify(request),
  });
}

export async function approveQuestion(id: string): Promise<void> {
  await apiRequest<void>(`/admin/question-bank/questions/${id}/approve`, { method: 'POST' });
}

export async function duplicateQuestion(id: string): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`/admin/question-bank/questions/${id}/duplicate`, { method: 'POST' });
}

export async function deleteQuestionBankQuestion(id: string): Promise<void> {
  await apiRequest<void>(`/admin/question-bank/questions/${id}`, { method: 'DELETE' });
}

export async function getQuestionTags(): Promise<any[]> {
  return apiRequest<any[]>('/admin/question-bank/tags');
}

export async function createTag(request: CreateTagRequest): Promise<{ id: string }> {
  return apiRequest<{ id: string }>('/admin/question-bank/tags', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}