import { apiRequest } from '../../services/api';

export type EnrollmentStatus = 'Pending' | 'Active' | 'Completed' | 'Suspended' | 'Cancelled' | 'Expired' | 'Refunded';
export type EnrollmentMethod = 'Free' | 'Paid' | 'Subscription' | 'Scholarship' | 'InstitutionSponsored' | 'Administrator' | 'InvitationOnly';
export type WaitlistStatus = 'Waiting' | 'Notified' | 'Enrolled' | 'Expired' | 'Cancelled';

export interface EnrollRequest {
  method?: EnrollmentMethod;
  paymentConfirmed?: boolean;
  subscriptionId?: string;
  invitationToken?: string;
  scholarshipReference?: string;
  sponsorUserId?: string;
  expiresAtUtc?: string;
  termsAccepted?: boolean;
  transactionReference?: string;
}

export interface StudentEnrollmentResponse {
  id: string;
  courseId: string;
  courseTitle: string;
  courseSlug: string;
  courseThumbnailUrl?: string | null;
  status: EnrollmentStatus;
  method: EnrollmentMethod;
  enrolledAtUtc: string;
  activatedAtUtc?: string | null;
  expiresAtUtc?: string | null;
  completedAtUtc?: string | null;
  cancelledAtUtc?: string | null;
  amountPaid: number;
  currency: string;
  canAccess: boolean;
  courseVersion?: string | null;
  termsAccepted?: boolean;
  termsAcceptedAtUtc?: string | null;
  transactionReference?: string | null;
}

export interface WaitlistEntryResponse {
  waitlistId: string;
  courseId: string;
  courseTitle: string;
  position: number;
  status: WaitlistStatus;
  joinedAtUtc: string;
  notifiedAtUtc?: string | null;
  expiresAtUtc?: string | null;
}

export interface JoinWaitlistResponse {
  waitlistId: string;
  position: number;
  joinedAtUtc: string;
}

export interface EnrollmentHistoryEntryResponse {
  id: string;
  fromStatus?: string | null;
  toStatus: EnrollmentStatus;
  changedByUserId?: string | null;
  changedAtUtc: string;
  note?: string | null;
}

export interface AdminEnrollmentResponse {
  id: string;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  courseId: string;
  courseTitle: string;
  status: EnrollmentStatus;
  method: EnrollmentMethod;
  enrolledAtUtc: string;
  expiresAtUtc?: string | null;
  amountPaid: number;
  currency: string;
  sponsorName?: string | null;
  scholarshipReference?: string | null;
  subscriptionId?: string | null;
}

export interface PagedEnrollmentsResponse {
  items: AdminEnrollmentResponse[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface BulkEnrollRequest {
  courseId: string;
  studentIds: string[];
  method?: EnrollmentMethod;
}

export interface ImportEnrollmentItem {
  email: string;
  courseId: string;
  method?: EnrollmentMethod;
}

export interface ImportEnrollmentsRequest {
  items: ImportEnrollmentItem[];
}

export interface EnrollmentStatusTransitionRequest {
  enrollmentId: string;
  targetStatus: EnrollmentStatus;
  note?: string;
}

function buildQuery(params: Record<string, string | undefined>): string {
  const sp = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') {
      sp.set(key, value);
    }
  }
  return sp.toString();
}

export async function getMyEnrollments(): Promise<StudentEnrollmentResponse[]> {
  return apiRequest<StudentEnrollmentResponse[]>('/enrollments/mine');
}

export async function getEnrollmentHistory(): Promise<EnrollmentHistoryEntryResponse[]> {
  return apiRequest<EnrollmentHistoryEntryResponse[]>('/enrollments/history');
}

export async function getEnrollmentStatus(id: string): Promise<{ enrollment: StudentEnrollmentResponse; history: EnrollmentHistoryEntryResponse[] }> {
  return apiRequest<{ enrollment: StudentEnrollmentResponse; history: EnrollmentHistoryEntryResponse[] }>(`/enrollments/${id}`);
}

