import { apiRequest, apiRequestRaw } from '../../services/api';

export type DiscussionCategory =
  | 'General'
  | 'CourseQuestion'
  | 'LessonQuestion'
  | 'ClinicalCase'
  | 'StudyGroup'
  | 'Announcement'
  | 'TechnicalSupport';

export type ReportReason =
  | 'Spam'
  | 'Abusive'
  | 'MisleadingMedical'
  | 'UnsafeClinicalAdvice'
  | 'IdentifiablePatientInfo'
  | 'OffTopic'
  | 'Other';

export interface AttachmentInput {
  fileName: string;
  contentType: string;
  dataUrl: string;
}

export interface AttachmentView {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  dataUrl: string;
}

export interface ReplyView {
  id: string;
  parentReplyId: string | null;
  body: string;
  authorUserId: string;
  authorName: string;
  isInstructor: boolean;
  isAnswer: boolean;
  score: number;
  viewerVote: number | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  canEdit: boolean;
  canModerate: boolean;
  attachments: AttachmentView[];
  children: ReplyView[];
}

export interface DiscussionListItem {
  id: string;
  title: string;
  body: string;
  authorUserId: string;
  authorName: string;
  category: DiscussionCategory;
  courseId: string | null;
  courseTitle: string | null;
  lessonId: string | null;
  tags: string;
  isPinned: boolean;
  isLocked: boolean;
  isAnswered: boolean;
  replyCount: number;
  score: number;
  viewCount: number;
  createdAtUtc: string;
  lastActivityAtUtc: string;
  canEdit: boolean;
  canModerate: boolean;
}

export interface DiscussionDetail extends Omit<DiscussionListItem, 'replyCount' | 'lastActivityAtUtc'> {
  answeredReplyId: string | null;
  viewerVote: number | null;
  updatedAtUtc: string;
  lastActivityAtUtc: string;
  canReply: boolean;
  attachments: AttachmentView[];
  replies: ReplyView[];
}

export interface DiscussionPage {
  items: DiscussionListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface VoteResult {
  score: number;
  viewerVote: number | null;
}

export interface TagCount {
  tag: string;
  count: number;
}

export interface CreateDiscussionInput {
  title: string;
  body: string;
  category: DiscussionCategory;
  courseId?: string | null;
  lessonId?: string | null;
  tags?: string | null;
  attachments?: AttachmentInput[];
}

export const CATEGORY_LABELS: Record<DiscussionCategory, string> = {
  General: 'General discussion',
  CourseQuestion: 'Course question',
  LessonQuestion: 'Lesson question',
  ClinicalCase: 'Clinical case',
  StudyGroup: 'Study group',
  Announcement: 'Announcement',
  TechnicalSupport: 'Technical support',
};

export const REPORT_REASON_LABELS: Record<ReportReason, string> = {
  Spam: 'Spam',
  Abusive: 'Abusive or harassment',
  MisleadingMedical: 'Misleading medical information',
  UnsafeClinicalAdvice: 'Unsafe clinical advice',
  IdentifiablePatientInfo: 'Identifiable patient information',
  OffTopic: 'Off topic',
  Other: 'Other',
};

function query(params: Record<string, string | number | undefined>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') search.set(key, String(value));
  }
  const encoded = search.toString();
  return encoded ? `?${encoded}` : '';
}

export async function listDiscussions(params: {
  search?: string;
  category?: DiscussionCategory;
  courseId?: string;
  tag?: string;
  sort?: string;
  page?: number;
  pageSize?: number;
}): Promise<DiscussionPage> {
  return apiRequest<DiscussionPage>(`/community/discussions${query({ ...params })}`);
}

export async function getDiscussion(id: string): Promise<DiscussionDetail> {
  return apiRequest<DiscussionDetail>(`/community/discussions/${encodeURIComponent(id)}`);
}

