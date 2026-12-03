import { apiRequest } from '../../services/api';
import type { CourseSummary } from './types';

export interface PagedCourses {
  items: CourseSummary[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface RecommendedCourse extends CourseSummary {
  score: number;
  reasons: string[];
}

export interface PagedRecommendations {
  items: RecommendedCourse[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface Specialty {
  id: string;
  name: string;
  slug: string;
  publishedCourseCount: number;
}

export interface FacetOption {
  id: string;
  name: string;
  categoryId: string | null;
}

export interface DiscoveryFacets {
  languages: string[];
  subcategories: FacetOption[];
  instructors: FacetOption[];
}

export type DiscoveryTab = 'all' | 'featured' | 'popular' | 'recent' | 'free' | 'specialties' | 'recommended';

export type DiscoverySort =
  | 'newest'
  | 'popular'
  | 'highest-rated'
  | 'price-low'
  | 'price-high'
  | 'shortest-duration'
  | 'most-enrolled'
  | 'title';

export interface DiscoveryQuery {
  search?: string;
  departmentId?: string;
  categoryId?: string;
  subcategoryId?: string;
  instructorId?: string;
  difficulty?: string;
  language?: string;
  minimumPrice?: string;
  maximumPrice?: string;
  freeOnly?: boolean;
  minimumRating?: string;
  minimumDurationMinutes?: string;
  maximumDurationMinutes?: string;
  publishedFrom?: string;
  publishedTo?: string;
  certificateAvailable?: string;
  sort?: DiscoverySort;
  page?: number;
  pageSize?: number;
}

const TAB_ENDPOINTS: Record<Exclude<DiscoveryTab, 'all' | 'specialties'>, string> = {
  featured: '/discovery/featured',
  popular: '/discovery/popular',
  recent: '/discovery/recently-published',
  free: '/discovery/free',
  recommended: '/discovery/recommended',
};

function appendParam(params: URLSearchParams, key: string, value: string | undefined | null): void {
  if (value !== undefined && value !== null && value !== '') {
    params.set(key, value);
  }
}

function buildSearchQuery(query: DiscoveryQuery): URLSearchParams {
  const params = new URLSearchParams();
  appendParam(params, 'search', query.search);
  appendParam(params, 'departmentId', query.departmentId);
  appendParam(params, 'categoryId', query.categoryId);
  appendParam(params, 'subcategoryId', query.subcategoryId);
  appendParam(params, 'instructorId', query.instructorId);
  appendParam(params, 'difficulty', query.difficulty);
  appendParam(params, 'language', query.language);
  appendParam(params, 'minimumPrice', query.minimumPrice);
  appendParam(params, 'maximumPrice', query.maximumPrice);
  appendParam(params, 'minimumRating', query.minimumRating);
  appendParam(params, 'minimumDurationMinutes', query.minimumDurationMinutes);
  appendParam(params, 'maximumDurationMinutes', query.maximumDurationMinutes);
  appendParam(params, 'publishedFrom', query.publishedFrom);
  appendParam(params, 'publishedTo', query.publishedTo);
  appendParam(params, 'certificateAvailable', query.certificateAvailable);
  appendParam(params, 'sort', query.sort);
  if (query.freeOnly) params.set('freeOnly', 'true');
  params.set('page', String(query.page ?? 1));
  params.set('pageSize', String(query.pageSize ?? 12));
  return params;
}

export async function searchCourses(query: DiscoveryQuery): Promise<PagedCourses> {
  const params = buildSearchQuery(query);
  return apiRequest<PagedCourses>(`/discovery/courses?${params.toString()}`);
}

export async function getDiscoveryPage(
  tab: Exclude<DiscoveryTab, 'all' | 'specialties'>,
  page: number,
  pageSize: number,
): Promise<PagedCourses | PagedRecommendations> {
  const params = new URLSearchParams();
  params.set('page', String(page));
  params.set('pageSize', String(pageSize));
  return apiRequest<PagedCourses | PagedRecommendations>(`${TAB_ENDPOINTS[tab]}?${params.toString()}`);
}

export async function getSpecialties(): Promise<Specialty[]> {
  return apiRequest<Specialty[]>('/discovery/specialties');
}

export async function getDiscoveryFacets(): Promise<DiscoveryFacets> {
  return apiRequest<DiscoveryFacets>('/discovery/facets');
}