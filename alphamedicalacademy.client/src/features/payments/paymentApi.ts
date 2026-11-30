import { apiRequest, getAccessToken } from '../../services/api';

export type PaymentStatus = 'Pending' | 'Processing' | 'Succeeded' | 'Failed' | 'Cancelled' | 'Refunded' | 'PartiallyRefunded';
export type OrderStatus = 'Pending' | 'Completed' | 'Cancelled' | 'Refunded' | 'PartiallyRefunded';
export type PaymentMethod = 'Card' | 'BankTransfer' | 'Manual' | 'Wallet' | 'Cash';
export type OrderItemType = 'Course' | 'Subscription' | 'Membership' | 'Institutional' | 'Scholarship';

export interface OrderItem {
  itemType: OrderItemType;
  courseId: string | null;
  membershipPlanId: string | null;
  description: string;
  quantity: number;
  unitPrice: number;
  discountAmount: number;
  lineTotal: number;
}

export interface OrderSummary {
  id: string;
  orderNumber: string;
  currency: string;
  subtotalAmount: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
  status: OrderStatus;
  paymentMethod: PaymentMethod;
  provider: string | null;
  couponId: string | null;
  campaignId: string | null;
  scholarshipApplicationId: string | null;
  termsAccepted: boolean;
  createdAtUtc: string;
  paidAtUtc: string | null;
  items: OrderItem[];
}

export interface PayResult {
  transactionId: string;
  transactionNumber: string;
  provider: string;
  providerReference: string | null;
  status: PaymentStatus;
  amount: number;
  currency: string;
  requiresAction: boolean;
  checkoutUrl: string | null;
  clientSecret: string | null;
  instructions: string | null;
}

export interface MyTransaction {
  id: string;
  transactionNumber: string;
  orderId: string;
  orderNumber: string;
  provider: string;
  providerReference: string | null;
  amount: number;
  currency: string;
  status: PaymentStatus;
  failureReason: string | null;
  refundedAmount: number;
  refundStatus: string;
  createdAtUtc: string;
  succeededAtUtc: string | null;
}

export interface AdminTransaction extends MyTransaction {
  studentId: string;
  studentName: string;
  studentEmail: string;
}

export interface Paged<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface ReconcileSummary {
  byStatus: { status: string; count: number; amount: number }[];
  totalAmount: number;
  refundedAmount: number;
  pendingWebhooks: number;
}

export interface CheckoutItemInput {
  itemType: OrderItemType;
  courseId?: string | null;
  membershipPlanId?: string | null;
  quantity?: number;
}

const base = '/checkout';
const adminBase = '/admin/payments';

export async function createOrder(
  items: CheckoutItemInput[],
  paymentMethod: PaymentMethod,
  termsAccepted: boolean,
  couponCode?: string | null,
  campaignId?: string | null
): Promise<OrderSummary> {
  return apiRequest<OrderSummary>(`${base}/orders`, {
    method: 'POST',
    body: JSON.stringify({ items, paymentMethod, termsAccepted, couponCode: couponCode ?? null, campaignId: campaignId ?? null })
  });
}

export async function getOrder(id: string): Promise<OrderSummary> {
  return apiRequest<OrderSummary>(`${base}/orders/${id}`);
}

export async function payOrder(id: string, provider: string, idempotencyKey: string): Promise<PayResult> {
  return apiRequest<PayResult>(`${base}/orders/${id}/pay`, { method: 'POST', body: JSON.stringify({ provider, idempotencyKey }) });
}

export async function myPayments(): Promise<MyTransaction[]> {
  return apiRequest<MyTransaction[]>('/payments/my');
}

export interface AdminListParams {
  search?: string;
  status?: PaymentStatus;
  provider?: string;
  page?: number;
  pageSize?: number;
}

export async function adminList(params: AdminListParams): Promise<Paged<AdminTransaction>> {
  const search = new URLSearchParams();
  if (params.search) search.set('search', params.search);
  if (params.status) search.set('status', params.status);
  if (params.provider) search.set('provider', params.provider);
  search.set('page', String(params.page ?? 1));
  search.set('pageSize', String(params.pageSize ?? 20));
  return apiRequest<Paged<AdminTransaction>>(`${adminBase}?${search.toString()}`);
}

export async function adminConfirm(id: string): Promise<void> {
  await apiRequest<void>(`${adminBase}/${id}/confirm`, { method: 'POST' });
}

export async function adminRefund(id: string, amount: number | null, reason: string): Promise<void> {
  await apiRequest<void>(`${adminBase}/${id}/refund`, { method: 'POST', body: JSON.stringify({ amount, reason }) });
}

export async function reconcile(): Promise<ReconcileSummary> {
  return apiRequest<ReconcileSummary>(`${adminBase}/reconcile`);
}

export async function exportPayments(): Promise<void> {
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
  anchor.download = `payments-${Date.now()}.csv`;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}