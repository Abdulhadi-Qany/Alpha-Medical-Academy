import { apiRequest } from '../../services/api';

export interface AiFeature {
  key: string;
  label: string;
  enabled: boolean;
}

export interface AiResult {
  text: string;
  provider: string;
  aiAssisted: boolean;
  requiresExpertReview: boolean;
  disclaimer: string;
  tokensIn: number;
  tokensOut: number;
}

export interface CourseQaSource {
  id: string;
  title: string;
  contentSnippet: string;
  sourceType: string;
  courseId: string;
  courseTitle: string;
  sectionTitle: string;
  relevanceScore: number;
}

export interface CourseQaResult {
  answer: string;
  sources: CourseQaSource[];
  totalMatches: number;
}

export function getAiAvailability(): Promise<{ features: AiFeature[] }> {
  return apiRequest<{ features: AiFeature[] }>('/ai/availability');
}

export function generateAi(feature: string, prompt: string, context?: string): Promise<AiResult> {
  return apiRequest<AiResult>(`/ai/${feature}`, {
    method: 'POST',
    body: JSON.stringify({ prompt, context: context ?? null }),
  });
}

export function courseQa(question: string, maxResults?: number): Promise<CourseQaResult> {
  return apiRequest<CourseQaResult>('/ai/course-qa', {
    method: 'POST',
    body: JSON.stringify({ question, maxResults: maxResults ?? 5 }),
  });
}