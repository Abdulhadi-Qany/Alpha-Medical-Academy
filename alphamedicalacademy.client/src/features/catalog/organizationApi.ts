import { apiRequest } from '../../services/api';

export interface DepartmentDetail {
  id: string;
  name: string;
  slug: string;
  description: string;
  imageUrl: string | null;
  departmentHeadId: string | null;
  departmentHeadName: string | null;
  contactEmail: string | null;
  contactPhone: string | null;
  officeLocation: string | null;
  displayOrder: number;
  isActive: boolean;
  courses: { id: string; title: string; slug: string; status: string }[];
  instructors: { id: string; name: string; email: string }[];
  academicPrograms: { id: string; name: string; slug: string; isActive: boolean }[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface CreateDepartmentRequest {
  name: string;
  slug?: string;
  description?: string;
  imageUrl?: string;
  departmentHeadId?: string;
  contactEmail?: string;
  contactPhone?: string;
  officeLocation?: string;
  displayOrder?: number;
  isActive?: boolean;
}

export interface UpdateDepartmentRequest {
  name?: string;
  slug?: string;
  description?: string;
  imageUrl?: string;
  departmentHeadId?: string;
  contactEmail?: string;
  contactPhone?: string;
  officeLocation?: string;
  displayOrder?: number;
  isActive?: boolean;
}

export interface CategoryTree {
  id: string;
  name: string;
  slug: string;
  description: string;
  categoryImageUrl: string | null;
  metaTitle: string | null;
  metaDescription: string | null;
  metaKeywords: string | null;
  displayOrder: number;
  isActive: boolean;
  children: CategoryTree[];
  courseCount: number;
  childCount: number;
}

export interface CategoryDetail {
  id: string;
  name: string;
  slug: string;
  description: string;
  parentCategoryId: string | null;
  parentCategoryName: string | null;
  categoryImageUrl: string | null;
  metaTitle: string | null;
  metaDescription: string | null;
  metaKeywords: string | null;
  displayOrder: number;
  isActive: boolean;
  courses: { id: string; title: string; slug: string; department: string; status: string }[];
  childCategories: { id: string; name: string; slug: string; description: string; displayOrder: number; isActive: boolean }[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface CreateCategoryRequest {
  name: string;
  slug?: string;
  description?: string;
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
  slug?: string;
  description?: string;
  parentCategoryId?: string;
  categoryImageUrl?: string;
  metaTitle?: string;
  metaDescription?: string;
  metaKeywords?: string;
  displayOrder?: number;
  isActive?: boolean;
}

export async function getDepartments(): Promise<DepartmentDetail[]> {
  return apiRequest<DepartmentDetail[]>('/api/v1/admin/departments');
}

export async function getDepartment(id: string): Promise<DepartmentDetail> {
  return apiRequest<DepartmentDetail>(`/api/v1/admin/departments/${id}`);
}

export async function createDepartment(payload: CreateDepartmentRequest): Promise<DepartmentDetail> {
  return apiRequest<DepartmentDetail>('/api/v1/admin/departments', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateDepartment(id: string, payload: UpdateDepartmentRequest): Promise<void> {
  return apiRequest<void>(`/api/v1/admin/departments/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteDepartment(id: string): Promise<void> {
  return apiRequest<void>(`/api/v1/admin/departments/${id}`, { method: 'DELETE' });
}

export async function archiveDepartment(id: string): Promise<void> {
  return apiRequest<void>(`/api/v1/admin/departments/${id}/archive`, { method: 'POST' });
}

export async function activateDepartment(id: string): Promise<void> {
  return apiRequest<void>(`/api/v1/admin/departments/${id}/activate`, { method: 'POST' });
}

export async function getCategories(): Promise<CategoryTree[]> {
  return apiRequest<CategoryTree[]>('/api/v1/admin/categories/tree');
}

export async function getCategory(id: string): Promise<CategoryDetail> {
  return apiRequest<CategoryDetail>(`/api/v1/admin/categories/${id}`);
}

export async function createCategory(payload: CreateCategoryRequest): Promise<CategoryDetail> {
  return apiRequest<CategoryDetail>('/api/v1/admin/categories', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updateCategory(id: string, payload: UpdateCategoryRequest): Promise<void> {
  return apiRequest<void>(`/api/v1/admin/categories/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export async function deleteCategory(id: string): Promise<void> {
  return apiRequest<void>(`/api/v1/admin/categories/${id}`, { method: 'DELETE' });
}

export async function archiveCategory(id: string): Promise<void> {
  return apiRequest<void>(`/api/v1/admin/categories/${id}/archive`, { method: 'POST' });
}

export async function activateCategory(id: string): Promise<void> {
  return apiRequest<void>(`/api/v1/admin/categories/${id}/activate`, { method: 'POST' });
}