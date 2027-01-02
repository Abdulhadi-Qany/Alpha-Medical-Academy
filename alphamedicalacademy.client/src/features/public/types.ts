export interface ContentPageSummary {
  slug: string;
  title: string;
  subtitle: string;
}

export interface ContentPage {
  slug: string;
  title: string;
  subtitle: string;
  body: string;
  heroImageUrl: string | null;
  metaTitle: string | null;
  metaDescription: string | null;
}

export interface HomeContent {
  page: ContentPage | null;
}

export interface BlogPostSummary {
  slug: string;
  title: string;
  excerpt: string;
  coverImageUrl: string | null;
  authorName: string;
  category: string;
  readingMinutes: number;
  publishedAtUtc: string;
}

export interface BlogPost extends BlogPostSummary {
  body: string;
  metaTitle: string | null;
  metaDescription: string | null;
}

export interface Testimonial {
  studentName: string;
  role: string;
  quote: string;
  rating: number;
  avatarUrl: string | null;
  videoUrl?: string | null;
}

export interface MembershipPlan {
  name: string;
  slug: string;
  tagline: string;
  monthlyPrice: number;
  yearlyPrice: number | null;
  currency: string;
  features: string[];
  isFeatured: boolean;
  ctaLabel: string;
}

export interface InstructorSummary {
  slug: string;
  name: string;
  headline: string;
  bio: string;
  avatarUrl: string | null;
  department: string;
  specialties: string[];
}

export interface InstructorProfile extends InstructorSummary {
  courses: import('../catalog/types').CourseSummary[];
}

export interface FaqItem {
  question: string;
  answer: string;
  category: string;
}

export interface SiteStat {
  label: string;
  value: string;
}

export interface LearningBenefit {
  title: string;
  description: string;
  icon: string;
}

export interface HowItWorksStep {
  title: string;
  description: string;
}

export interface PagedContent<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}