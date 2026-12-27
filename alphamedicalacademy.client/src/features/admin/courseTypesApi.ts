import { apiRequest } from '../../services/api';

export interface CourseTypeDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  isActive: boolean;
  isDeleted: boolean;
  displayOrder: number;
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface CourseTypeDetailDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  isActive: boolean;
  isDeleted: boolean;
  displayOrder: number;
  courses: CourseTypeCourseSummary[];
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface CourseTypeCourseSummary {
  id: string;
  title: string;
  slug: string;
  status: string;
}

export interface CourseTypeUsageDto {
  id: string;
  name: string;
  courseCount: number;
  publishedCourseCount: number;
}

export interface CreateCourseTypeRequest {
  name: string;
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  isActive?: boolean;
  displayOrder?: number;
}

export interface UpdateCourseTypeRequest {
  name?: string;
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  isActive?: boolean;
  displayOrder?: number;
}

export interface MergeCourseTypeRequest {
  targetCourseTypeId: string;
}

export async function getCourseTypes(params?: { includeInactive?: boolean; search?: string; status?: string; page?: number; pageSize?: number }): Promise<{ items: any[]; page: number; pageSize: number; totalCount: number }> {
  const params2 = new URLSearchParams();
  if (params?.includeInactive) params2.set('includeInactive', 'true');
  if (params?.search) params2.set('search', params.search);
  if (params?.status) params2.set('status', params.status);
  if (params?.page) params2.set('page', params.page.toString());
  if (params?.pageSize) params2.set('pageSize', params.pageSize.toString());
  return apiRequest(`/admin/course-types?${params2.toString()}`);
}

export async function getCourseType(id: string): Promise<any> {
  return apiRequest(`/admin/course-types/${id}`);
}

export async function createCourseType(payload: any): Promise<any> {
  return apiRequest('/admin/course-types', { method: 'POST', body: JSON.stringify(payload) });
}

export async function updateCourseType(id: string, payload: any): Promise<void> {
  return apiRequest(`/admin/course-types/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export async function deleteCourseType(id: string, force = false): Promise<void> {
  return apiRequest(`/admin/course-types/${id}?force=${force}`, { method: 'DELETE' });
}

export async function archiveCourseType(id: string): Promise<void> {
  return apiRequest(`/admin/course-types/${id}/archive`, { method: 'POST' });
}

export async function activateCourseType(id: string): Promise<void> {
  return apiRequest(`/admin/course-types/${id}/activate`, { method: 'POST' });
}

export async function mergeCourseType(id: string, targetCourseTypeId: string): Promise<{ message: string }> {
  return apiRequest(`/admin/course-types/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetCourseTypeId }) });
}

export async function getCourseTypeUsage(id: string): Promise<any> {
  return apiRequest(`/admin/course-types/${id}/usage`);
}

export async function getCourseTypeAudit(entityId?: string, page = 1, pageSize = 50): Promise<any> {
  const params = new URLSearchParams();
  if (entityId) params.set('entityId', entityId);
  params.set('page', page.toString());
  params.set('pageSize', pageSize.toString());
  return apiRequest(`/admin/course-types/audit?${params.toString()}`);
}