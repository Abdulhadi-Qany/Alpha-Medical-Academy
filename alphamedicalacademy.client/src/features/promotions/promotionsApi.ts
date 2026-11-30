import { apiRequest } from '../../services/api';

export type CouponType = 'Percentage' | 'FixedAmount';
export type CouponScope = 'All' | 'Course' | 'Category' | 'Membership';
export type CampaignStatus = 'Draft' | 'Scheduled' | 'Active' | 'Completed' | 'Cancelled';
export type ScholarshipType = 'Full' | 'Partial';
export type ScholarshipStatus = 'Draft' | 'Active' | 'Closed';
export type ScholarshipApplicationStatus = 'Submitted' | 'UnderReview' | 'Approved' | 'Rejected' | 'Withdrawn';
export type OrganizationType = 'Hospital' | 'MedicalInstitution' | 'University' | 'TrainingOrganization' | 'Other';
export type OrganizationStatus = 'Active' | 'Suspended';
export type OrganizationMemberStatus = 'Active' | 'Revoked';

export interface DiscountLine {
  courseId: string | null;
  membershipPlanId: string | null;
  description: string;
  amount: number;
}

export interface DiscountPreview {
  currency: string;
  subtotal: number;
  discount: number;
  tax: number;
  total: number;
  couponId: string | null;
  couponCode: string | null;
  campaignId: string | null;
  campaignName: string | null;
  lines: DiscountLine[];
}

export interface Coupon {
  id: string;
  code: string;
  description: string;
  type: CouponType;
  value: number;
  currency: string;
  scope: CouponScope;
  minPurchaseAmount: number;
  maxDiscountAmount: number | null;
  startsAtUtc: string | null;
  expiresAtUtc: string | null;
  usageLimit: number | null;
  perUserLimit: number;
  firstPurchaseOnly: boolean;
  membershipPlanId: string | null;
  isActive: boolean;
  courseIds: string[];
  categoryIds: string[];
}

export interface Campaign {
  id: string;
  name: string;
  description: string;
  startsAtUtc: string;
  endsAtUtc: string;
  status: CampaignStatus;
  discountType: CouponType;
  discountValue: number;
  currency: string;
  minPurchaseAmount: number;
  courseIds: string[];
  categoryIds: string[];
}

export interface CampaignPerformance {
  id: string;
  name: string;
  orderCount: number;
  completedOrders: number;
  totalRevenue: number;
  totalDiscount: number;
}

export interface Scholarship {
  id: string;
  name: string;
  description: string;
  type: ScholarshipType;
  coveragePercent: number;
  currency: string;
  eligibilityCriteria: string[];
  durationMonths: number;
  startsAtUtc: string;
  endsAtUtc: string;
  status?: ScholarshipStatus;
  applicationOpen?: boolean;
  courseIds?: string[];
}

export interface ScholarshipApplication {
  id: string;
  scholarshipId: string;
  scholarshipName: string;
  status: ScholarshipApplicationStatus;
  statement: string;
  supportingDocumentsJson: string;
  eligibilityAnswersJson: string;
  awardedPercent: number | null;
  decisionNotes: string | null;
  reviewedAtUtc: string | null;
  createdAtUtc: string;
}

export interface AdminScholarshipApplication extends ScholarshipApplication {
  studentId: string;
  studentName: string;
  studentEmail: string;
}

export interface Institution {
  id: string;
  name: string;
  type: OrganizationType;
  contactEmail: string;
  status: OrganizationStatus;
  allocatedSeats: number | null;
}

export interface InstitutionMember {
  id: string;
  studentId: string;
  studentName: string;
  studentEmail: string;
  status: OrganizationMemberStatus;
  joinedAtUtc: string;
}

export interface InstitutionReport {
  id: string;
  name: string;
  type: string;
  status: string;
  allocatedSeats: number | null;
  totalMembers: number;
  activeMembers: number;
  revokedMembers: number;
  courseCount: number;
  enrollments: number;
}

export interface CouponInput {
  code: string;
  description?: string | null;
  type: CouponType;
  value: number;
  currency?: string | null;
  scope: CouponScope;
  minPurchaseAmount?: number;
  maxDiscountAmount?: number | null;
  startsAtUtc?: string | null;
  expiresAtUtc?: string | null;
  usageLimit?: number | null;
  perUserLimit?: number;
  firstPurchaseOnly?: boolean;
  membershipPlanId?: string | null;
  isActive?: boolean;
  courseIds?: string[];
  categoryIds?: string[];
}

export interface CampaignInput {
  name: string;
  description?: string | null;
  startsAtUtc: string;
  endsAtUtc: string;
  status?: CampaignStatus;
  discountType: CouponType;
  discountValue: number;
  currency?: string | null;
  minPurchaseAmount?: number;
  courseIds?: string[];
  categoryIds?: string[];
}

export interface ScholarshipInput {
  name: string;
  description?: string | null;
  type: ScholarshipType;
  coveragePercent: number;
  currency?: string | null;
  eligibilityCriteriaJson?: string | null;
  durationMonths: number;
  startsAtUtc: string;
  endsAtUtc: string;
  status?: ScholarshipStatus;
  applicationOpen: boolean;
  courseIds?: string[];
}

export interface ValidateItem {
  itemType: string;
  courseId?: string | null;
  membershipPlanId?: string | null;
  quantity?: number;
}

const adminBase = '/admin/promotions';

