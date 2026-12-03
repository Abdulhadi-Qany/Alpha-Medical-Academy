import { apiRequest } from '../../services/api';

export interface SubcategoryDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  categoryId: string;
  categoryName: string;
  isActive: boolean;
  isDeleted: boolean;
  displayOrder: number;
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface SubcategoryDetailDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  categoryId: string;
  categoryName: string;
  isActive: boolean;
  isDeleted: boolean;
  displayOrder: number;
  courses: SubcategoryCourseSummary[];
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface SubcategoryCourseSummary {
  id: string;
  title: string;
  slug: string;
  status: string;
}

export interface SubcategoryUsageDto {
  id: string;
  name: string;
  categoryName: string;
  courseCount: number;
  publishedCourseCount: number;
}

export interface CreateSubcategoryRequest {
  name: string;
  nameFa?: string;
  namePs?: string;
  categoryId: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  isActive?: boolean;
  displayOrder?: number;
}

export interface UpdateSubcategoryRequest {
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

export interface MergeSubcategoryRequest {
  targetSubcategoryId: string;
}

export async function getSubcategories(params?: { includeInactive?: boolean; categoryId?: string; search?: string; page?: number; pageSize?: number }): Promise<{ items: any[]; page: number; pageSize: number; totalCount: number }> {
  const params2 = new URLSearchParams();
  if (params?.includeInactive) params2.set('includeInactive', 'true');
  if (params?.categoryId) params2.set('categoryId', params.categoryId);
  if (params?.search) params2.set('search', params.search);
  if (params?.page) params2.set('page', params.page.toString());
  if (params?.pageSize) params2.set('pageSize', params.pageSize.toString());
  return apiRequest(`/admin/subcategories?${params2.toString()}`);
}

export async function getSubcategory(id: string): Promise<any> {
  return apiRequest(`/admin/subcategories/${id}`);
}

export async function createSubcategory(payload: any): Promise<any> {
  return apiRequest('/admin/subcategories', { method: 'POST', body: JSON.stringify(payload) });
}

export async function updateSubcategory(id: string, payload: any): Promise<void> {
  return apiRequest(`/admin/subcategories/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export async function deleteSubcategory(id: string, force = false): Promise<void> {
  return apiRequest(`/admin/subcategories/${id}?force=${force}`, { method: 'DELETE' });
}

export async function archiveSubcategory(id: string): Promise<void> {
  return apiRequest(`/admin/subcategories/${id}/archive`, { method: 'POST' });
}

export async function activateSubcategory(id: string): Promise<void> {
  return apiRequest(`/admin/subcategories/${id}/activate`, { method: 'POST' });
}

export async function mergeSubcategory(id: string, targetSubcategoryId: string): Promise<{ message: string }> {
  return apiRequest(`/admin/subcategories/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetSubcategoryId }) });
}

export async function getSubcategoryUsage(id: string): Promise<any> {
  return apiRequest(`/admin/subcategories/${id}/usage`);
}

export async function getSubcategoryAudit(entityId?: string, page = 1, pageSize = 50): Promise<any> {
  const params = new URLSearchParams();
  if (entityId) params.set('entityId', entityId);
  params.set('page', page.toString());
  params.set('pageSize', pageSize.toString());
  return apiRequest(`/admin/subcategories/audit?${params.toString()}`);
}