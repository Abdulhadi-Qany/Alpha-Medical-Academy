import { apiRequest } from '../../services/api';

export type InvoiceStatus = 'Draft' | 'Issued' | 'Paid' | 'PartiallyPaid' | 'Overdue' | 'Cancelled' | 'Refunded' | 'PartiallyRefunded';
export type RefundStatus = 'Requested' | 'UnderReview' | 'Approved' | 'Rejected' | 'Processed' | 'Failed';
export type RefundType = 'Full' | 'Partial';
export type RefundReason = 'CourseNotStarted' | 'Dissatisfaction' | 'TechnicalIssue' | 'DuplicatePayment' | 'CourseCancelled' | 'ScholarshipAdjustment' | 'InstitutionalAdjustment' | 'Other';

export interface InvoiceLine {
  id: string;
  itemType: string;
  courseId: string | null;
  membershipPlanId: string | null;
  subscriptionId: string | null;
  description: string;
  quantity: number;
  unitPrice: number;
  discountAmount: number;
  lineTotal: number;
  sortOrder: number;
}

export interface Invoice {
  id: string;
  invoiceNumber: string;
  studentUserId: string;
  organizationId: string | null;
  student?: { id: string; firstName: string; lastName: string; email: string };
  organization?: { id: string; name: string };
  invoiceDateUtc: string;
  dueDateUtc: string | null;
  status: InvoiceStatus;
  currency: string;
  subtotal: number;
  discountAmount: number;
  taxAmount: number;
  totalAmount: number;
  paidAmount: number;
  refundedAmount: number;
  paymentReference: string | null;
  notes: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  lines: InvoiceLine[];
  refunds: Refund[];
}

export interface RefundLine {
  id: string;
  refundId: string;
  invoiceLineId: string;
  amount: number;
  notes: string | null;
}

export interface Refund {
  id: string;
  invoiceId: string;
  invoice?: Invoice;
  requestedByUserId: string;
  requestedBy?: { id: string; firstName: string; lastName: string; email: string };
  reviewedByUserId: string | null;
  reviewedBy?: { id: string; firstName: string; lastName: string; email: string };
  status: RefundStatus;
  type: RefundType;
  reason: RefundReason;
  reasonNotes: string | null;
  supportingDocumentsJson: string | null;
  amount: number;
  currency: string;
  reviewNotes: string | null;
  requestedAtUtc: string;
  reviewedAtUtc: string | null;
  processedAtUtc: string | null;
  paymentReference: string | null;
  lines: RefundLine[];
}

export interface Paged<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface InvoiceListFilter {
  studentId?: string | null;
  organizationId?: string | null;
  status?: InvoiceStatus | null;
  fromDate?: string | null;
  toDate?: string | null;
  search?: string | null;
  page?: number;
  pageSize?: number;
}

export interface RefundListFilter {
  invoiceId?: string | null;
  studentId?: string | null;
  status?: RefundStatus | null;
  fromDate?: string | null;
  toDate?: string | null;
  type?: RefundType | null;
  page?: number;
  pageSize?: number;
}

export interface FinancialReportFilter {
  studentId?: string | null;
  organizationId?: string | null;
  courseId?: string | null;
  paymentMethod?: string | null;
  status?: string | null;
  fromDate?: string | null;
  toDate?: string | null;
  search?: string | null;
}

export interface DailyRevenue { date: string; revenue: number; }
export interface PaymentMethodRevenue { provider: string; revenue: number; }
export interface TopCourseRevenue { courseId: string; courseTitle: string; revenue: number; count: number; }

export interface FinancialDashboardData {
  fromDate: string;
  toDate: string;
  totalRevenue: number;
  grossSales: number;
  netRevenue: number;
  totalRefunds: number;
  pendingPayments: number;
  failedPaymentsCount: number;
  courseRevenue: number;
  subscriptionRevenue: number;
  institutionalRevenue: number;
  revenueByDay: DailyRevenue[];
  revenueByPaymentMethod: PaymentMethodRevenue[];
  topCourses: TopCourseRevenue[];
}

const base = '/admin/financial';

function queryString(obj: Record<string, unknown>): string {
  const params = new URLSearchParams();
  Object.entries(obj).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') params.set(key, String(value));
  });
  return params.toString();
}

export async function listInvoices(filter: InvoiceListFilter): Promise<Paged<Invoice>> {
  return apiRequest<Paged<Invoice>>(`${base}/invoices?${queryString(filter as Record<string, unknown>)}`);
}

export async function getInvoice(id: string): Promise<Invoice> {
  return apiRequest<Invoice>(`${base}/invoices/${id}`);
}

export async function getInvoiceByNumber(number: string): Promise<Invoice> {
  return apiRequest<Invoice>(`${base}/invoices/number/${number}`);
}

export async function updateInvoiceStatus(id: string, status: InvoiceStatus): Promise<void> {
  await apiRequest<void>(`${base}/invoices/${id}/status`, { method: 'POST', body: JSON.stringify({ status }) });
}