export async function validateDiscount(items: ValidateItem[], couponCode?: string | null, campaignId?: string | null): Promise<DiscountPreview> {
  return apiRequest<DiscountPreview>('/coupons/validate', {
    method: 'POST',
    body: JSON.stringify({ items, couponCode: couponCode ?? null, campaignId: campaignId ?? null })
  });
}

export async function listOpenScholarships(): Promise<Scholarship[]> {
  return apiRequest<Scholarship[]>('/scholarships');
}

export async function myApplications(): Promise<ScholarshipApplication[]> {
  return apiRequest<ScholarshipApplication[]>('/scholarships/my');
}

export async function applyToScholarship(id: string, statement: string, supportingDocumentsJson?: string, eligibilityAnswersJson?: string): Promise<{ id: string; status: string }> {
  return apiRequest<{ id: string; status: string }>(`/scholarships/${id}/apply`, {
    method: 'POST',
    body: JSON.stringify({ statement, supportingDocumentsJson: supportingDocumentsJson ?? null, eligibilityAnswersJson: eligibilityAnswersJson ?? null })
  });
}

export async function withdrawApplication(id: string): Promise<void> {
  await apiRequest<void>(`/scholarships/applications/${id}/withdraw`, { method: 'POST' });
}

export async function myInstitutions(): Promise<Institution[]> {
  return apiRequest<Institution[]>('/institutions/my');
}

export async function adminCoupons(): Promise<Coupon[]> {
  return apiRequest<Coupon[]>(`${adminBase}/coupons`);
}

export async function createCoupon(input: CouponInput): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`${adminBase}/coupons`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateCoupon(id: string, input: CouponInput): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`${adminBase}/coupons/${id}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function archiveCoupon(id: string): Promise<void> {
  await apiRequest<void>(`${adminBase}/coupons/${id}/archive`, { method: 'POST' });
}

export async function adminCampaigns(): Promise<Campaign[]> {
  return apiRequest<Campaign[]>(`${adminBase}/campaigns`);
}

export async function createCampaign(input: CampaignInput): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`${adminBase}/campaigns`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateCampaign(id: string, input: CampaignInput): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`${adminBase}/campaigns/${id}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function setCampaignStatus(id: string, status: CampaignStatus): Promise<void> {
  await apiRequest<void>(`${adminBase}/campaigns/${id}/status`, { method: 'POST', body: JSON.stringify({ status }) });
}

export async function campaignPerformance(id: string): Promise<CampaignPerformance> {
  return apiRequest<CampaignPerformance>(`${adminBase}/campaigns/${id}/performance`);
}

export async function adminScholarships(): Promise<Scholarship[]> {
  return apiRequest<Scholarship[]>('/admin/scholarships');
}

export async function createScholarship(input: ScholarshipInput): Promise<{ id: string }> {
  return apiRequest<{ id: string }>('/admin/scholarships', { method: 'POST', body: JSON.stringify(input) });
}

export async function updateScholarship(id: string, input: ScholarshipInput): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`/admin/scholarships/${id}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function closeScholarship(id: string): Promise<void> {
  await apiRequest<void>(`/admin/scholarships/${id}/close`, { method: 'POST' });
}

export async function adminApplications(status?: ScholarshipApplicationStatus): Promise<AdminScholarshipApplication[]> {
  const query = status ? `?status=${status}` : '';
  return apiRequest<AdminScholarshipApplication[]>(`/admin/scholarships/applications${query}`);
}

export async function reviewApplication(id: string, approve: boolean, notes?: string, awardedPercent?: number | null): Promise<{ id: string; status: string; awardedPercent: number | null }> {
  return apiRequest<{ id: string; status: string; awardedPercent: number | null }>(`/admin/scholarships/applications/${id}/review`, {
    method: 'POST',
    body: JSON.stringify({ approve, notes: notes ?? null, awardedPercent: awardedPercent ?? null })
  });
}

export async function adminInstitutions(): Promise<Institution[]> {
  return apiRequest<Institution[]>('/admin/institutions');
}

export async function createInstitution(name: string, type: OrganizationType, contactEmail?: string, allocatedSeats?: number | null): Promise<{ id: string }> {
  return apiRequest<{ id: string }>('/admin/institutions', {
    method: 'POST',
    body: JSON.stringify({ name, type, contactEmail: contactEmail ?? null, allocatedSeats: allocatedSeats ?? null })
  });
}

export async function addInstitutionCourse(id: string, courseId: string): Promise<void> {
  await apiRequest<void>(`/admin/institutions/${id}/courses`, { method: 'POST', body: JSON.stringify({ courseId }) });
}

export async function institutionMembers(id: string): Promise<InstitutionMember[]> {
  return apiRequest<InstitutionMember[]>(`/admin/institutions/${id}/members`);
}

export async function allocateMember(id: string, studentId: string): Promise<{ id: string; studentUserId: string; status: string }> {
  return apiRequest<{ id: string; studentUserId: string; status: string }>(`/admin/institutions/${id}/members`, {
    method: 'POST',
    body: JSON.stringify({ studentId })
  });
}

export async function revokeMember(id: string, studentId: string): Promise<void> {
  await apiRequest<void>(`/admin/institutions/${id}/members/${studentId}/revoke`, { method: 'POST' });
}

export async function institutionReport(id: string): Promise<InstitutionReport> {
  return apiRequest<InstitutionReport>(`/admin/institutions/${id}/report`);
}