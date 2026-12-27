import { apiRequest } from '../../services/api';

export interface DepartmentDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  imageUrl: string | null;
  departmentHeadId: string | null;
  departmentHeadName: string | null;
  contactEmail: string | null;
  contactPhone: string | null;
  officeLocation: string | null;
  displayOrder: number;
  isActive: boolean;
  isDeleted: boolean;
  courseCount: number;
  instructorCount: number;
  programCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface DepartmentTreeDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  imageUrl: string | null;
  displayOrder: number;
  isActive: boolean;
  academicPrograms: AcademicProgramSummaryDto[];
  publishedCourseCount: number;
}

export interface AcademicProgramSummaryDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  isActive: boolean;
}

export interface DepartmentDetailDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  imageUrl: string | null;
  departmentHeadId: string | null;
  departmentHeadName: string | null;
  contactEmail: string | null;
  contactPhone: string | null;
  officeLocation: string | null;
  displayOrder: number;
  isActive: boolean;
  isDeleted: boolean;
  courses: DepartmentCourseSummary[];
  instructors: DepartmentInstructorSummary[];
  academicPrograms: DepartmentProgramSummary[];
  courseCount: number;
  instructorCount: number;
  programCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface DepartmentCourseSummary {
  id: string;
  title: string;
  slug: string;
  status: string;
}

export interface DepartmentInstructorSummary {
  id: string;
  name: string;
  email: string;
}

export interface DepartmentProgramSummary {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  isActive: boolean;
}

export interface DepartmentUsageDto {
  id: string;
  name: string;
  courseCount: number;
  publishedCourseCount: number;
  programCount: number;
  activeProgramCount: number;
  instructorCount: number;
}

export interface CreateDepartmentRequest {
  name: string;
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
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
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  imageUrl?: string;
  departmentHeadId?: string;
  contactEmail?: string;
  contactPhone?: string;
  officeLocation?: string;
  displayOrder?: number;
  isActive?: boolean;
}

export interface MergeDepartmentRequest {
  targetDepartmentId: string;
}

export interface DepartmentTreeNode {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  imageUrl: string | null;
  displayOrder: number;
  isActive: boolean;
  academicPrograms: AcademicProgramSummaryDto[];
  publishedCourseCount: number;
}

export async function getDepartments(params?: { includeInactive?: boolean; search?: string; status?: string; page?: number; pageSize?: number }): Promise<{ items: DepartmentDto[]; page: number; pageSize: number; totalCount: number }> {
  const params2 = new URLSearchParams();
  if (params?.includeInactive) params2.set('includeInactive', 'true');
  if (params?.search) params2.set('search', params.search);
  if (params?.status) params2.set('status', params.status);
  if (params?.page) params2.set('page', params.page.toString());
  if (params?.pageSize) params2.set('pageSize', params.pageSize.toString());
  return apiRequest(`/admin/departments?${params2.toString()}`);
}

export async function getDepartmentTree(): Promise<DepartmentTreeDto[]> {
  return apiRequest('/admin/departments/tree');
}

export async function getDepartment(id: string): Promise<DepartmentDetailDto> {
  return apiRequest(`/admin/departments/${id}`);
}

export async function createDepartment(payload: CreateDepartmentRequest): Promise<DepartmentDto> {
  return apiRequest('/admin/departments', { method: 'POST', body: JSON.stringify(payload) });
}

export async function updateDepartment(id: string, payload: UpdateDepartmentRequest): Promise<void> {
  return apiRequest(`/admin/departments/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export async function deleteDepartment(id: string, force = false): Promise<void> {
  return apiRequest(`/admin/departments/${id}?force=${force}`, { method: 'DELETE' });
}

export async function archiveDepartment(id: string): Promise<void> {
  return apiRequest(`/admin/departments/${id}/archive`, { method: 'POST' });
}

export async function activateDepartment(id: string): Promise<void> {
  return apiRequest(`/admin/departments/${id}/activate`, { method: 'POST' });
}

export async function mergeDepartment(id: string, targetDepartmentId: string): Promise<{ message: string }> {
  return apiRequest(`/admin/departments/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetDepartmentId }) });
}

export async function getDepartmentUsage(id: string): Promise<DepartmentUsageDto> {
  return apiRequest(`/admin/departments/${id}/usage`);
}

export async function getDepartmentAudit(entityId?: string, page = 1, pageSize = 50): Promise<{ items: any[]; page: number; pageSize: number; totalCount: number }> {
  const params = new URLSearchParams();
  if (entityId) params.set('entityId', entityId);
  params.set('page', page.toString());
  params.set('pageSize', pageSize.toString());
  return apiRequest(`/admin/departments/audit?${params.toString()}`);
}