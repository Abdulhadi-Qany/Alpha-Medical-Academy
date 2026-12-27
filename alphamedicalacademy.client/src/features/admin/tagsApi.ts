import { apiRequest } from '../../services/api';

export const TagType = {
  Topic: 'Topic',
  Level: 'Level',
  Language: 'Language',
  Audience: 'Audience',
  LearningFormat: 'LearningFormat',
  Specialty: 'Specialty',
} as const;

export type TagType = typeof TagType[keyof typeof TagType];

export interface TagDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  type: TagType;
  color: string;
  isActive: boolean;
  isSystem: boolean;
  isDeleted: boolean;
  displayOrder: number;
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface TagDetailDto {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  type: TagType;
  color: string;
  isActive: boolean;
  isSystem: boolean;
  isDeleted: boolean;
  displayOrder: number;
  courses: TagCourseSummary[];
  courseCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface TagCourseSummary {
  id: string;
  title: string;
  slug: string;
}

export interface TagUsageDto {
  id: string;
  name: string;
  type: TagType;
  courseCount: number;
  publishedCourseCount: number;
}

export interface CreateTagRequest {
  name: string;
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  type: TagType;
  color?: string;
  isActive?: boolean;
  displayOrder?: number;
}

export interface UpdateTagRequest {
  name?: string;
  nameFa?: string;
  namePs?: string;
  slug?: string;
  description?: string;
  descriptionFa?: string;
  descriptionPs?: string;
  type?: TagType;
  color?: string;
  isActive?: boolean;
  displayOrder?: number;
}

export interface MergeTagRequest {
  targetTagId: string;
}

export async function getTags(params?: { type?: TagType; includeInactive?: boolean; search?: string; status?: string; page?: number; pageSize?: number }): Promise<{ items: any[]; page: number; pageSize: number; totalCount: number }> {
  const params2 = new URLSearchParams();
  if (params?.type) params2.set('type', params.type);
  if (params?.includeInactive) params2.set('includeInactive', 'true');
  if (params?.search) params2.set('search', params.search);
  if (params?.status) params2.set('status', params.status);
  if (params?.page) params2.set('page', params.page.toString());
  if (params?.pageSize) params2.set('pageSize', params.pageSize.toString());
  return apiRequest(`/admin/tags?${params2.toString()}`);
}

export async function getTagTypes(): Promise<any[]> {
  return apiRequest('/admin/tags/types');
}

export async function getTag(id: string): Promise<any> {
  return apiRequest(`/admin/tags/${id}`);
}

export async function createTag(payload: any): Promise<any> {
  return apiRequest('/admin/tags', { method: 'POST', body: JSON.stringify(payload) });
}

export async function updateTag(id: string, payload: any): Promise<void> {
  return apiRequest(`/admin/tags/${id}`, { method: 'PUT', body: JSON.stringify(payload) });
}

export async function deleteTag(id: string, force = false): Promise<void> {
  return apiRequest(`/admin/tags/${id}?force=${force}`, { method: 'DELETE' });
}

export async function archiveTag(id: string): Promise<void> {
  return apiRequest(`/admin/tags/${id}/archive`, { method: 'POST' });
}

export async function activateTag(id: string): Promise<void> {
  return apiRequest(`/admin/tags/${id}/activate`, { method: 'POST' });
}

export async function mergeTag(id: string, targetTagId: string): Promise<{ message: string }> {
  return apiRequest(`/admin/tags/${id}/merge`, { method: 'POST', body: JSON.stringify({ targetTagId }) });
}

export async function getTagUsage(id: string): Promise<any> {
  return apiRequest(`/admin/tags/${id}/usage`);
}

export async function seedSystemTags(): Promise<any> {
  return apiRequest('/admin/tags/seed-system-tags', { method: 'POST' });
}

export async function getTagAudit(entityId?: string, page = 1, pageSize = 50): Promise<any> {
  const params = new URLSearchParams();
  if (entityId) params.set('entityId', entityId);
  params.set('page', page.toString());
  params.set('pageSize', pageSize.toString());
  return apiRequest(`/admin/tags/audit?${params.toString()}`);
}