export async function createDiscussion(input: CreateDiscussionInput): Promise<DiscussionDetail> {
  return apiRequest<DiscussionDetail>('/community/discussions', {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export async function updateDiscussion(id: string, input: { title: string; body: string; tags?: string | null }): Promise<DiscussionDetail> {
  return apiRequest<DiscussionDetail>(`/community/discussions/${encodeURIComponent(id)}`, {
    method: 'PUT',
    body: JSON.stringify(input),
  });
}

export async function deleteDiscussion(id: string): Promise<void> {
  return apiRequest<void>(`/community/discussions/${encodeURIComponent(id)}`, { method: 'DELETE' });
}

export async function addReply(id: string, input: { body: string; parentReplyId?: string | null; attachments?: AttachmentInput[] }): Promise<ReplyView> {
  return apiRequest<ReplyView>(`/community/discussions/${encodeURIComponent(id)}/replies`, {
    method: 'POST',
    body: JSON.stringify(input),
  });
}

export async function updateReply(id: string, replyId: string, body: string): Promise<ReplyView> {
  return apiRequest<ReplyView>(`/community/discussions/${encodeURIComponent(id)}/replies/${encodeURIComponent(replyId)}`, {
    method: 'PUT',
    body: JSON.stringify({ body }),
  });
}

export async function deleteReply(id: string, replyId: string): Promise<void> {
  return apiRequest<void>(`/community/discussions/${encodeURIComponent(id)}/replies/${encodeURIComponent(replyId)}`, { method: 'DELETE' });
}

export async function voteDiscussion(id: string, value: number): Promise<VoteResult> {
  return apiRequest<VoteResult>(`/community/discussions/${encodeURIComponent(id)}/vote`, {
    method: 'POST',
    body: JSON.stringify({ value }),
  });
}

export async function voteReply(id: string, replyId: string, value: number): Promise<VoteResult> {
  return apiRequest<VoteResult>(`/community/discussions/${encodeURIComponent(id)}/replies/${encodeURIComponent(replyId)}/vote`, {
    method: 'POST',
    body: JSON.stringify({ value }),
  });
}

export async function pinDiscussion(id: string, pinned: boolean): Promise<void> {
  return apiRequest<void>(`/community/discussions/${encodeURIComponent(id)}/pin`, {
    method: 'POST',
    body: JSON.stringify({ pinned }),
  });
}

export async function lockDiscussion(id: string, locked: boolean): Promise<void> {
  return apiRequest<void>(`/community/discussions/${encodeURIComponent(id)}/lock`, {
    method: 'POST',
    body: JSON.stringify({ locked }),
  });
}

export async function markAnswer(id: string, replyId: string | null): Promise<DiscussionDetail> {
  return apiRequest<DiscussionDetail>(`/community/discussions/${encodeURIComponent(id)}/answer`, {
    method: 'POST',
    body: JSON.stringify({ replyId }),
  });
}

export async function reportDiscussion(id: string, reason: ReportReason, details?: string): Promise<void> {
  return apiRequest<void>(`/community/discussions/${encodeURIComponent(id)}/report`, {
    method: 'POST',
    body: JSON.stringify({ reason, details }),
  });
}

export async function reportReply(id: string, replyId: string, reason: ReportReason, details?: string): Promise<void> {
  return apiRequest<void>(`/community/discussions/${encodeURIComponent(id)}/replies/${encodeURIComponent(replyId)}/report`, {
    method: 'POST',
    body: JSON.stringify({ reason, details }),
  });
}

export async function listTags(): Promise<TagCount[]> {
  return apiRequest<TagCount[]>('/community/tags');
}

export async function listCategories(): Promise<DiscussionCategory[]> {
  return apiRequest<DiscussionCategory[]>('/community/categories');
}

export interface SuspensionView {
  id: string;
  reason: string;
  suspendedUntilUtc: string;
  createdAtUtc: string;
}

export async function getMySuspension(): Promise<SuspensionView | null> {
  return apiRequest<SuspensionView | null>('/community/my-suspension');
}

export interface ReportItem {
  id: string;
  reporterUserId: string;
  reporterName: string;
  discussionId: string | null;
  replyId: string | null;
  reason: ReportReason;
  details: string;
  status: string;
  resolutionNotes: string | null;
  reviewedAtUtc: string | null;
  createdAtUtc: string;
}

export interface ReportPage {
  items: ReportItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface HistoryItem {
  id: string;
  targetUserId: string | null;
  targetUserName: string | null;
  discussionId: string | null;
  replyId: string | null;
  moderatorUserId: string;
  moderatorName: string;
  action: string;
  reason: string;
  createdAtUtc: string;
}

export interface HistoryPage {
  items: HistoryItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export async function listReports(status: string | undefined, page: number, pageSize: number): Promise<ReportPage> {
  return apiRequest<ReportPage>(`/admin/community/moderation/reports${query({ status, page, pageSize })}`);
}

export async function reviewReport(reportId: string, decision: string, notes?: string): Promise<ReportItem> {
  return apiRequest<ReportItem>(`/admin/community/moderation/reports/${encodeURIComponent(reportId)}/review`, {
    method: 'POST',
    body: JSON.stringify({ decision, notes }),
  });
}

export async function setDiscussionStatus(discussionId: string, status: string, reason?: string): Promise<void> {
  return apiRequest<void>(`/admin/community/moderation/discussions/${encodeURIComponent(discussionId)}/status`, {
    method: 'POST',
    body: JSON.stringify({ status, reason }),
  });
}

export async function warnUser(userId: string, reason: string): Promise<void> {
  return apiRequest<void>(`/admin/community/moderation/users/${encodeURIComponent(userId)}/warn`, {
    method: 'POST',
    body: JSON.stringify({ reason }),
  });
}

export async function suspendUser(userId: string, reason: string, until?: string): Promise<void> {
  return apiRequest<void>(`/admin/community/moderation/users/${encodeURIComponent(userId)}/suspend`, {
    method: 'POST',
    body: JSON.stringify({ reason, until }),
  });
}

export async function reinstateUser(userId: string): Promise<void> {
  return apiRequest<void>(`/admin/community/moderation/users/${encodeURIComponent(userId)}/reinstate`, { method: 'POST' });
}

export async function listHistory(page: number, pageSize: number): Promise<HistoryPage> {
  return apiRequest<HistoryPage>(`/admin/community/moderation/history${query({ page, pageSize })}`);
}

export interface ModerationSummary {
  pendingReports: number;
  underReview: number;
  resolvedReports: number;
  removedContent: number;
  hiddenContent: number;
  flaggedContent: number;
}

export async function getModerationSummary(): Promise<ModerationSummary> {
  return apiRequest<ModerationSummary>('/admin/community/moderation/summary');
}
export interface ModerationAnalytics {
  reportTrends: { date: string; count: number }[];
  resolvedTrends: { date: string; count: number }[];
  contentTypeBreakdown: Record<string, number>;
  reportReasonBreakdown: Record<string, number>;
  moderationOutcomes: Record<string, number>;
  averageResolutionHours: number;
  openBacklog: number;
}

export async function getModerationAnalytics(): Promise<ModerationAnalytics> {
  return apiRequest<ModerationAnalytics>('/admin/community/moderation/analytics');
}

export async function exportModerationCsv(status?: string): Promise<void> {
  const qs = status ? `?status=${encodeURIComponent(status)}` : '';
  const res = await apiRequestRaw(`/admin/community/moderation/export${qs}`);
  const blob = await res.blob();
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = `community-moderation-${new Date().toISOString().slice(0, 10)}.csv`;
  a.click();
  URL.revokeObjectURL(url);
}
