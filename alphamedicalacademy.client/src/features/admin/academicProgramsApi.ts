import { apiRequest } from '../../services/api';

export interface AcademicProgramDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  departmentId: string;
  departmentName: string;
  programImageUrl: string | null;
  durationYears: number;
  totalCredits: number;
  isActive: boolean;
  isDeleted: boolean;
  displayOrder: number;
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface AcademicProgramDetailDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  departmentId: string;
  departmentName: string;
  programImageUrl: string | null;
  durationYears: number;
  totalCredits: number;
  isActive: boolean;
  isDeleted: boolean;
  displayOrder: number;
  courses: AcademicProgramCourseSummary[];
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface AcademicProgramCourseSummary {
  id: string;
  title: string;
  slug: string;
  status: string;
}

export interface AcademicProgramUsageDto {
  id: string;
  name: string;
  departmentName: string;
  courseCount: number;
  publishedCourseCount: number;
}

export interface CreateAcademicProgramRequest {
  name: string;
  nameFa?: string;
  namePs?: string;
  departmentId: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  programImageUrl?: string;
  durationYears?: number;
  totalCredits?: number;
  isActive?: boolean;
  displayOrder?: number;
}

export interface UpdateAcademicProgramRequest {
  name?: string;
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  programImageUrl?: string;
  durationYears?: number;
  totalCredits?: number;
  isActive?: boolean;
  displayOrder?: number;
}

export interface MergeAcademicProgramRequest {
  targetAcademicProgramId: string;
}

export async function getAcademicPrograms(params?: { includeInactive?: boolean; departmentId?: string; search?: string; page?: number; pageSize?: number }): Promise<{ items: any[]; page: number; pageSize: number; totalCount: number }> {
  const params2 = new URLSearchParams();
  if (params?.includeInactive) params2.set('includeInactive', 'true');
  if (params?.departmentId) params2.set('departmentId', params.departmentId);
  if (params?.search) params2.set('search', params.search);
  if (params?.page) params2.set('page', params.page.toString());
  if (params?.pageSize) params2.set('pageSize', params.pageSize.toString());
  return apiRequest(`/admin/academic-programs?${params2.toString()}`);
}

export async function getAcademicProgram(id: string): Promise<any> {
  return apiRequest(`/admin/academic-programs/${id}`);
}

export async function createAcademicProgram(payload: any): Promise<any> {
  return apiRequest('/admin/academic-programs', { method: 'POST', body: JSON.stringify(payload) });
}

export async function updateAcademicProgram(id: string, payload: any): Promise<void> {
  return apiRequest(`/admin/academic-programs/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export async function deleteAcademicProgram(id: string, force = false): Promise<void> {
  return apiRequest(`/admin/academic-programs/${id}?force=${force}`, { method: 'DELETE' });
}

export async function archiveAcademicProgram(id: string): Promise<void> {
  return apiRequest(`/admin/academic-programs/${id}/archive`, { method: 'POST' });
}

export async function activateAcademicProgram(id: string): Promise<void> {
  return apiRequest(`/admin/academic-programs/${id}/activate`, { method: 'POST' });
}

export async function mergeAcademicProgram(id: string, targetAcademicProgramId: string): Promise<{ message: string }> {
  return apiRequest(`/admin/academic-programs/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetAcademicProgramId }) });
}

export async function getAcademicProgramUsage(id: string): Promise<any> {
  return apiRequest(`/admin/academic-programs/${id}/usage`);
}

export async function getAcademicProgramAudit(entityId?: string, page = 1, pageSize = 50): Promise<any> {
  const params = new URLSearchParams();
  if (entityId) params.set('entityId', entityId);
  params.set('page', page.toString());
  params.set('pageSize', pageSize.toString());
  return apiRequest(`/admin/academic-programs/audit?${params.toString()}`);
}