export async function downloadReceipt(id: string): Promise<Blob> {
  const token = (await import('../../services/api')).getAccessToken();
  const response = await fetch(`/api/v1${base}/invoices/${id}/receipt`, {
    method: 'GET',
    credentials: 'include',
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
  if (!response.ok) throw new Error(`Download failed (${response.status})`);
  return response.blob();
}

export async function listRefunds(filter: RefundListFilter): Promise<Paged<Refund>> {
  return apiRequest<Paged<Refund>>(`${base}/refunds?${queryString(filter as Record<string, unknown>)}`);
}

export async function getRefund(id: string): Promise<Refund> {
  return apiRequest<Refund>(`${base}/refunds/${id}`);
}

export async function reviewRefund(id: string, approve: boolean, notes?: string | null, amount?: number | null, lineAmounts?: Record<string, number> | null): Promise<Refund> {
  return apiRequest<Refund>(`${base}/refunds/${id}/review`, {
    method: 'POST',
    body: JSON.stringify({ approve, notes: notes ?? null, amount: amount ?? null, lineAmounts: lineAmounts ?? null })
  });
}

export async function processRefund(id: string, paymentReference?: string | null): Promise<Refund> {
  return apiRequest<Refund>(`${base}/refunds/${id}/process`, {
    method: 'POST',
    body: JSON.stringify({ paymentReference: paymentReference ?? null })
  });
}

export async function getFinancialDashboard(from?: string, to?: string): Promise<FinancialDashboardData> {
  const params = new URLSearchParams();
  if (from) params.set('from', from);
  if (to) params.set('to', to);
  return apiRequest<FinancialDashboardData>(`${base}/dashboard?${params.toString()}`);
}

export async function getFinancialReport(filter: FinancialReportFilter): Promise<{ filter: FinancialReportFilter; invoices: Invoice[]; generatedAt: string }> {
  return apiRequest<{ filter: FinancialReportFilter; invoices: Invoice[]; generatedAt: string }>(`${base}/reports?${queryString(filter as Record<string, unknown>)}`);
}

export async function exportFinancialReportCsv(filter: FinancialReportFilter): Promise<Blob> {
  const token = (await import('../../services/api')).getAccessToken();
  const response = await fetch(`/api/v1${base}/reports/export/csv?${queryString(filter as Record<string, unknown>)}`, {
    method: 'GET',
    credentials: 'include',
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
  if (!response.ok) throw new Error(`Export failed (${response.status})`);
  return response.blob();
}

export async function exportFinancialReportExcel(filter: FinancialReportFilter): Promise<Blob> {
  const token = (await import('../../services/api')).getAccessToken();
  const response = await fetch(`/api/v1${base}/reports/export/excel?${queryString(filter as Record<string, unknown>)}`, {
    method: 'GET',
    credentials: 'include',
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
  if (!response.ok) throw new Error(`Export failed (${response.status})`);
  return response.blob();
}

export async function exportFinancialReportPdf(filter: FinancialReportFilter): Promise<Blob> {
  const token = (await import('../../services/api')).getAccessToken();
  const response = await fetch(`/api/v1${base}/reports/export/pdf?${queryString(filter as Record<string, unknown>)}`, {
    method: 'GET',
    credentials: 'include',
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
  if (!response.ok) throw new Error(`Export failed (${response.status})`);
  return response.blob();
}

export interface StudentRefundRequest {
  invoiceId: string;
  type: RefundType;
  reason: RefundReason;
  reasonNotes?: string | null;
  supportingDocumentsJson?: string | null;
  amount?: number | null;
  lineAmounts?: Record<string, number> | null;
}

export interface StudentRefundResponse {
  id: string;
  invoiceId: string;
  amount: number;
  currency: string;
  status: RefundStatus;
  requestedAtUtc: string;
}

const studentBase = '/student/refunds';

export async function requestRefund(request: StudentRefundRequest): Promise<StudentRefundResponse> {
  return apiRequest<StudentRefundResponse>(`${studentBase}/request`, {
    method: 'POST',
    body: JSON.stringify(request)
  });
}

export async function listMyRefunds(filter: Omit<RefundListFilter, 'studentId' | 'invoiceId'>): Promise<Paged<Refund>> {
  const params = new URLSearchParams();
  if (filter.status) params.set('status', filter.status);
  if (filter.fromDate) params.set('fromDate', filter.fromDate);
  if (filter.toDate) params.set('toDate', filter.toDate);
  if (filter.page) params.set('page', String(filter.page));
  if (filter.pageSize) params.set('pageSize', String(filter.pageSize));
  return apiRequest<Paged<Refund>>(`${studentBase}?${params.toString()}`);
}

export async function getMyRefund(id: string): Promise<Refund> {
  return apiRequest<Refund>(`${studentBase}/${id}`);
}