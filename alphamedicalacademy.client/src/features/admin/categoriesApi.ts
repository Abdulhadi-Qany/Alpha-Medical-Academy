import { apiRequest } from '../../services/api';

export interface CategoryDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  parentCategoryId: string | null;
  parentCategoryName: string | null;
  categoryImageUrl: string | null;
  metaTitle: string | null;
  metaDescription: string | null;
  metaKeywords: string | null;
  displayOrder: number;
  isActive: boolean;
  isDeleted: boolean;
  courseCount: number;
  childCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface CategoryTreeDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  categoryImageUrl: string | null;
  metaTitle: string | null;
  metaDescription: string | null;
  metaKeywords: string | null;
  displayOrder: number;
  isActive: boolean;
  children: CategoryTreeDto[];
  courseCount: number;
  childCount: number;
  subcategories: SubcategorySummaryDto[];
}

export interface SubcategorySummaryDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
}

export interface CategoryDetailDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  parentCategoryId: string | null;
  parentCategoryName: string | null;
  categoryImageUrl: string | null;
  metaTitle: string | null;
  metaDescription: string | null;
  metaKeywords: string | null;
  displayOrder: number;
  isActive: boolean;
  isDeleted: boolean;
  courses: CategoryCourseSummary[];
  childCategories: CategorySummary[];
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface CategoryCourseSummary {
  id: string;
  title: string;
  slug: string;
  department: string;
  status: string;
}

export interface CategorySummary {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  displayOrder: number;
  isActive: boolean;
}

export interface CategoryUsageDto {
  id: string;
  name: string;
  courseCount: number;
  publishedCourseCount: number;
  childCount: number;
  activeChildCount: number;
}

export interface CreateCategoryRequest {
  name: string;
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  parentCategoryId?: string;
  categoryImageUrl?: string;
  metaTitle?: string;
  metaDescription?: string;
  metaKeywords?: string;
  displayOrder?: number;
  isActive?: boolean;
}

export interface UpdateCategoryRequest {
  name?: string;
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  parentCategoryId?: string;
  categoryImageUrl?: string;
  metaTitle?: string;
  metaDescription?: string;
  metaKeywords?: string;
  displayOrder?: number;
  isActive?: boolean;
}

export interface MergeCategoryRequest {
  targetCategoryId: string;
}

export async function getCategories(params?: { includeInactive?: boolean; parentId?: string; search?: string; status?: string; page?: number; pageSize?: number }): Promise<{ items: CategoryDto[]; page: number; pageSize: number; totalCount: number }> {
  const params2 = new URLSearchParams();
  if (params?.includeInactive) params2.set('includeInactive', 'true');
  if (params?.parentId) params2.set('parentId', params.parentId);
  if (params?.search) params2.set('search', params.search);
  if (params?.status) params2.set('status', params.status);
  if (params?.page) params2.set('page', params.page.toString());
  if (params?.pageSize) params2.set('pageSize', params.pageSize.toString());
  return apiRequest(`/admin/categories?${params2.toString()}`);
}

export async function getCategoryTree(includeInactive = false): Promise<any[]> {
  return apiRequest(`/admin/categories/tree?includeInactive=${includeInactive}`);
}

export async function getCategory(id: string): Promise<any> {
  return apiRequest(`/admin/categories/${id}`);
}

export async function createCategory(payload: any): Promise<any> {
  return apiRequest('/admin/categories', { method: 'POST', body: JSON.stringify(payload) });
}

export async function updateCategory(id: string, payload: any): Promise<void> {
  return apiRequest(`/admin/categories/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export async function deleteCategory(id: string, force = false): Promise<void> {
  return apiRequest(`/admin/categories/${id}?force=${force}`, { method: 'DELETE' });
}

export async function archiveCategory(id: string): Promise<void> {
  return apiRequest(`/admin/categories/${id}/archive`, { method: 'POST' });
}

export async function activateCategory(id: string): Promise<void> {
  return apiRequest(`/admin/categories/${id}/activate`, { method: 'POST' });
}

export async function mergeCategory(id: string, targetCategoryId: string): Promise<{ message: string }> {
  return apiRequest(`/admin/categories/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetCategoryId }) });
}

export async function getCategoryUsage(id: string): Promise<any> {
  return apiRequest(`/admin/categories/${id}/usage`);
}

export async function getCategoryAudit(entityId?: string, page = 1, pageSize = 50): Promise<any> {
  const params = new URLSearchParams();
  if (entityId) params.set('entityId', entityId);
  params.set('page', page.toString());
  params.set('pageSize', pageSize.toString());
  return apiRequest(`/admin/categories/audit?${params.toString()}`);
}