import { apiRequest, getAccessToken } from '../../services/api';

export type CertificateStatus = 'Issued' | 'Revoked';

export interface CertificateTemplate {
  id: string;
  name: string;
  academyLogo: string | null;
  heading: string;
  subheading: string | null;
  templateDesignJson: string;
  studentNamePlacement: string;
  courseTitlePlacement: string;
  instructorDetails: string | null;
  instructorDetailsFa: string | null;
  instructorDetailsPs: string | null;
  completionDatePlacement: string;
  certificateNumberPlacement: string;
  signatureFieldsJson: string;
  qrPlacement: string;
  backgroundColor: string | null;
  borderColor: string | null;
  borderWidth: number;
  isDefault: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
  version: number;
  previousVersionId: string | null;
  language: string;
  isRtl: boolean;
}

export interface TemplateRequest {
  name: string;
  academyLogo?: string | null;
  heading?: string | null;
  subheading?: string | null;
  templateDesignJson?: string | null;
  studentNamePlacement?: string | null;
  courseTitlePlacement?: string | null;
  instructorDetails?: string | null;
  instructorDetailsFa?: string | null;
  instructorDetailsPs?: string | null;
  completionDatePlacement?: string | null;
  certificateNumberPlacement?: string | null;
  signatureFieldsJson?: string | null;
  qrPlacement?: string | null;
  backgroundColor?: string | null;
  borderColor?: string | null;
  borderWidth?: number;
  isDefault?: boolean;
  language?: string;
  isRtl?: boolean;
}

export interface TemplateHistoryEntry {
  id: string;
  name: string;
  version: number;
  language: string;
  isRtl: boolean;
  heading: string;
  subheading: string | null;
  createdAtUtc: string;
}

export type CertificateType = 'Completion' | 'Achievement' | 'Mastery' | 'Participation' | 'ProfessionalDevelopment';

export interface AdminCertificate {
  id: string;
  enrollmentId: string;
  certificateNumber: string;
  verificationCode: string | null;
  recipientName: string;
  courseTitle: string;
  instructorName: string | null;
  completionDateUtc: string | null;
  issuedAtUtc: string;
  status: CertificateStatus;
  revokedAtUtc: string | null;
  revocationReason: string | null;
  templateId: string | null;
  verificationCount: number;
  lastVerifiedAtUtc: string | null;
  isReissued: boolean;
  certificateType: CertificateType;
  learningHours: number;
  studentUserId: string;
  courseId: string;
}

export interface Paged<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export interface VerificationHistoryEntry {
  id: string;
  result: string;
  method: string;
  ipAddress: string | null;
  userAgent: string | null;
  verifiedAtUtc: string;
}

export interface StudentLookup {
  id: string;
  name: string;
  email: string;
}

export interface CourseLookup {
  id: string;
  title: string;
}

export interface CorrectionRequest {
  recipientName?: string | null;
  courseTitle?: string | null;
  instructorName?: string | null;
  completionDateUtc?: string | null;
  reason: string;
}

export interface StudentCertificate {
  certificateId: string;
  enrollmentId: string;
  courseId: string;
  certificateNumber: string;
  verificationCode: string | null;
  recipientName: string;
  courseTitle: string;
  instructorName: string | null;
  certificateType: string;
  learningHours: number;
  status: CertificateStatus;
  issuedAtUtc: string;
  completionDateUtc: string | null;
  revokedAtUtc: string | null;
  revocationReason: string | null;
  verificationCount: number;
  lastVerifiedAtUtc: string | null;
  isReissued: boolean;
  verificationUrl: string;
}

export interface CertificateListParams {
  search?: string;
  courseId?: string;
  status?: CertificateStatus;
  page?: number;
  pageSize?: number;
}

const adminBase = '/admin/certificates';
const templateBase = '/admin/certificate-templates';

function listQuery(params: CertificateListParams): string {
  const search = new URLSearchParams();
  if (params.search) search.set('search', params.search);
  if (params.courseId) search.set('courseId', params.courseId);
  if (params.status) search.set('status', params.status);
  search.set('page', String(params.page ?? 1));
  search.set('pageSize', String(params.pageSize ?? 20));
  return search.toString();
}

export async function listTemplates(): Promise<CertificateTemplate[]> {
  return apiRequest<CertificateTemplate[]>(templateBase);
}

