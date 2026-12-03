import { apiRequest } from '../../services/api';

export interface BookmarkResponse {
  id: string;
  positionSeconds: number;
  label: string | null;
  createdAtUtc: string;
}

export interface AddBookmarkRequest {
  positionSeconds: number;
  label?: string;
}

export interface UpdateBookmarkRequest {
  positionSeconds?: number;
  label?: string;
}

export interface NoteResponse {
  id: string | null;
  content: string | null;
  positionSeconds: number | null;
  updatedAtUtc: string | null;
}

export interface SaveNoteRequest {
  content: string;
  positionSeconds?: number;
}

export interface PlaybackResponse {
  assetId: string;
  playbackUrl: string | null;
  signedPlaybackReference: string | null;
  expiresAtUtc: string;
  durationSeconds: number | null;
  thumbnailUrl: string | null;
  resume: {
    lastPositionSeconds: number;
    totalDurationSeconds: number | null;
    watchedPercent: number;
  } | null;
  subtitles: Array<{
    id: string;
    languageCode: string;
    label: string;
    url: string;
    isDefault: boolean;
    content: string | null;
  }>;
  transcripts: Array<{
    id: string;
    languageCode: string;
    label: string;
    content: string;
  }>;
}

export async function getBookmarks(lessonId: string): Promise<BookmarkResponse[]> {
  return apiRequest<BookmarkResponse[]>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/bookmarks`);
}

export async function addBookmark(lessonId: string, payload: AddBookmarkRequest): Promise<BookmarkResponse> {
  return apiRequest<BookmarkResponse>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/bookmarks`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateBookmark(lessonId: string, bookmarkId: string, payload: UpdateBookmarkRequest): Promise<BookmarkResponse> {
  return apiRequest<BookmarkResponse>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/bookmarks/${encodeURIComponent(bookmarkId)}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteBookmark(lessonId: string, bookmarkId: string): Promise<void> {
  return apiRequest<void>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/bookmarks/${encodeURIComponent(bookmarkId)}`, {
    method: 'DELETE',
  });
}

export async function getLessonNote(lessonId: string): Promise<NoteResponse> {
  return apiRequest<NoteResponse>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/notes`);
}

export async function saveLessonNote(lessonId: string, payload: SaveNoteRequest): Promise<NoteResponse> {
  return apiRequest<NoteResponse>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/notes`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function deleteLessonNote(lessonId: string): Promise<void> {
  return apiRequest<void>(`/api/v1/lessons/${encodeURIComponent(lessonId)}/notes`, {
    method: 'DELETE',
  });
}

export async function getLessonPlayback(lessonId: string): Promise<PlaybackResponse> {
  return apiRequest<PlaybackResponse>(`/learning/lessons/${encodeURIComponent(lessonId)}/video`);
}

export async function saveLessonProgress(lessonId: string, payload: {
  positionSeconds: number;
  durationSeconds: number;
  completed?: boolean;
}): Promise<{ completed: boolean }> {
  return apiRequest<{ completed: boolean }>(`/learning/lessons/${encodeURIComponent(lessonId)}/video/progress`, {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function renewPlaybackToken(lessonId: string): Promise<{ token: string; expires: string }> {
  return apiRequest<{ token: string; expires: string }>(`/learning/lessons/${encodeURIComponent(lessonId)}/video/token/renew`, {
    method: 'POST',
  });
}

export const VIDEO_QUALITY_OPTIONS = [
  { value: 0.5, label: '0.5x' },
  { value: 0.75, label: '0.75x' },
  { value: 1, label: '1x' },
  { value: 1.25, label: '1.25x' },
  { value: 1.5, label: '1.5x' },
  { value: 1.75, label: '1.75x' },
  { value: 2, label: '2x' },
];

export const VIDEO_ACCESS_LEVELS = [
  { value: 'Public', label: 'Public' },
  { value: 'EnrolledStudents', label: 'Enrolled Students' },
  { value: 'InstructorsOnly', label: 'Instructors Only' },
  { value: 'AdministratorsOnly', label: 'Administrators Only' },
];