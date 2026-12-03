export interface Department {
  id: string;
  name: string;
  slug: string;
  description: string;
  publishedCourseCount: number;
}

export interface CourseCategory {
  id: string;
  name: string;
  slug: string;
  description: string;
  publishedCourseCount: number;
}

export interface CourseSummary {
  id: string;
  title: string;
  slug: string;
  shortDescription: string;
  thumbnailUrl: string | null;
  departmentId: string;
  department: string;
  departmentSlug: string;
  category: string;
  difficulty: string;
  language: string;
  durationMinutes: number;
  price: number;
  discountPrice: number | null;
  certificateAvailable: boolean;
  instructorName: string | null;
  enrollmentCount: number;
  subcategoryId?: string | null;
  subcategory?: string | null;
  subcategorySlug?: string | null;
  averageRating?: number;
  reviewCount?: number;
  publishedAtUtc?: string | null;
  keywords?: string | null;
  isFeatured?: boolean;
  score?: number;
  reasons?: string[];
}

export interface CoursePrerequisite {
  id: string;
  title: string;
  slug: string;
  shortDescription: string;
  thumbnailUrl: string | null;
  isRequired: boolean;
}

export interface InstructorDetail {
  id: string;
  name: string;
  headline: string;
  avatarUrl: string | null;
  role: string;
  isCourseOwner: boolean;
}

export interface RelatedCourse {
  id: string;
  title: string;
  slug: string;
  shortDescription: string;
  thumbnailUrl: string | null;
  difficulty: string;
  durationMinutes: number;
  price: number;
  discountPrice: number | null;
  certificateAvailable: boolean;
  language: string;
}

export interface CourseFaq {
  question: string;
  answer: string;
  sortOrder: number;
}

export interface CourseDetails extends CourseSummary {
  fullDescription: string;
  promotionalVideoUrl: string | null;
  learningObjectives: string[];
  prerequisites: CoursePrerequisite[];
  instructors: InstructorDetail[];
  relatedCourses: RelatedCourse[];
  metaTitle?: string;
  metaDescription?: string;
  targetAudience?: string;
  faqs: CourseFaq[];
  maxCapacity?: number | null;
  enrollmentStartUtc?: string | null;
  enrollmentEndUtc?: string | null;
  courseStartUtc?: string | null;
  courseEndUtc?: string | null;
  waitlistPosition?: number | null;
  activeEnrollmentCount?: number;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface DiscoveryFilters {
  search?: string;
  departmentId?: string;
  categoryId?: string;
  subcategoryId?: string;
  instructorId?: string;
  difficulty?: string;
  language?: string;
  minimumPrice?: string;
  maximumPrice?: string;
  certificateAvailable?: string;
  minimumRating?: string;
  publishedFrom?: string;
  publishedTo?: string;
}

export interface DiscoverySortOption {
  value: string;
  label: string;
}

export interface DiscoveryPageType {
  value: string;
  label: string;
  endpoint: string;
}
