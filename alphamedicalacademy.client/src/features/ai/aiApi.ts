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

export function getAiAvailability(): Promise<{ features: AiFeature[] }> {
  return apiRequest<{ features: AiFeature[] }>('/ai/availability');
}

export function generateAi(feature: string, prompt: string, context?: string): Promise<AiResult> {
  return apiRequest<AiResult>(`/ai/${feature}`, {
    method: 'POST',
    body: JSON.stringify({ prompt, context: context ?? null }),
  });
}