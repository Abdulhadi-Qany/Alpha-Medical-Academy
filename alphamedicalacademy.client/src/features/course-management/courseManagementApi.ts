import { apiRequest } from '../../services/api';

export interface CourseInstructor {
  userId: string;
  name: string;
  role: string;
  isCourseOwner: boolean;
}

export interface CourseListItem {
  id: string;
  title: string;
  slug: string;
  shortDescription: string;
  thumbnailUrl: string | null;
  department: string;
  category: string;
  subcategory: string | null;
  academicProgram: string | null;
  courseType: string | null;
  difficulty: string;
  language: string;
  durationMinutes: number;
  price: number;
  discountPrice: number | null;
  certificateAvailable: boolean;
  status: string;
  isEditLocked: boolean;
  ownership: string;
  instructorName: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  publishedAtUtc: string | null;
  rejectionReason: string | null;
  instructors: CourseInstructor[];
  sectionCount: number;
  lessonCount: number;
  objectiveCount: number;
  prerequisiteCount: number;
  reviewCount: number;
}

export interface PagedCourseList {
  items: CourseListItem[];
  total: number;
  page: number;
  pageSize: number;
}

export interface CourseDetail {
  id: string;
  title: string;
  slug: string;
  shortDescription: string;
  fullDescription: string;
  thumbnailUrl: string | null;
  promotionalVideoUrl: string | null;
  departmentId: string;
  departmentName: string;
  departmentSlug: string;
  categoryId: string;
  categoryName: string;
  categorySlug: string;
  subcategoryId: string | null;
  subcategoryName: string | null;
  subcategorySlug: string | null;
  academicProgramId: string | null;
  academicProgramName: string | null;
  academicProgramSlug: string | null;
  courseTypeId: string | null;
  courseTypeName: string | null;
  courseTypeSlug: string | null;
  instructorUserId: string | null;
  instructorName: string | null;
  ownership: string;
  difficulty: string;
  language: string;
  durationMinutes: number;
  price: number;
  discountPrice: number | null;
  certificateAvailable: boolean;
  status: string;
  isEditLocked: boolean;
  visibility: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  publishedAtUtc: string | null;
  reviewedAtUtc: string | null;
  rejectionReason: string | null;
  instructors: CourseInstructor[];
  learningObjectives: { id: string; description: string; position: number }[];
  sections: { id: string; title: string; description: string; position: number; lessonCount: number }[];
  prerequisites: { id: string; type: string; requiredCourseId: string | null; requiredCourseTitle: string | null; requiredCertification: string | null; requiredKnowledge: string | null; isMandatory: boolean }[];
  reviews: { id: string; studentUserId: string; studentName: string; rating: number; title: string | null; comment: string | null; isVerifiedPurchase: boolean; createdAtUtc: string }[];
  statusHistory: { id: string; fromStatus: string; toStatus: string; reason: string | null; changedByUserId: string | null; changedByName: string | null; changedAtUtc: string }[];
  completionSettings: {
    requireAllLessons: boolean;
    requireAllAssessments: boolean;
    passingScorePercent: number;
    requireAttendance: boolean;
    minimumAttendancePercent: number;
    certificateEligible: boolean;
    certificateTemplateId: string | null;
  } | null;
}

export interface CreateCourseRequest {
  title: string;
  slug: string;
  shortDescription: string;
  fullDescription: string;
  thumbnailUrl?: string;
  promotionalVideoUrl?: string;
  departmentId: string;
  categoryId: string;
  subcategoryId?: string;
  academicProgramId?: string;
  courseTypeId?: string;
  ownership: string;
  difficulty: string;
  language: string;
  durationMinutes: number;
  price: number;
  discountPrice?: number | null;
  certificateAvailable: boolean;
  learningObjectives?: string[];
  prerequisites?: PrerequisiteRequest[];
  completionSettings?: CompletionSettingsRequest;
}

export interface UpdateCourseRequest {
  title?: string;
  slug?: string;
  shortDescription?: string;
  fullDescription?: string;
  thumbnailUrl?: string;
  promotionalVideoUrl?: string;
  departmentId?: string;
  categoryId?: string;
  subcategoryId?: string;
  academicProgramId?: string;
  courseTypeId?: string;
  ownership?: string;
  difficulty?: string;
  language?: string;
  durationMinutes?: number;
  price?: number;
  discountPrice?: number | null;
  certificateAvailable?: boolean;
  visibility?: string;
  learningObjectives?: string[];
  prerequisites?: PrerequisiteRequest[];
  completionSettings?: CompletionSettingsRequest;
}

export interface PrerequisiteRequest {
  type: string;
  requiredCourseId?: string;
  requiredCertification?: string;
  requiredKnowledge?: string;
  isMandatory: boolean;
}

export interface CompletionSettingsRequest {
  certificateTemplateId?: string;
  requireAllLessons?: boolean;
  requireAllAssessments?: boolean;
  passingScorePercent?: number;
  requireAttendance?: boolean;
  minimumAttendancePercent?: number;
  certificateEligible?: boolean;
}

export interface SubmitForReviewRequest {
  reason?: string;
}

export interface ReviewDecisionRequest {
  reason: string;
}

export interface ArchiveCourseRequest {
  reason: string;
}