export async function createTemplate(request: TemplateRequest): Promise<CertificateTemplate> {
  return apiRequest<CertificateTemplate>(templateBase, { method: 'POST', body: JSON.stringify(request) });
}

export async function updateTemplate(id: string, request: TemplateRequest): Promise<CertificateTemplate> {
  return apiRequest<CertificateTemplate>(`${templateBase}/${id}`, { method: 'PUT', body: JSON.stringify(request) });
}

export async function deleteTemplate(id: string): Promise<void> {
  await apiRequest<void>(`${templateBase}/${id}`, { method: 'DELETE' });
}

export async function setDefaultTemplate(id: string): Promise<CertificateTemplate> {
  return apiRequest<CertificateTemplate>(`${templateBase}/${id}/default`, { method: 'POST' });
}

export async function listCertificates(params: CertificateListParams): Promise<Paged<AdminCertificate>> {
  return apiRequest<Paged<AdminCertificate>>(`${adminBase}?${listQuery(params)}`);
}

const CERTIFICATE_STATUS_NAMES: CertificateStatus[] = ['Issued', 'Revoked'];

function normalizeCertificateStatus(value: unknown): CertificateStatus {
  if (typeof value === 'number' && Number.isInteger(value) && value >= 0 && value < CERTIFICATE_STATUS_NAMES.length) {
    return CERTIFICATE_STATUS_NAMES[value];
  }
  if (typeof value === 'string') {
    const match = CERTIFICATE_STATUS_NAMES.find((name) => name.toLowerCase() === value.toLowerCase());
    if (match) return match;
    if (/^\d+$/.test(value)) return CERTIFICATE_STATUS_NAMES[Number(value)] ?? 'Issued';
  }
  return 'Issued';
}

export async function listMyCertificates(): Promise<StudentCertificate[]> {
  const items = await apiRequest<StudentCertificate[]>('/student/certificates/mine');
  return items.map((item) => ({ ...item, status: normalizeCertificateStatus(item.status) }));
}

export async function lookupStudents(search: string): Promise<StudentLookup[]> {
  return apiRequest<StudentLookup[]>(`${adminBase}/lookup/students?search=${encodeURIComponent(search)}`);
}

export async function lookupCourses(search: string): Promise<CourseLookup[]> {
  return apiRequest<CourseLookup[]>(`${adminBase}/lookup/courses?search=${encodeURIComponent(search)}`);
}

export async function issueCertificate(enrollmentId: string, templateId?: string | null): Promise<AdminCertificate> {
  return apiRequest<AdminCertificate>(`${adminBase}/issue`, { method: 'POST', body: JSON.stringify({ enrollmentId, templateId: templateId ?? null }) });
}

export async function bulkIssue(courseId: string, templateId?: string | null): Promise<{ created: number; skipped: number; total: number }> {
  return apiRequest(`${adminBase}/bulk-issue`, { method: 'POST', body: JSON.stringify({ courseId, templateId: templateId ?? null }) });
}

export async function revokeCertificate(id: string, reason: string): Promise<AdminCertificate> {
  return apiRequest<AdminCertificate>(`${adminBase}/${id}/revoke`, { method: 'POST', body: JSON.stringify({ reason }) });
}

export async function reissueCertificate(id: string): Promise<AdminCertificate> {
  return apiRequest<AdminCertificate>(`${adminBase}/${id}/reissue`, { method: 'POST' });
}

export async function correctCertificate(id: string, request: CorrectionRequest): Promise<AdminCertificate> {
  return apiRequest<AdminCertificate>(`${adminBase}/${id}/correct`, { method: 'POST', body: JSON.stringify(request) });
}

export async function getCertificateHistory(id: string): Promise<VerificationHistoryEntry[]> {
  return apiRequest<VerificationHistoryEntry[]>(`${adminBase}/${id}/history`);
}

export async function getTemplateHistory(id: string): Promise<TemplateHistoryEntry[]> {
  return apiRequest<TemplateHistoryEntry[]>(`${templateBase}/${id}/history`);
}

export async function downloadCertificate(id: string): Promise<void> {
  const token = getAccessToken();
  const response = await fetch(`/api/v1${adminBase}/${id}/download`, {
    method: 'GET',
    credentials: 'include',
    headers: token ? { Authorization: `Bearer ${token}` } : {}
  });
  if (!response.ok) throw new Error(`Download failed (${response.status})`);
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = `certificate-${id}.pdf`;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  URL.revokeObjectURL(url);
}