export async function enrollInCourse(courseId: string, request: EnrollRequest): Promise<StudentEnrollmentResponse> {
  return apiRequest<StudentEnrollmentResponse>(`/enrollments/courses/${courseId}`, {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function cancelEnrollment(id: string): Promise<StudentEnrollmentResponse> {
  return apiRequest<StudentEnrollmentResponse>(`/enrollments/${id}/cancel`, { method: 'POST' });
}

export async function reactivateEnrollment(id: string): Promise<StudentEnrollmentResponse> {
  return apiRequest<StudentEnrollmentResponse>(`/enrollments/${id}/reactivate`, { method: 'POST' });
}

export async function joinWaitlist(courseId: string): Promise<JoinWaitlistResponse> {
  return apiRequest<JoinWaitlistResponse>(`/enrollments/courses/${courseId}/waitlist`, {
    method: 'POST',
  });
}

export async function leaveWaitlist(courseId: string): Promise<void> {
  return apiRequest<void>(`/enrollments/courses/${courseId}/waitlist`, {
    method: 'DELETE',
  });
}

export async function getMyWaitlistStatus(courseId: string): Promise<WaitlistEntryResponse> {
  return apiRequest<WaitlistEntryResponse>(`/enrollments/courses/${courseId}/waitlist/me`);
}

export async function listEnrollmentsAdmin(params: {
  search?: string;
  status?: string;
  method?: string;
  courseId?: string;
  studentId?: string;
  from?: string;
  to?: string;
  sort?: string;
  page?: number;
  pageSize?: number;
}): Promise<PagedEnrollmentsResponse> {
  const query = buildQuery({
    search: params.search,
    status: params.status,
    method: params.method,
    courseId: params.courseId,
    studentId: params.studentId,
    from: params.from,
    to: params.to,
    sort: params.sort,
    page: params.page?.toString(),
    pageSize: params.pageSize?.toString(),
  });
  return apiRequest<PagedEnrollmentsResponse>(`/admin/enrollments?${query}`);
}

export async function exportEnrollmentsAdmin(params: {
  search?: string;
  status?: string;
  method?: string;
  courseId?: string;
  studentId?: string;
  from?: string;
  to?: string;
}): Promise<Blob> {
  const query = buildQuery({
    search: params.search,
    status: params.status,
    method: params.method,
    courseId: params.courseId,
    studentId: params.studentId,
    from: params.from,
    to: params.to,
  });
  const res = await fetch(`/api/v1/admin/enrollments/export?${query}`, {
    headers: { Authorization: `Bearer ${localStorage.getItem('access_token') || ''}` },
  });
  if (!res.ok) throw new Error('Export failed');
  return res.blob();
}

export async function getEnrollmentAdmin(id: string): Promise<{ enrollment: AdminEnrollmentResponse; history: EnrollmentHistoryEntryResponse[] }> {
  return apiRequest<{ enrollment: AdminEnrollmentResponse; history: EnrollmentHistoryEntryResponse[] }>(`/admin/enrollments/${id}`);
}

export async function transitionEnrollmentAdmin(id: string, action: 'approve' | 'cancel' | 'suspend' | 'reactivate' | 'complete' | 'expire' | 'refund'): Promise<{ id: string; status: string }> {
  return apiRequest<{ id: string; status: string }>(`/admin/enrollments/${id}/${action}`, { method: 'POST' });
}

export async function bulkEnroll(request: BulkEnrollRequest): Promise<{ created: number; skipped: number }> {
  return apiRequest<{ created: number; skipped: number }>('/admin/enrollments/bulk', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function importEnrollments(request: ImportEnrollmentsRequest): Promise<{ created: number; errors: string[] }> {
  return apiRequest<{ created: number; errors: string[] }>('/admin/enrollments/import', {
    method: 'POST',
    body: JSON.stringify(request),
  });
}