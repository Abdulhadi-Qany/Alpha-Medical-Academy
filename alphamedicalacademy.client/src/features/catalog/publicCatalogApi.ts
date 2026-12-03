import { apiRequest } from '../../services/api';

export interface PublicDepartmentDetail {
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
  publishedCourseCount: number;
  academicPrograms: { id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; isActive: boolean }[];
  courses: { id: string; title: string; slug: string; shortDescription: string; thumbnailUrl: string | null; departmentId: string; department: string; departmentSlug: string; category: string; difficulty: string; language: string; durationMinutes: number; price: number; discountPrice: number | null; certificateAvailable: boolean; instructorName: string | null; enrollmentCount: number }[];
}

export interface PublicCategoryDetail {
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
  parentCategoryId: string | null;
  parentCategoryName: string | null;
  childCategories: { id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; displayOrder: number; isActive: boolean }[];
  subcategories: { id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string }[];
  courses: { id: string; title: string; slug: string; shortDescription: string; thumbnailUrl: string | null; departmentId: string; department: string; departmentSlug: string; category: string; difficulty: string; language: string; durationMinutes: number; price: number; discountPrice: number | null; certificateAvailable: boolean; instructorName: string | null; enrollmentCount: number }[];
}

export interface PublicSubcategoryDetail {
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
  displayOrder: number;
  courses: { id: string; title: string; slug: string; shortDescription: string; thumbnailUrl: string | null; departmentId: string; department: string; departmentSlug: string; category: string; difficulty: string; language: string; durationMinutes: number; price: number; discountPrice: number | null; certificateAvailable: boolean; instructorName: string | null; enrollmentCount: number }[];
}

export interface PublicAcademicProgramDetail {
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
  displayOrder: number;
  isActive: boolean;
  courses: { id: string; title: string; slug: string; shortDescription: string; thumbnailUrl: string | null; departmentId: string; department: string; departmentSlug: string; category: string; difficulty: string; language: string; durationMinutes: number; price: number; discountPrice: number | null; certificateAvailable: boolean; instructorName: string | null; enrollmentCount: number }[];
}

export interface PublicCourseTypeDetail {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  displayOrder: number;
  courses: { id: string; title: string; slug: string; shortDescription: string; thumbnailUrl: string | null; departmentId: string; department: string; departmentSlug: string; category: string; difficulty: string; language: string; durationMinutes: number; price: number; discountPrice: number | null; certificateAvailable: boolean; instructorName: string | null; enrollmentCount: number }[];
}

export interface PublicTagDetail {
  id: string;
  name: string;
  nameFa: string;
  namePs: string;
  slug: string;
  description: string;
  descriptionFa: string;
  descriptionPs: string;
  type: 'Topic' | 'Level' | 'Language' | 'Audience' | 'LearningFormat' | 'Specialty';
  color: string;
  displayOrder: number;
  courses: { id: string; title: string; slug: string; shortDescription: string; thumbnailUrl: string | null; departmentId: string; department: string; departmentSlug: string; category: string; difficulty: string; language: string; durationMinutes: number; price: number; discountPrice: number | null; certificateAvailable: boolean; instructorName: string | null; enrollmentCount: number }[];
}

export interface TagTypeOption {
  value: string;
  label: string;
}

export async function getDepartmentDetail(id: string): Promise<PublicDepartmentDetail> {
  return apiRequest<PublicDepartmentDetail>(`/api/v1/departments/${id}`);
}

export async function getCategoryDetail(id: string): Promise<PublicCategoryDetail> {
  return apiRequest<PublicCategoryDetail>(`/api/v1/categories/${id}`);
}

export async function getSubcategoryDetail(id: string): Promise<PublicSubcategoryDetail> {
  return apiRequest<PublicSubcategoryDetail>(`/api/v1/subcategories/${id}`);
}

export async function getAcademicProgramDetail(id: string): Promise<PublicAcademicProgramDetail> {
  return apiRequest<PublicAcademicProgramDetail>(`/api/v1/academic-programs/${id}`);
}

export async function getCourseTypeDetail(id: string): Promise<PublicCourseTypeDetail> {
  return apiRequest<PublicCourseTypeDetail>(`/api/v1/course-types/${id}`);
}

export async function getTagDetail(id: string): Promise<PublicTagDetail> {
  return apiRequest<PublicTagDetail>(`/api/v1/tags/${id}`);
}

export async function getTagTypes(): Promise<TagTypeOption[]> {
  return apiRequest<TagTypeOption[]>('/api/v1/tags/types');
}

export async function getSubcategories(categoryId?: string): Promise<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; categoryId: string; categoryName: string; isActive: boolean; displayOrder: number; publishedCourseCount: number }[]> {
  const params = categoryId ? `?categoryId=${categoryId}` : '';
  return apiRequest(`/api/v1/subcategories${params}`);
}

export async function getAcademicPrograms(departmentId?: string): Promise<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; departmentId: string; departmentName: string; programImageUrl: string | null; durationYears: number; totalCredits: number; isActive: boolean; displayOrder: number; publishedCourseCount: number }[]> {
  const params = departmentId ? `?departmentId=${departmentId}` : '';
  return apiRequest(`/api/v1/academic-programs${params}`);
}

export async function getCourseTypes(): Promise<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; isActive: boolean; displayOrder: number; publishedCourseCount: number }[]> {
  return apiRequest('/api/v1/course-types');
}

export async function getTags(type?: string): Promise<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; type: 'Topic' | 'Level' | 'Language' | 'Audience' | 'LearningFormat' | 'Specialty'; color: string; isActive: boolean; displayOrder: number; publishedCourseCount: number }[]> {
  const params = type ? `?type=${type}` : '';
  return apiRequest(`/api/v1/tags${params}`);
}

export async function getDepartments(): Promise<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; imageUrl: string | null; displayOrder: number; publishedCourseCount: number; academicPrograms: { id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; isActive: boolean }[] }[]> {
  return apiRequest('/api/v1/departments');
}

export async function getCategories(): Promise<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; categoryImageUrl: string | null; displayOrder: number; publishedCourseCount: number; subcategories: { id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string }[] }[]> {
  return apiRequest('/api/v1/categories');
}