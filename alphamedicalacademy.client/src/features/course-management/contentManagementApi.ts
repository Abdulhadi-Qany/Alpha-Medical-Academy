import { apiRequest } from '../../services/api';

export interface LessonContentDto {
  id: string;
  title: string;
  description: string;
  content: string | null;
  sanitizedContent: string | null;
  lessonType: string;
  isFreePreview: boolean;
  isRequired: boolean;
  availabilityDateUtc: string | null;
  prerequisiteLessonId: string | null;
  durationMinutes: number;
  position: number;
  sourceReference: string | null;
  medicalDisclaimer: string | null;
  isAiGenerated: boolean | null;
  requiresMedicalReview: boolean | null;
  reviewStatus: string;
  reviewerNotes: string | null;
  medicalAccuracyNotes: string | null;
  medicalSources: MedicalContentSourceDto[];
  accessRules: ContentAccessRuleDto[];
  lastUpdated: string;
}

export interface ContentRevisionDto {
  id: string;
  revisionNumber: number;
  title: string;
  description: string;
  changeSummary: string | null;
  isAiGenerated: boolean | null;
  requiresMedicalReview: boolean | null;
  changedByUserId: string | null;
  changedByName: string | null;
  createdAtUtc: string;
  contentHtml: string | null;
  contentHtmlSanitized: string | null;
}

export interface MedicalContentSourceDto {
  id: string;
  sourceName: string;
  sourceType: string | null;
  sourceUrl: string | null;
  publicationDate: string | null;
  author: string | null;
  citation: string | null;
  isPrimarySource: boolean;
}

export interface ContentAccessRuleDto {
  id: string;
  role: string | null;
  departmentId: string | null;
  requireEnrollment: boolean;
  requirePrerequisite: boolean;
  availableFromUtc: string | null;
  availableUntilUtc: string | null;
}

