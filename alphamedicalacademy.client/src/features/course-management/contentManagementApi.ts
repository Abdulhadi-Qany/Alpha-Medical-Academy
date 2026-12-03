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
  version: number;
  previousVersionId: string | null;
  references: ResourceReferenceDto[];
  caption: string | null;
  altText: string | null;
  contentLanguage: string | null;
  transcript: string | null;
}

export interface ResourceReferenceDto {
  id: string;
  resourceId: string;
  referencedResourceId: string;
  referenceType: string;
  displayOrder: number;
}

export interface ResourceVersionDto {
  id: string;
  version: number;
  title: string;
  description: string;
  filePath: string | null;
  originalFileName: string | null;
  contentType: string | null;
  fileSizeBytes: number;
  changedByUserId: string | null;
  changedByName: string | null;
  changeSummary: string | null;
  createdAtUtc: string;
}

export interface ResourceAuditDto {
  id: string;
  resourceId: string;
  action: string;
  performedByUserId: string;
  performedByName: string;
  details: string | null;
  ipAddress: string | null;
  userAgent: string | null;
  createdAtUtc: string;
}

export interface SignedUrlDto {
  signedUrl: string;
  expiresAtUtc: string;
  resourceId: string;
}

export interface MultipartUploadInitDto {
  uploadId: string;
  partUrls: { partNumber: number; signedUrl: string }[];
  expiresAtUtc: string;
}

export interface MultipartUploadCompleteDto {
  resourceId: string;
  version: number;
}

export interface ExternalLinkValidationDto {
  id: string;
  resourceId: string;
  url: string;
  status: string;
  statusCode: number | null;
  contentType: string | null;
  lastCheckedUtc: string | null;
  consecutiveFailures: number;
  nextCheckUtc: string | null;
  errorMessage: string | null;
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
  caption?: string;
  altText?: string;
  contentLanguage?: string;
}

export interface ReplaceResourceRequest {
  replacementFile: File;
  changeSummary?: string;
  caption?: string;
  altText?: string;
  contentLanguage?: string;
}

export interface UpdateResourceRequest {
  title?: string;
  description?: string;
  resourceType?: string;
  accessLevel?: string;
  isDownloadable?: boolean;
  isPreviewable?: boolean;
  sourceReference?: string;
  caption?: string;
  altText?: string;
  contentLanguage?: string;
  transcript?: string;
}

export interface AddResourceReferenceRequest {
  referencedResourceId: string;
  referenceType: string;
  displayOrder?: number;
}

export interface InitiateMultipartUploadRequest {
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  partSizeBytes?: number;
}

export interface CompleteMultipartUploadRequest {
  uploadId: string;
  parts: { partNumber: number; etag: string }[];
  title: string;
  description?: string;
  resourceType: string;
  accessLevel: string;
  isDownloadable?: boolean;
  isPreviewable?: boolean;
  sourceReference?: string;
  caption?: string;
  altText?: string;
  contentLanguage?: string;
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
  if (payload.caption) formData.append('Caption', payload.caption);
  if (payload.altText) formData.append('AltText', payload.altText);
  if (payload.contentLanguage) formData.append('ContentLanguage', payload.contentLanguage);

  return apiRequest<ResourceDto>(`/api/v1/resources/lesson/${lessonId}/upload`, {
    method: 'POST',
    body: formData,
  });
}

export async function getResource(resourceId: string): Promise<ResourceDto> {
  return apiRequest<ResourceDto>(`/api/v1/resources/${resourceId}`);
}

export async function updateResource(resourceId: string, payload: UpdateResourceRequest): Promise<void> {
  const formData = new FormData();
  if (payload.title) formData.append('Title', payload.title);
  if (payload.description) formData.append('Description', payload.description);
  if (payload.resourceType) formData.append('ResourceType', payload.resourceType);
  if (payload.accessLevel) formData.append('AccessLevel', payload.accessLevel);
  if (payload.isDownloadable !== undefined) formData.append('IsDownloadable', String(payload.isDownloadable));
  if (payload.isPreviewable !== undefined) formData.append('IsPreviewable', String(payload.isPreviewable));
  if (payload.sourceReference) formData.append('SourceReference', payload.sourceReference);
  if (payload.caption) formData.append('Caption', payload.caption);
  if (payload.altText) formData.append('AltText', payload.altText);
  if (payload.contentLanguage) formData.append('ContentLanguage', payload.contentLanguage);
  if (payload.transcript) formData.append('Transcript', payload.transcript);

  return apiRequest<void>(`/api/v1/resources/${resourceId}`, {
    method: 'PUT',
    body: formData,
  });
}

