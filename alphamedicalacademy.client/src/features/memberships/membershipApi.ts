import { apiRequest, getAccessToken } from '../../services/api';

export type BillingInterval = 'Monthly' | 'Annual';
export type PlanStatus = 'Draft' | 'Active' | 'Archived';
export type SubscriptionStatus = 'PendingPayment' | 'Trialing' | 'Active' | 'PastDue' | 'Paused' | 'Cancelled' | 'Expired';
export type InvoiceStatus = 'Draft' | 'Open' | 'Paid' | 'Void' | 'Uncollectible';

export interface MembershipPlan {
  id: string;
  name: string;
  slug: string;
  tagline: string;
  description: string;
  monthlyPrice: number;
  yearlyPrice: number | null;
  currency: string;
  features: string[];
  learningResources: string[];
  trialDays: number;
  accessLimit: number | null;
  certificateEligible: boolean;
  isFeatured: boolean;
  ctaLabel: string;
  sortOrder: number;
  includedCourseIds: string[];
}

export interface MembershipAccess {
  hasMembership: boolean;
  planName: string | null;
  planSlug: string | null;
  status: SubscriptionStatus | null;
  interval: BillingInterval | null;
  startedAtUtc: string | null;
  currentPeriodStartUtc: string | null;
  currentPeriodEndUtc: string | null;
  trialEndsAtUtc: string | null;
  gracePeriodEndsAtUtc: string | null;
  isEntitled: boolean;
  autoRenew: boolean;
  cancelAtPeriodEnd: boolean;
  canPause: boolean;
  certificateEligible: boolean;
  accessLimit: number | null;
  includedCourseCount: number;
  pendingPlanName: string | null;
  pendingChangeAtUtc: string | null;
  features: string[];
  learningResources: string[];
}

export interface SubscriptionHistoryItem {
  id: string;
  planName: string;
  planSlug: string;
  status: SubscriptionStatus;
  interval: BillingInterval;
  price: number;
  currency: string;
  currentPeriodStartUtc: string;
  currentPeriodEndUtc: string;
  trialEndsAtUtc: string | null;
  cancelAtPeriodEnd: boolean;
  cancelledAtUtc: string | null;
  pausedAtUtc: string | null;
  gracePeriodEndsAtUtc: string | null;
  autoRenew: boolean;
  pendingPlanName: string | null;
  pendingChangeAtUtc: string | null;
  createdAtUtc: string;
}

export interface Invoice {
  id: string;
  invoiceNumber: string;
  amount: number;
  currency: string;
  status: InvoiceStatus;
  billingPeriodStartUtc: string;
  billingPeriodEndUtc: string;
  issuedAtUtc: string;
  dueAtUtc: string;
  paidAtUtc: string | null;
  attemptCount: number;
  nextRetryAtUtc: string | null;
  failureReason: string | null;
  paymentOrderId: string | null;
}

export interface SubscribeResult {
  subscriptionId: string;
  orderId: string;
  orderNumber: string;
  amount: number;
  currency: string;
  status: SubscriptionStatus;
}

export interface PlanChangeResult {
  subscriptionId: string;
  status: SubscriptionStatus;
  orderId: string | null;
  orderNumber: string | null;
  amount: number | null;
  currency: string | null;
}

export interface AdminSubscription {
  id: string;
  studentId: string;
  studentName: string;
  studentEmail: string;
  planName: string;
  status: SubscriptionStatus;
  interval: BillingInterval;
  price: number;
  currency: string;
  currentPeriodStartUtc: string;
  currentPeriodEndUtc: string;
  trialEndsAtUtc: string | null;
  cancelAtPeriodEnd: boolean;
  gracePeriodEndsAtUtc: string | null;
  failedPaymentCount: number;
  autoRenew: boolean;
  createdAtUtc: string;
}

export interface Paged<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface AdminReport {
  totalSubscriptions: number;
  byStatus: { status: string; count: number }[];
  byPlan: { plan: string; count: number }[];
  monthlyRecurringRevenue: number;
  outstandingInvoices: number;
}

export interface PlanInput {
  name: string;
  slug: string;
  tagline: string;
  description: string;
  monthlyPrice: number;
  yearlyPrice: number | null;
  currency: string;
  featuresJson: string;
  learningResourcesJson: string;
  trialDays: number;
  accessLimit: number | null;
  certificateEligible: boolean;
  isFeatured: boolean;
  ctaLabel: string;
  sortOrder: number;
  status: PlanStatus;
  includedCourseIds: string[];
}

const base = '/memberships';
const adminBase = '/admin/memberships';

export async function getPlans(): Promise<MembershipPlan[]> {
  return apiRequest<MembershipPlan[]>(`${base}/plans`);
}

export async function getMyMembership(): Promise<MembershipAccess> {
  return apiRequest<MembershipAccess>(`${base}/me`);
}