export interface ResourceDto {
  id: string;
  title: string;
  description: string;
  filePath: string | null;
  originalFileName: string | null;
  contentType: string | null;
  fileSizeBytes: number;
  externalUrl: string | null;
  resourceType: string;
  accessLevel: string;
  isDownloadable: boolean;
  isPreviewable: boolean;
  sourceReference: string | null;
  downloadCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface SaveLessonContentRequest {
  title: string;
  description?: string;
  contentHtml: string;
  sourceReference?: string;
  medicalDisclaimer?: string;
  isAiGenerated: boolean;
  requiresMedicalReview: boolean;
  changeSummary?: string;
}

export interface SubmitReviewRequest {
  notes?: string;
}

export interface ReviewDecisionRequest {
  approved: boolean;
  notes?: string;
}

export interface AddMedicalSourceRequest {
  sourceName: string;
  sourceType?: string;
  sourceUrl?: string;
  publicationDate?: string;
  author?: string;
  citation?: string;
  isPrimarySource: boolean;
}

export interface AddAccessRuleRequest {
  role?: string;
  departmentId?: string;
  requireEnrollment?: boolean;
  requirePrerequisite?: boolean;
  availableFromUtc?: string;
  availableUntilUtc?: string;
}

export interface UploadResourceRequest {
  file: File;
  title: string;
  description?: string;
  resourceType: string;
  accessLevel: string;
  isDownloadable?: boolean;
  isPreviewable?: boolean;
  sourceReference?: string;
}

export async function getLessonContent(lessonId: string): Promise<LessonContentDto> {
  return apiRequest<LessonContentDto>(`/api/v1/lessons/${lessonId}/content`);
}

export async function getContentHistory(lessonId: string): Promise<ContentRevisionDto[]> {
  return apiRequest<ContentRevisionDto[]>(`/api/v1/lessons/${lessonId}/content/history`);
}

export async function saveLessonContent(lessonId: string, payload: SaveLessonContentRequest): Promise<{ revisionId: string; revisionNumber: number; sanitizedContent: string }> {
  return apiRequest<{ revisionId: string; revisionNumber: number; sanitizedContent: string }>(`/api/v1/lessons/${lessonId}/content`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function getContentRevision(lessonId: string, revisionId: string): Promise<ContentRevisionDto & { contentHtml: string; contentHtmlSanitized: string }> {
  return apiRequest<ContentRevisionDto & { contentHtml: string; contentHtmlSanitized: string }>(`/api/v1/lessons/${lessonId}/content/${revisionId}`);
}

export async function submitForReview(lessonId: string, payload?: SubmitReviewRequest): Promise<{ message: string }> {
  return apiRequest<{ message: string }>(`/api/v1/lessons/${lessonId}/review`, {
    method: 'POST',
    body: JSON.stringify(payload ?? {}),
  });
}

export async function reviewDecision(lessonId: string, reviewId: string, payload: ReviewDecisionRequest): Promise<{ message: string }> {
  return apiRequest<{ message: string }>(`/api/v1/lessons/${lessonId}/review/${reviewId}/decision`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function addMedicalSource(lessonId: string, payload: AddMedicalSourceRequest): Promise<MedicalContentSourceDto> {
  return apiRequest<MedicalContentSourceDto>(`/api/v1/lessons/${lessonId}/sources`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function addAccessRule(lessonId: string, payload: AddAccessRuleRequest): Promise<{ ruleId: string }> {
  return apiRequest<{ ruleId: string }>(`/api/v1/lessons/${lessonId}/access-rules`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function getLessonResources(lessonId: string): Promise<ResourceDto[]> {
  return apiRequest<ResourceDto[]>(`/api/v1/resources/lesson/${lessonId}`);
}

export async function uploadResource(lessonId: string, payload: UploadResourceRequest): Promise<ResourceDto> {
  const formData = new FormData();
  formData.append('File', payload.file);
  formData.append('Title', payload.title);
  if (payload.description) formData.append('Description', payload.description);
  formData.append('ResourceType', payload.resourceType);
  formData.append('AccessLevel', payload.accessLevel);
  formData.append('IsDownloadable', String(payload.isDownloadable ?? true));
  formData.append('IsPreviewable', String(payload.isPreviewable ?? true));
  if (payload.sourceReference) formData.append('SourceReference', payload.sourceReference);

  return apiRequest<ResourceDto>(`/api/v1/resources/lesson/${lessonId}/upload`, {
    method: 'POST',
    body: formData,
  });
}

export async function getResource(resourceId: string): Promise<ResourceDto> {
  return apiRequest<ResourceDto>(`/api/v1/resources/${resourceId}`);
}

export async function updateResource(resourceId: string, payload: {
  title?: string;
  description?: string;
  resourceType?: string;
  accessLevel?: string;
  isDownloadable?: boolean;
  isPreviewable?: boolean;
  sourceReference?: string;
  replacementFile?: File;
}): Promise<void> {
  const formData = new FormData();
  if (payload.title) formData.append('Title', payload.title);
  if (payload.description) formData.append('Description', payload.description);
  if (payload.resourceType) formData.append('ResourceType', payload.resourceType);
  if (payload.accessLevel) formData.append('AccessLevel', payload.accessLevel);
  if (payload.isDownloadable !== undefined) formData.append('IsDownloadable', String(payload.isDownloadable));
  if (payload.isPreviewable !== undefined) formData.append('IsPreviewable', String(payload.isPreviewable));
  if (payload.sourceReference) formData.append('SourceReference', payload.sourceReference);
  if (payload.replacementFile) formData.append('ReplacementFile', payload.replacementFile);

  return apiRequest<void>(`/api/v1/resources/${resourceId}`, {
    method: 'PUT',
    body: formData,
  });
}

export async function deleteResource(resourceId: string): Promise<void> {
  return apiRequest<void>(`/api/v1/resources/${resourceId}`, {
    method: 'DELETE',
  });
}

export async function downloadResource(resourceId: string): Promise<void> {
  window.location.href = `/api/v1/resources/${resourceId}/download`;
}

export async function validateMimeType(contentType: string): Promise<{ isAllowed: boolean; contentType: string }> {
  return apiRequest<{ isAllowed: boolean; contentType: string }>(`/api/v1/resources/validate-mime?contentType=${encodeURIComponent(contentType)}`);
}

export const LESSON_TYPES = [
  { value: 'VideoLecture', label: 'Video Lecture' },
  { value: 'TextLesson', label: 'Text Lesson' },
  { value: 'PdfResource', label: 'PDF Resource' },
  { value: 'Presentation', label: 'Presentation' },
  { value: 'AudioLesson', label: 'Audio Lesson' },
  { value: 'ExternalLink', label: 'External Link' },
  { value: 'Quiz', label: 'Quiz' },
  { value: 'Assignment', label: 'Assignment' },
  { value: 'PracticalActivity', label: 'Practical Activity' },
  { value: 'Interactive', label: 'Interactive Activity' },
  { value: 'Embedded', label: 'Embedded Content' },
] as const;

export const RESOURCE_TYPES = [
  { value: 'Document', label: 'Document' },
  { value: 'Presentation', label: 'Presentation' },
  { value: 'Image', label: 'Image' },
  { value: 'Audio', label: 'Audio' },
  { value: 'Video', label: 'Video' },
  { value: 'Worksheet', label: 'Worksheet' },
  { value: 'StudyGuide', label: 'Study Guide' },
  { value: 'MedicalDiagram', label: 'Medical Diagram' },
  { value: 'Reference', label: 'Reference' },
  { value: 'Other', label: 'Other' },
] as const;

export const ACCESS_LEVELS = [
  { value: 'Public', label: 'Public' },
  { value: 'EnrolledStudents', label: 'Enrolled Students' },
  { value: 'InstructorsOnly', label: 'Instructors Only' },
  { value: 'AdministratorsOnly', label: 'Administrators Only' },
] as const;