export async function replaceResource(resourceId: string, payload: ReplaceResourceRequest): Promise<ResourceDto> {
  const formData = new FormData();
  formData.append('ReplacementFile', payload.replacementFile);
  if (payload.changeSummary) formData.append('ChangeSummary', payload.changeSummary);
  if (payload.caption) formData.append('Caption', payload.caption);
  if (payload.altText) formData.append('AltText', payload.altText);
  if (payload.contentLanguage) formData.append('ContentLanguage', payload.contentLanguage);

  return apiRequest<ResourceDto>(`/api/v1/resources/${resourceId}/replace`, {
    method: 'POST',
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

export async function getSignedDownloadUrl(resourceId: string, expiresInMinutes?: number): Promise<SignedUrlDto> {
  const params = new URLSearchParams();
  if (expiresInMinutes) params.append('expiresInMinutes', String(expiresInMinutes));
  return apiRequest<SignedUrlDto>(`/api/v1/resources/${resourceId}/signed-url?${params.toString()}`);
}

export async function getSignedPreviewUrl(resourceId: string, expiresInMinutes?: number): Promise<SignedUrlDto> {
  const params = new URLSearchParams();
  if (expiresInMinutes) params.append('expiresInMinutes', String(expiresInMinutes));
  return apiRequest<SignedUrlDto>(`/api/v1/resources/${resourceId}/preview-url?${params.toString()}`);
}

export async function getResourceVersions(resourceId: string): Promise<ResourceVersionDto[]> {
  return apiRequest<ResourceVersionDto[]>(`/api/v1/resources/${resourceId}/versions`);
}

export async function getResourceVersion(resourceId: string, version: number): Promise<ResourceDto> {
  return apiRequest<ResourceDto>(`/api/v1/resources/${resourceId}/versions/${version}`);
}

export async function restoreResourceVersion(resourceId: string, version: number): Promise<ResourceDto> {
  return apiRequest<ResourceDto>(`/api/v1/resources/${resourceId}/versions/${version}/restore`, {
    method: 'POST',
  });
}

export async function getResourceAuditLog(resourceId: string): Promise<ResourceAuditDto[]> {
  return apiRequest<ResourceAuditDto[]>(`/api/v1/resources/${resourceId}/audit`);
}

export async function validateMimeType(contentType: string): Promise<{ isAllowed: boolean; contentType: string }> {
  return apiRequest<{ isAllowed: boolean; contentType: string }>(`/api/v1/resources/validate-mime?contentType=${encodeURIComponent(contentType)}`);
}

export async function initiateMultipartUpload(lessonId: string, payload: InitiateMultipartUploadRequest): Promise<MultipartUploadInitDto> {
  return apiRequest<MultipartUploadInitDto>(`/api/v1/resources/lesson/${lessonId}/multipart/initiate`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function completeMultipartUpload(lessonId: string, payload: CompleteMultipartUploadRequest): Promise<MultipartUploadCompleteDto> {
  return apiRequest<MultipartUploadCompleteDto>(`/api/v1/resources/lesson/${lessonId}/multipart/complete`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function addResourceReference(resourceId: string, payload: AddResourceReferenceRequest): Promise<ResourceReferenceDto> {
  return apiRequest<ResourceReferenceDto>(`/api/v1/resources/${resourceId}/references`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function removeResourceReference(resourceId: string, referenceId: string): Promise<void> {
  return apiRequest<void>(`/api/v1/resources/${resourceId}/references/${referenceId}`, {
    method: 'DELETE',
  });
}

export async function getExternalLinkValidations(resourceId: string): Promise<ExternalLinkValidationDto[]> {
  return apiRequest<ExternalLinkValidationDto[]>(`/api/v1/resources/${resourceId}/link-validations`);
}

export async function triggerLinkValidation(resourceId: string): Promise<{ message: string }> {
  return apiRequest<{ message: string }>(`/api/v1/resources/${resourceId}/link-validations/trigger`, {
    method: 'POST',
  });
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

export const REFERENCE_TYPES = [
  { value: 'Supplements', label: 'Supplements' },
  { value: 'Prerequisite', label: 'Prerequisite' },
  { value: 'Related', label: 'Related' },
  { value: 'Translation', label: 'Translation' },
  { value: 'AlternativeFormat', label: 'Alternative Format' },
  { value: 'Citation', label: 'Citation' },
] as const;