import { apiRequest } from '../../services/api';

export type LibraryCourseStatus =
  | 'Draft'
  | 'PendingReview'
  | 'Approved'
  | 'Published'
  | 'Unpublished'
  | 'Rejected'
  | 'Archived';

export interface CourseLibraryItem {
  id: string;
  title: string;
  slug: string;
  shortDescription: string;
  thumbnailUrl: string | null;
  department: string;
  category: string;
  subcategory: string | null;
  difficulty: string;
  language: string;
  status: LibraryCourseStatus;
  createdAtUtc: string;
  updatedAtUtc: string;
  publishedAtUtc: string | null;
  sectionCount: number;
  lessonCount: number;
  studentCount: number;
  contentReadinessPercent: number;
}

export interface PagedCourseLibrary {
  items: CourseLibraryItem[];
  total: number;
  page: number;
  pageSize: number;
}

export interface CourseStatistics {
  total: number;
  published: number;
  draft: number;
  pendingReview: number;
  needsRevision: number;
  archived: number;
  approved: number;
  authorizedTeachingAssignments: number;
}

export interface LibraryDepartment {
  id: string;
  name: string;
  nameFa?: string | null;
  namePs?: string | null;
  slug: string;
}

export interface LibraryCategory {
  id: string;
  name: string;
  nameFa?: string | null;
  namePs?: string | null;
  slug: string;
}

export interface CourseListQuery {
  search?: string;
  status?: LibraryCourseStatus | '';
  page: number;
  pageSize: number;
  sortBy: string;
  sortDir: 'asc' | 'desc';
}

export interface CreateCourseDraftInput {
  title: string;
  shortDescription?: string;
  difficulty: 'Beginner' | 'Intermediate' | 'Advanced';
  departmentId: string;
  categoryId: string;
  language?: string;
}

export async function listLibraryCourses(query: CourseListQuery): Promise<PagedCourseLibrary> {
  const params = new URLSearchParams();
  if (query.search) params.set('search', query.search);
  if (query.status) params.set('status', query.status);
  params.set('page', String(query.page));
  params.set('pageSize', String(query.pageSize));
  params.set('sortBy', query.sortBy);
  params.set('sortDir', query.sortDir);
  return apiRequest<PagedCourseLibrary>(`/course-management?${params.toString()}`);
}

export async function getCourseStatistics(): Promise<CourseStatistics> {
  return apiRequest<CourseStatistics>('/course-management/statistics');
}

export async function createCourseDraft(input: CreateCourseDraftInput): Promise<{ id: string; slug: string; title: string }> {
  const title = input.title.trim();
  const description = input.shortDescription?.trim() ?? '';
  const created = await apiRequest<{ id: string; slug: string; title: string }>('/instructor/courses', {
    method: 'POST',
    body: JSON.stringify({
      title,
      shortDescription: description,
      difficulty: input.difficulty,
      departmentId: input.departmentId,
      categoryId: input.categoryId,
      language: input.language ?? 'en',
    }),
  });
  return { id: created.id, slug: created.slug, title: created.title || title };
}

export async function duplicateCourse(id: string): Promise<{ id: string; slug: string }> {
  return apiRequest<{ id: string; slug: string }>(`/course-management/${id}/duplicate`, {
    method: 'POST',
    body: JSON.stringify({}),
  });
}

export async function archiveCourse(id: string, reason: string): Promise<void> {
  await apiRequest<unknown>(`/course-management/${id}/archive`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function deleteDraftCourse(id: string): Promise<void> {
  await apiRequest<void>(`/course-management/${id}`, { method: 'DELETE' });
}

export async function getLibraryDepartments(): Promise<LibraryDepartment[]> {
  return apiRequest<LibraryDepartment[]>('/departments');
}

export async function getLibraryCategories(): Promise<LibraryCategory[]> {
  return apiRequest<LibraryCategory[]>('/categories');
}
