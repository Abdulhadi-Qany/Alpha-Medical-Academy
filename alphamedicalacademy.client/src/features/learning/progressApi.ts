import { apiRequest } from '../../services/api';

export type BookmarkType = 'Lesson' | 'Resource' | 'VideoPosition';

export interface BookmarkResponse {
  id: string;
  lessonId: string;
  lessonTitle?: string | null;
  type: BookmarkType;
  resourceId?: string | null;
  videoPositionSeconds?: number | null;
  note?: string | null;
  createdAtUtc: string;
}

export interface AddBookmarkRequest {
  lessonId: string;
  type: BookmarkType;
  resourceId?: string;
  videoPositionSeconds?: number;
  note?: string;
}

export interface UpdateBookmarkRequest {
  note?: string;
  videoPositionSeconds?: number;
}

export interface AchievementResponse {
  id: string;
  code: string;
  title: string;
  description: string;
  iconUrl?: string | null;
  category: string;
  trigger: string;
  triggerThreshold: number;
  triggerMetadata?: string | null;
  xpReward: number;
  isActive: boolean;
}

export interface EarnedAchievementResponse {
  id: string;
  achievementId: string;
  code: string;
  title: string;
  description: string;
  iconUrl?: string | null;
  category: string;
  xpReward: number;
  earnedAtUtc: string;
}

export interface ProgressOverviewResponse {
  totalCourses: number;
  activeCourses: number;
  completedCourses: number;
  totalLessonsCompleted: number;
  totalWatchTimeMinutes: number;
  totalAccessCount: number;
  assessmentsTaken: number;
  assessmentsPassed: number;
  averageScore: number;
  notesCount: number;
  bookmarksCount: number;
  currentStreakDays: number;
  longestStreakDays: number;
  lastActivityAtUtc?: string | null;
  courseProgress: CourseProgressSummaryResponse[];
}

export interface DailyStudyTimeResponse {
  date: string;
  minutes: number;
}

export interface CourseProgressDetailResponse {
  courseId: string;
  courseTitle: string;
  lessonsCompleted: number;
  totalLessons: number;
  assessmentsPassed: number;
  totalAssessments: number;
  progressPercent: number;
  totalWatchTimeMinutes: number;
  lastAccessedAtUtc?: string | null;
}

export interface CourseProgressSummaryResponse {
  courseId: string;
  courseTitle: string;
  status: number;
  lessonsCompleted: number;
  totalLessons: number;
  progressPercent: number;
}

export interface StreakResponse {
  currentStreak: number;
  longestStreak: number;
}

export async function getBookmarks(lessonId?: string, type?: BookmarkType): Promise<BookmarkResponse[]> {
  const params = new URLSearchParams();
  if (lessonId) params.set('lessonId', lessonId);
  if (type) params.set('type', type);
  return apiRequest<BookmarkResponse[]>(`/bookmarks?${params.toString()}`);
}

export async function addBookmark(request: AddBookmarkRequest): Promise<BookmarkResponse> {
  return apiRequest<BookmarkResponse>('/bookmarks', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function removeBookmark(id: string): Promise<void> {
  await apiRequest<void>(`/bookmarks/${id}`, { method: 'DELETE' });
}

export async function updateBookmark(id: string, request: UpdateBookmarkRequest): Promise<BookmarkResponse> {
  return apiRequest<BookmarkResponse>(`/bookmarks/${id}`, {
    method: 'PATCH',
    body: JSON.stringify(request),
  });
}

export async function getAllAchievements(): Promise<AchievementResponse[]> {
  return apiRequest<AchievementResponse[]>('/achievements');
}

export async function getMyAchievements(): Promise<EarnedAchievementResponse[]> {
  return apiRequest<EarnedAchievementResponse[]>('/achievements/mine');
}

export async function evaluateAchievements(): Promise<EarnedAchievementResponse[]> {
  return apiRequest<EarnedAchievementResponse[]>('/achievements/evaluate', { method: 'POST' });
}

export async function getProgressOverview(): Promise<ProgressOverviewResponse> {
  return apiRequest<ProgressOverviewResponse>('/progress/overview');
}

export async function getStudyTime(days = 30): Promise<DailyStudyTimeResponse[]> {
  return apiRequest<DailyStudyTimeResponse[]>(`/progress/study-time?days=${days}`);
}

export async function getCourseProgress(courseId: string): Promise<CourseProgressDetailResponse> {
  return apiRequest<CourseProgressDetailResponse>(`/progress/course/${courseId}`);
}

export async function getStreak(): Promise<StreakResponse> {
  return apiRequest<StreakResponse>('/progress/streak');
}