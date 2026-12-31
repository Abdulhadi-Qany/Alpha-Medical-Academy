import { apiRequest } from '../../services/api';

export interface ResourceDto {
  id: string;
  title: string;
  url: string | null;
  filePath: string | null;
  contentType: string | null;
  fileSizeBytes: number;
}

export interface AssessmentDto {
  id: string;
  title: string;
  passingScorePercent: number;
}

export interface LessonDto {
  id: string;
  title: string;
  description: string;
  content: string | null;
  videoUrl: string | null;
  externalUrl: string | null;
  resourceUrl: string | null;
  lessonType: string;
  isFreePreview: boolean;
  isRequired: boolean;
  availabilityDateUtc: string | null;
  prerequisiteLessonId: string | null;
  durationMinutes: number;
  position: number;
  resources: ResourceDto[];
  assessment: AssessmentDto | null;
}

export interface SectionDto {
  id: string;
  title: string;
  description: string;
  learningObjectives: string[];
  isAvailable: boolean;
  availabilityDateUtc: string | null;
  completionRequirements: Record<string, unknown>;
  position: number;
  lessons: LessonDto[];
}

export interface CurriculumDto {
  courseId: string;
  sections: SectionDto[];
}

export interface CurriculumPreviewDto {
  courseId: string;
  courseTitle: string;
  courseDescription: string;
  thumbnailUrl: string | null;
  status: string;
  sections: SectionDto[];
}

export interface CreateSectionRequest {
  courseId: string;
  title: string;
  description?: string;
  learningObjectives?: string[];
  isAvailable?: boolean;
  availabilityDateUtc?: string;
  completionRequirements?: Record<string, unknown>;
}

export interface UpdateSectionRequest {
  title?: string;
  description?: string;
  learningObjectives?: string[];
  isAvailable?: boolean;
  availabilityDateUtc?: string;
  completionRequirements?: Record<string, unknown>;
}

export interface CreateLessonRequest {
  sectionId: string;
  title: string;
  description?: string;
  content?: string;
  videoUrl?: string;
  externalUrl?: string;
  resourceUrl?: string;
  lessonType: string;
  isFreePreview?: boolean;
  isRequired?: boolean;
  availabilityDateUtc?: string;
  prerequisiteLessonId?: string;
  durationMinutes?: number;
}

export interface UpdateLessonRequest {
  title?: string;
  description?: string;
  content?: string;
  videoUrl?: string;
  externalUrl?: string;
  resourceUrl?: string;
  lessonType?: string;
  isFreePreview?: boolean;
  isRequired?: boolean;
  availabilityDateUtc?: string;
  prerequisiteLessonId?: string;
  durationMinutes?: number;
}

export interface ReorderSectionsRequest {
  courseId: string;
  order: string[];
}

export interface ReorderLessonsRequest {
  lessonIds: string[];
}

export interface MoveLessonRequest {
  lessonId: string;
  targetSectionId: string;
}

export interface ValidationResult {
  isValid: boolean;
  errors: string[];
}

export async function getCurriculum(courseId: string): Promise<CurriculumDto> {
  return apiRequest<CurriculumDto>(`/curriculum/${courseId}`);
}

export async function getCurriculumPreview(courseId: string): Promise<CurriculumPreviewDto> {
  return apiRequest<CurriculumPreviewDto>(`/curriculum/${courseId}/preview`);
}

export async function createSection(payload: CreateSectionRequest): Promise<SectionDto> {
  return apiRequest<SectionDto>('/curriculum/sections', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateSection(sectionId: string, payload: UpdateSectionRequest): Promise<SectionDto> {
  return apiRequest<SectionDto>(`/curriculum/sections/${sectionId}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteSection(sectionId: string): Promise<void> {
  return apiRequest<void>(`/curriculum/sections/${sectionId}`, { method: 'DELETE' });
}

export async function duplicateSection(sectionId: string): Promise<{ sectionId: string }> {
  return apiRequest<{ sectionId: string }>(`/curriculum/sections/${sectionId}/duplicate`, {
    method: 'POST',
  });
}

export async function reorderSections(courseId: string, order: string[]): Promise<{ message: string }> {
  return apiRequest<{ message: string }>('/curriculum/sections/reorder', {
    method: 'POST',
    body: JSON.stringify({ courseId, order }),
  });
}

export async function createLesson(payload: CreateLessonRequest): Promise<LessonDto> {
  return apiRequest<LessonDto>('/curriculum/lessons', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateLesson(lessonId: string, payload: UpdateLessonRequest): Promise<LessonDto> {
  return apiRequest<LessonDto>(`/curriculum/lessons/${lessonId}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteLesson(lessonId: string): Promise<void> {
  return apiRequest<void>(`/curriculum/lessons/${lessonId}`, { method: 'DELETE' });
}

export async function duplicateLesson(lessonId: string): Promise<{ lessonId: string }> {
  return apiRequest<{ lessonId: string }>(`/curriculum/lessons/${lessonId}/duplicate`, {
    method: 'POST',
  });
}

export async function reorderLessons(lessonIds: string[]): Promise<{ message: string }> {
  return apiRequest<{ message: string }>('/curriculum/lessons/reorder', {
    method: 'POST',
    body: JSON.stringify({ lessonIds }),
  });
}

export async function moveLesson(lessonId: string, targetSectionId: string): Promise<{ message: string }> {
  return apiRequest<{ message: string }>('/curriculum/lessons/move', {
    method: 'POST',
    body: JSON.stringify({ lessonId, targetSectionId }),
  });
}

export async function validateCurriculum(courseId: string): Promise<ValidationResult> {
  return apiRequest<ValidationResult>(`/curriculum/${courseId}/validate`, { method: 'POST' });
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
];