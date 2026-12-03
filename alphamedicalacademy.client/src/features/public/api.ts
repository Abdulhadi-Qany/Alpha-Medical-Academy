import { apiRequest } from '../../services/api';
import type {
  BlogPost,
  BlogPostSummary,
  ContentPage,
  ContentPageSummary,
  FaqItem,
  HomeContent,
  HowItWorksStep,
  InstructorProfile,
  InstructorSummary,
  LearningBenefit,
  MembershipPlan,
  PagedContent,
  SiteStat,
  Testimonial,
} from './types';

export function getHomeContent() {
  return apiRequest<HomeContent>('/content/home');
}

export function getContentPages() {
  return apiRequest<ContentPageSummary[]>('/content/pages');
}

export function getContentPage(slug: string) {
  return apiRequest<ContentPage>(`/content/pages/${encodeURIComponent(slug)}`);
}

export function getBlogPosts(params: { category?: string; search?: string; page?: number; pageSize?: number } = {}) {
  const query = new URLSearchParams();
  if (params.category) query.set('category', params.category);
  if (params.search) query.set('search', params.search);
  if (params.page) query.set('page', String(params.page));
  if (params.pageSize) query.set('pageSize', String(params.pageSize));
  const suffix = query.toString();
  return apiRequest<PagedContent<BlogPostSummary>>(`/content/blog${suffix ? `?${suffix}` : ''}`);
}

export function getBlogPost(slug: string) {
  return apiRequest<BlogPost>(`/content/blog/${encodeURIComponent(slug)}`);
}

export function getTestimonials() {
  return apiRequest<Testimonial[]>('/content/testimonials');
}

export function getMembershipPlans() {
  return apiRequest<MembershipPlan[]>('/content/plans');
}

export function getInstructors() {
  return apiRequest<InstructorSummary[]>('/content/instructors');
}

export function getInstructor(slug: string) {
  return apiRequest<InstructorProfile>(`/content/instructors/${encodeURIComponent(slug)}`);
}

export function getFaqItems() {
  return apiRequest<FaqItem[]>('/content/faq');
}

export function getSiteStats() {
  return apiRequest<SiteStat[]>('/content/stats');
}

export function getLearningBenefits() {
  return apiRequest<LearningBenefit[]>('/content/benefits');
}

export function getHowItWorksSteps() {
  return apiRequest<HowItWorksStep[]>('/content/steps');
}

export function subscribeToNewsletter(email: string) {
  return apiRequest<{ message: string }>('/content/newsletter', {
    method: 'POST',
    body: JSON.stringify({ email }),
  });
}

export function sendContactMessage(payload: { name: string; email: string; subject: string; message: string; website?: string }) {
  return apiRequest<{ message: string }>('/content/contact', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}