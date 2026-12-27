import { HubConnectionBuilder, HubConnection, LogLevel } from '@microsoft/signalr';
import { apiRequest, apiRequestRaw, getAccessToken } from '../../services/api';

export type ConversationKind = 'Direct' | 'Support';
export type MessageStatus = 'Sent' | 'Edited' | 'Retracted';

export interface MessageAttachmentInput {
  fileName: string;
  contentType: string;
  dataUrl: string;
}

export interface MessageAttachmentView {
  id: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  dataUrl: string;
}

export interface MessageView {
  id: string;
  conversationId: string;
  senderUserId: string;
  senderName: string;
  body: string;
  status: MessageStatus;
  isRead: boolean;
  canEdit: boolean;
  canRetract: boolean;
  createdAtUtc: string;
  editedAtUtc: string | null;
  attachments: MessageAttachmentView[];
}

export interface ConversationListItem {
  id: string;
  kind: ConversationKind;
  subject: string | null;
  otherUserId: string;
  otherName: string;
  lastMessagePreview: string | null;
  lastMessageAtUtc: string | null;
  unreadCount: number;
  isArchived: boolean;
  createdAtUtc: string;
}

export interface ConversationParticipantView {
  userId: string;
  name: string;
  isBlocked: boolean;
}

export interface ConversationDetail {
  id: string;
  kind: ConversationKind;
  subject: string | null;
  isArchived: boolean;
  participants: ConversationParticipantView[];
  messages: MessageView[];
  hasMore: boolean;
}

export interface ConversationPage {
  items: ConversationListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface UnreadCount {
  count: number;
}

export interface BlockView {
  id: string;
  blockedUserId: string;
  blockedUserName: string;
  createdAtUtc: string;
}

function query(params: Record<string, string | number | boolean | undefined>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') search.set(key, String(value));
  }
  const encoded = search.toString();
  return encoded ? `?${encoded}` : '';
}

export async function listConversations(params: { archived?: boolean; search?: string; page?: number; pageSize?: number }): Promise<ConversationPage> {
  return apiRequest<ConversationPage>(`/messaging/conversations${query({ ...params })}`);
}

export async function createConversation(input: { recipientUserId: string; subject?: string | null; kind?: ConversationKind }): Promise<ConversationDetail> {
  return apiRequest<ConversationDetail>('/messaging/conversations', { method: 'POST', body: JSON.stringify(input) });
}

export async function getConversation(id: string, params: { pageSize?: number; before?: string } = {}): Promise<ConversationDetail> {
  return apiRequest<ConversationDetail>(`/messaging/conversations/${encodeURIComponent(id)}${query({ ...params })}`);
}

export async function sendMessage(id: string, input: { body: string; attachments?: MessageAttachmentInput[] }): Promise<MessageView> {
  return apiRequest<MessageView>(`/messaging/conversations/${encodeURIComponent(id)}/messages`, { method: 'POST', body: JSON.stringify(input) });
}

export async function editMessage(id: string, messageId: string, body: string): Promise<MessageView> {
  return apiRequest<MessageView>(`/messaging/conversations/${encodeURIComponent(id)}/messages/${encodeURIComponent(messageId)}`, { method: 'PUT', body: JSON.stringify({ body }) });
}

export async function retractMessage(id: string, messageId: string): Promise<void> {
  return apiRequest<void>(`/messaging/conversations/${encodeURIComponent(id)}/messages/${encodeURIComponent(messageId)}`, { method: 'DELETE' });
}

export async function markRead(id: string): Promise<void> {
  return apiRequest<void>(`/messaging/conversations/${encodeURIComponent(id)}/read`, { method: 'POST' });
}

export async function setArchived(id: string, archived: boolean): Promise<void> {
  return apiRequest<void>(`/messaging/conversations/${encodeURIComponent(id)}/archive`, { method: 'POST', body: JSON.stringify({ archived }) });
}

export async function unreadCount(): Promise<UnreadCount> {
  return apiRequest<UnreadCount>('/messaging/unread-count');
}

export async function blockUser(userId: string): Promise<void> {
  return apiRequest<void>(`/messaging/users/${encodeURIComponent(userId)}/block`, { method: 'POST' });
}

export async function unblockUser(userId: string): Promise<void> {
  return apiRequest<void>(`/messaging/users/${encodeURIComponent(userId)}/block`, { method: 'DELETE' });
}

export async function listBlocks(): Promise<BlockView[]> {
  return apiRequest<BlockView[]>('/messaging/blocks');
}

export async function reportConversation(id: string, input: { messageId?: string | null; reason: string; details?: string }): Promise<void> {
  return apiRequest<void>(`/messaging/conversations/${encodeURIComponent(id)}/report`, { method: 'POST', body: JSON.stringify(input) });
}

export interface AdminConversationItem {
  id: string;
  kind: ConversationKind;
  subject: string | null;
  createdAtUtc: string;
  lastMessageAtUtc: string;
  participants: string[];
  messageCount: number;
}

export interface AdminConversationPage {
  items: AdminConversationItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface MessageReportItem {
  id: string;
  reporterUserId: string;
  reporterName: string;
  conversationId: string;
  messageId: string | null;
  reason: string;
  details: string;
  status: string;
  resolutionNotes: string | null;
  reviewedAtUtc: string | null;
  createdAtUtc: string;
}

export interface MessageReportPage {
  items: MessageReportItem[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export async function adminListConversations(search: string | undefined, page: number, pageSize: number): Promise<AdminConversationPage> {
  return apiRequest<AdminConversationPage>(`/admin/messaging/conversations${query({ search, page, pageSize })}`);
}

export async function adminListReports(status: string | undefined, page: number, pageSize: number): Promise<MessageReportPage> {
  return apiRequest<MessageReportPage>(`/admin/messaging/reports${query({ status, page, pageSize })}`);
}

export async function adminReviewReport(reportId: string, status: string, notes?: string): Promise<void> {
  return apiRequest<void>(`/admin/messaging/reports/${encodeURIComponent(reportId)}/review`, { method: 'POST', body: JSON.stringify({ status, notes }) });
}

export interface MessagingSummary {
  totalMessages: number;
  activeConversations: number;
  messagesToday: number;
  unreadMessages: number;
  failedDeliveries: number;
  reportedMessages: number;
}

export async function adminSummary(): Promise<MessagingSummary> {
  return apiRequest<MessagingSummary>('/admin/messaging/summary');
}

export function createMessagingConnection(): HubConnection {
  return new HubConnectionBuilder()
    .withUrl('/hubs/messaging', {
      accessTokenFactory: () => getAccessToken() ?? '',
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();
}
export interface MessagingAnalytics {
  messageTrends: { date: string; count: number }[];
  conversationTrends: { date: string; count: number }[];
  totalMessages: number;
  totalConversations: number;
  unreadMessages: number;
  reportReasonBreakdown: Record<string, number>;
  reportStatusBreakdown: Record<string, number>;
  averageMessagesPerConversation: number;
}

export async function adminAnalytics(): Promise<MessagingAnalytics> {
  return apiRequest<MessagingAnalytics>('/admin/messaging/analytics');
}

export async function exportMessagingCsv(status?: string): Promise<void> {
  const qs = status ? `?status=${encodeURIComponent(status)}` : '';
  const res = await apiRequestRaw(`/admin/messaging/export${qs}`);
  const blob = await res.blob();
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = `messaging-reports-${new Date().toISOString().slice(0, 10)}.csv`;
  a.click();
  URL.revokeObjectURL(url);
}