export interface DuplicateCourseRequest {
  newTitle?: string;
  newSlug?: string;
}

export interface CourseCreatedResponse {
  id: string;
  slug: string;
}

export interface StatusChangeResponse {
  id: string;
  status: string;
  updatedAtUtc: string;
}

export interface CourseFilters {
  search?: string;
  status?: string;
  departmentId?: string;
  categoryId?: string;
  subcategoryId?: string;
  instructorId?: string;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDir?: string;
}

export async function getCourses(filters: CourseFilters): Promise<PagedCourseList> {
  const params = new URLSearchParams();
  if (filters.search) params.set('search', filters.search);
  if (filters.status) params.set('status', filters.status);
  if (filters.departmentId) params.set('departmentId', filters.departmentId);
  if (filters.categoryId) params.set('categoryId', filters.categoryId);
  if (filters.subcategoryId) params.set('subcategoryId', filters.subcategoryId);
  if (filters.instructorId) params.set('instructorId', filters.instructorId);
  params.set('page', String(filters.page ?? 1));
  params.set('pageSize', String(filters.pageSize ?? 20));
  if (filters.sortBy) params.set('sortBy', filters.sortBy);
  if (filters.sortDir) params.set('sortDir', filters.sortDir);

  return apiRequest<PagedCourseList>(`/course-management?${params.toString()}`);
}

export async function getCourse(id: string): Promise<CourseDetail> {
  return apiRequest<CourseDetail>(`/course-management/${id}`);
}

export interface CourseReadiness {
  percentage: number;
  isReady: boolean;
  missingRequirements: string[];
}

export async function getCourseReadiness(id: string): Promise<CourseReadiness> {
  return apiRequest<CourseReadiness>(`/course-management/${id}/readiness`);
}

export async function createCourse(payload: CreateCourseRequest): Promise<CourseCreatedResponse> {
  return apiRequest<CourseCreatedResponse>('/course-management', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateCourse(id: string, payload: UpdateCourseRequest): Promise<{ id: string; updatedAtUtc: string }> {
  return apiRequest<{ id: string; updatedAtUtc: string }>(`/course-management/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function submitForReview(id: string, payload?: SubmitForReviewRequest): Promise<StatusChangeResponse> {
  return apiRequest<StatusChangeResponse>(`/course-management/${id}/submit-for-review`, {
    method: 'POST',
    body: JSON.stringify(payload ?? {}),
  });
}

export async function approveCourse(id: string, reason: string): Promise<StatusChangeResponse> {
  return apiRequest<StatusChangeResponse>(`/course-management/${id}/approve`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function rejectCourse(id: string, reason: string): Promise<StatusChangeResponse> {
  return apiRequest<StatusChangeResponse>(`/course-management/${id}/reject`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function publishCourse(id: string): Promise<StatusChangeResponse> {
  return apiRequest<StatusChangeResponse>(`/course-management/${id}/publish`, {
    method: 'POST',
  });
}

export async function archiveCourse(id: string, reason: string): Promise<StatusChangeResponse> {
  return apiRequest<StatusChangeResponse>(`/course-management/${id}/archive`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function duplicateCourse(id: string, payload?: DuplicateCourseRequest): Promise<CourseCreatedResponse> {
  return apiRequest<CourseCreatedResponse>(`/course-management/${id}/duplicate`, {
    method: 'POST',
    body: JSON.stringify(payload ?? {}),
  });
}

export interface EditLockRequestResponse {
  id: string;
  courseId: string;
  courseTitle: string;
  requestedByUserId: string;
  requestedByName: string;
  status: string;
  reason: string | null;
  requestedAtUtc: string;
  reviewedAtUtc: string | null;
  reviewComment: string | null;
}

export async function lockCourseEditing(id: string, reason?: string): Promise<StatusChangeResponse> {
  return apiRequest<StatusChangeResponse>(`/course-management/${id}/lock-editing`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function unlockCourseEditing(id: string): Promise<StatusChangeResponse> {
  return apiRequest<StatusChangeResponse>(`/course-management/${id}/unlock-editing`, {
    method: 'POST',
  });
}

export async function requestEditAccess(id: string, reason?: string): Promise<{ id: string; status: string; requestedAtUtc: string }> {
  return apiRequest<{ id: string; status: string; requestedAtUtc: string }>(`/course-management/${id}/request-edit-access`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function getEditLockRequests(status?: string): Promise<EditLockRequestResponse[]> {
  const params = new URLSearchParams();
  if (status) params.set('status', status);
  return apiRequest<EditLockRequestResponse[]>(`/course-management/edit-lock-requests?${params.toString()}`);
}

export async function approveEditLockRequest(id: string, reason: string): Promise<{ id: string; status: string; requestedAtUtc: string }> {
  return apiRequest<{ id: string; status: string; requestedAtUtc: string }>(`/course-management/edit-lock-requests/${id}/approve`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function rejectEditLockRequest(id: string, reason: string): Promise<{ id: string; status: string; requestedAtUtc: string }> {
  return apiRequest<{ id: string; status: string; requestedAtUtc: string }>(`/course-management/edit-lock-requests/${id}/reject`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function deleteCourse(id: string): Promise<void> {
  return apiRequest<void>(`/course-management/${id}`, {
    method: 'DELETE',
  });
}