export async function getHistory(): Promise<SubscriptionHistoryItem[]> {
  return apiRequest<SubscriptionHistoryItem[]>(`${base}/me/history`);
}

export async function getInvoices(): Promise<Invoice[]> {
  return apiRequest<Invoice[]>(`${base}/me/invoices`);
}

export async function subscribe(planId: string, interval: BillingInterval): Promise<SubscribeResult> {
  return apiRequest<SubscribeResult>(`${base}/subscribe`, { method: 'POST', body: JSON.stringify({ planId, interval }) });
}

export async function upgrade(planId: string): Promise<PlanChangeResult> {
  return apiRequest<PlanChangeResult>(`${base}/me/upgrade`, { method: 'POST', body: JSON.stringify({ planId }) });
}

export async function downgrade(planId: string): Promise<{ id: string; status: SubscriptionStatus; pendingPlanId: string | null; pendingChangeAtUtc: string | null }> {
  return apiRequest(`${base}/me/downgrade`, { method: 'POST', body: JSON.stringify({ planId }) });
}

export async function cancel(immediate: boolean): Promise<{ id: string; status: SubscriptionStatus; cancelAtPeriodEnd: boolean; currentPeriodEndUtc: string }> {
  return apiRequest(`${base}/me/cancel`, { method: 'POST', body: JSON.stringify({ immediate }) });
}

export async function pause(): Promise<{ id: string; status: SubscriptionStatus }> {
  return apiRequest(`${base}/me/pause`, { method: 'POST' });
}

export async function resume(): Promise<{ id: string; status: SubscriptionStatus; currentPeriodEndUtc: string }> {
  return apiRequest(`${base}/me/resume`, { method: 'POST' });
}

export async function reactivate(): Promise<SubscribeResult> {
  return apiRequest<SubscribeResult>(`${base}/me/reactivate`, { method: 'POST' });
}

export async function renew(): Promise<PlanChangeResult> {
  return apiRequest<PlanChangeResult>(`${base}/me/renew`, { method: 'POST' });
}

export interface AdminListParams {
  search?: string;
  status?: SubscriptionStatus;
  planId?: string;
  page?: number;
  pageSize?: number;
}

export async function adminPlans(): Promise<(MembershipPlan & { isActive: boolean; status: PlanStatus; featuresJson: string; learningResourcesJson: string })[]> {
  return apiRequest(`${adminBase}/plans`);
}

export async function adminCreatePlan(input: PlanInput): Promise<{ id: string }> {
  return apiRequest(`${adminBase}/plans`, { method: 'POST', body: JSON.stringify(input) });
}

export async function adminUpdatePlan(id: string, input: PlanInput): Promise<{ id: string }> {
  return apiRequest(`${adminBase}/plans/${id}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function adminArchivePlan(id: string): Promise<{ id: string; status: PlanStatus }> {
  return apiRequest(`${adminBase}/plans/${id}/archive`, { method: 'POST' });
}

export async function adminSubscriptions(params: AdminListParams): Promise<Paged<AdminSubscription>> {
  const search = new URLSearchParams();
  if (params.search) search.set('search', params.search);
  if (params.status) search.set('status', params.status);
  if (params.planId) search.set('planId', params.planId);
  search.set('page', String(params.page ?? 1));
  search.set('pageSize', String(params.pageSize ?? 20));
  return apiRequest<Paged<AdminSubscription>>(`${adminBase}/subscriptions?${search.toString()}`);
}

export async function adminCancel(id: string, immediate: boolean): Promise<void> {
  await apiRequest(`${adminBase}/subscriptions/${id}/cancel`, { method: 'POST', body: JSON.stringify({ immediate }) });
}

export async function adminPause(id: string): Promise<void> {
  await apiRequest(`${adminBase}/subscriptions/${id}/pause`, { method: 'POST' });
}

export async function adminResume(id: string): Promise<void> {
  await apiRequest(`${adminBase}/subscriptions/${id}/resume`, { method: 'POST' });
}

export async function adminExpire(id: string): Promise<void> {
  await apiRequest(`${adminBase}/subscriptions/${id}/expire`, { method: 'POST' });
}

export async function adminUserSubscriptions(userId: string): Promise<SubscriptionHistoryItem[]> {
  return apiRequest(`${adminBase}/users/${userId}/subscriptions`);
}

export async function adminReports(): Promise<AdminReport> {
  return apiRequest<AdminReport>(`${adminBase}/reports`);
}

export async function exportSubscriptions(): Promise<void> {
  const token = getAccessToken();
  const response = await fetch(`/api/v1${adminBase}/export`, {
    method: 'GET',
    credentials: 'include',
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
  if (!response.ok) throw new Error(`Export failed (${response.status})`);
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = `subscriptions-${Date.now()}.csv`;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}