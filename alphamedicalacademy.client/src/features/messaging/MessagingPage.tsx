import { useCallback, useEffect, useRef, useState } from 'react';
import { HubConnection } from '@microsoft/signalr';
import { ApiError } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { notificationChangeEvent } from '../notifications/NotificationsPage';
import {
  blockUser,
  createConversation,
  createMessagingConnection,
  editMessage,
  getConversation,
  listBlocks,
  listConversations,
  markRead,
  reportConversation,
  retractMessage,
  sendMessage,
  setArchived,
  unblockUser,
  unreadCount,
} from './messagingApi';
import type {
  BlockView,
  ConversationDetail,
  ConversationListItem,
  ConversationPage,
  MessageAttachmentInput,
  MessageView,
  UnreadCount,
} from './messagingApi';

export function MessagingPage() {
  const { user } = useAuth();
  const [conversations, setConversations] = useState<ConversationListItem[]>([]);
  const [page, setPage] = useState(1);
  const [total, setTotal] = useState(0);
  const [archived, setArchivedFilter] = useState(false);
  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [detail, setDetail] = useState<ConversationDetail | null>(null);
  const [unread, setUnread] = useState(0);
  const [blocks, setBlocks] = useState<BlockView[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loadingList, setLoadingList] = useState(true);
  const [showNew, setShowNew] = useState(false);
  const connectionRef = useRef<HubConnection | null>(null);
  const selectedRef = useRef<string | null>(null);
  const detailEndRef = useRef<HTMLDivElement | null>(null);

  selectedRef.current = selectedId;

  const loadConversations = useCallback(async () => {
    try {
      const result: ConversationPage = await listConversations({ archived, search: search || undefined, page, pageSize: 15 });
      setConversations(result.items);
      setTotal(result.totalCount);
    } catch (loadError) {
      setError(messageFor(loadError));
    } finally {
      setLoadingList(false);
    }
  }, [archived, search, page]);

  const refreshUnread = useCallback(async () => {
    try {
      const result: UnreadCount = await unreadCount();
      setUnread(result.count);
    } catch {
      /* ignore */
    }
  }, []);

  useEffect(() => { void loadConversations(); }, [loadConversations]);
  useEffect(() => { void refreshUnread(); listBlocks().then(setBlocks).catch(() => setBlocks([])); }, [refreshUnread]);

  const openConversation = useCallback(async (id: string) => {
    setSelectedId(id);
    setError(null);
    try {
      const conversation = await getConversation(id, { pageSize: 50 });
      setDetail(conversation);
      await markRead(id);
      void refreshUnread();
      void loadConversations();
      if (connectionRef.current?.state === 'Connected') {
        await connectionRef.current.invoke('LeaveConversation', selectedRef.current).catch(() => undefined);
        await connectionRef.current.invoke('JoinConversation', id).catch(() => undefined);
      }
    } catch (openError) {
      setError(messageFor(openError));
    }
  }, [refreshUnread, loadConversations]);

  useEffect(() => {
    let disposed = false;
    const connection = createMessagingConnection();
    connectionRef.current = connection;

    connection.on('messageReceived', (message: MessageView) => {
      if (disposed) return;
      if (selectedRef.current === message.conversationId) {
        setDetail((current) => current && current.id === message.conversationId
          ? { ...current, messages: [...current.messages.filter((m) => m.id !== message.id), message] }
          : current);
        detailEndRef.current?.scrollIntoView({ behavior: 'smooth' });
      }
      void loadConversations();
      void refreshUnread();
    });
    connection.on('messageEdited', (message: MessageView) => {
      setDetail((current) => current ? { ...current, messages: current.messages.map((m) => m.id === message.id ? message : m) } : current);
    });
    connection.on('messageRetracted', (conversationId: string, messageId: string) => {
      setDetail((current) => current && current.id === conversationId
        ? { ...current, messages: current.messages.map((m) => m.id === messageId ? { ...m, body: '[message retracted]', status: 'Retracted', attachments: [] } : m) }
        : current);
    });
    connection.on('conversationUpdated', () => { void loadConversations(); void refreshUnread(); });
    connection.on('notificationReceived', () => {
      window.dispatchEvent(new Event(notificationChangeEvent));
      void refreshUnread();
    });

    connection.start().then(() => {
      if (selectedRef.current) void connection.invoke('JoinConversation', selectedRef.current).catch(() => undefined);
    }).catch(() => undefined);

    return () => {
      disposed = true;
      connection.stop().catch(() => undefined);
      connectionRef.current = null;
    };
  }, [loadConversations, refreshUnread]);

  useEffect(() => {
    detailEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [detail?.messages.length]);

  async function toggleArchive() {
    if (!detail) return;
    try {
      await setArchived(detail.id, !detail.isArchived);
      setDetail({ ...detail, isArchived: !detail.isArchived });
      void loadConversations();
    } catch (archiveError) {
      setError(messageFor(archiveError));
    }
  }

  return (
    <section className="dashboard-page messaging-page">
      <div className="messaging-heading">
        <div>
          <div className="eyebrow">Your account</div>
          <h1>Messages</h1>
        </div>
        <div className="messaging-heading-actions">
          <span className="messaging-unread">{unread} unread</span>
          <button className="button button-primary" onClick={() => setShowNew(true)} type="button">New message</button>
        </div>
      </div>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="messaging-toolbar">
        <input
          aria-label="Search conversations"
          placeholder="Search conversations…"
          type="search"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          onKeyDown={(e) => { if (e.key === 'Enter') { setPage(1); void loadConversations(); } }}
        />
        <button className={`community-tag${!archived ? ' is-active' : ''}`} onClick={() => { setArchivedFilter(false); setPage(1); }} type="button">Inbox</button>
        <button className={`community-tag${archived ? ' is-active' : ''}`} onClick={() => { setArchivedFilter(true); setPage(1); }} type="button">Archived</button>
      </div>

      <div className="messaging-layout">
        <aside className="messaging-list">
          {loadingList ? <div className="catalog-loading" role="status">Loading…</div>
            : conversations.length === 0 ? <div className="community-empty">No conversations.</div>
              : conversations.map((conversation) => (
                <button
                  className={`messaging-list-item${selectedId === conversation.id ? ' is-active' : ''}`}
                  key={conversation.id}
                  onClick={() => void openConversation(conversation.id)}
                  type="button"
                >
                  <span className="messaging-list-top">
                    <span className="messaging-list-name">{conversation.otherName}</span>
                    {conversation.unreadCount > 0 && <span className="messaging-badge">{conversation.unreadCount}</span>}
                  </span>
                  {conversation.subject && <span className="messaging-list-subject">{conversation.subject}</span>}
                  <span className="messaging-list-preview">{conversation.lastMessagePreview ?? 'No messages yet'}</span>
                </button>
              ))}
          {total > 15 && (
            <nav className="notification-pagination" aria-label="Conversation pages">
              <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((v) => v - 1)} type="button">Prev</button>
              <span>{page}</span>
              <button className="button button-outline" disabled={page * 15 >= total} onClick={() => setPage((v) => v + 1)} type="button">Next</button>
            </nav>
          )}
          {blocks.length > 0 && (
            <div className="messaging-blocked">
              <div className="eyebrow">Blocked</div>
              {blocks.map((block) => (
                <div className="messaging-blocked-row" key={block.id}>
                  <span>{block.blockedUserName}</span>
                  <button className="text-link" onClick={async () => { await unblockUser(block.blockedUserId); listBlocks().then(setBlocks).catch(() => undefined); }} type="button">Unblock</button>
                </div>
              ))}
            </div>
          )}
        </aside>

        <main className="messaging-thread">
          {!detail ? (
            <div className="community-empty">Select a conversation to start messaging.</div>
          ) : (
            <>
              <div className="messaging-thread-head">
                <div>
                  <h2>{detail.subject ?? detail.participants.find((p) => p.userId !== user?.id)?.name ?? 'Conversation'}</h2>
                  <span className="community-card-meta">{detail.participants.filter((p) => p.userId !== user?.id).map((p) => p.name).join(', ')}</span>
                </div>
                <div className="community-actions">
                  <button className="button button-outline" onClick={() => void toggleArchive()} type="button">{detail.isArchived ? 'Unarchive' : 'Archive'}</button>
                  {detail.participants.filter((p) => p.userId !== user?.id).map((p) => (
                    <button
                      className="button button-outline"
                      key={p.userId}
                      onClick={async () => {
                        try {
                          if (p.isBlocked) { await unblockUser(p.userId); } else { await blockUser(p.userId); }
                          const refreshed = await getConversation(detail.id, { pageSize: 50 });
                          setDetail(refreshed);
                          listBlocks().then(setBlocks).catch(() => undefined);
                        } catch (blockError) { setError(messageFor(blockError)); }
                      }}
                      type="button"
                    >{p.isBlocked ? 'Unblock' : 'Block'}</button>
                  ))}
                  <ReportButton conversationId={detail.id} />
                </div>
              </div>

              <div className="messaging-messages">
                {detail.messages.map((message) => (
                  <MessageBubble
                    key={message.id}
                    conversationId={detail.id}
                    message={message}
                    mine={message.senderUserId === user?.id}
                    onChanged={async () => { setDetail(await getConversation(detail.id, { pageSize: 50 })); void loadConversations(); }}
                  />
                ))}
                <div ref={detailEndRef} />
              </div>

              <ComposeBox conversationId={detail.id} onSent={(message) => {
                setDetail((current) => current ? { ...current, messages: [...current.messages.filter((m) => m.id !== message.id), message] } : current);
                void loadConversations();
              }} />
            </>
          )}
        </main>
      </div>

      {showNew && (
        <NewConversationModal
          onClose={() => setShowNew(false)}
          onCreated={async (conversation) => { setShowNew(false); await openConversation(conversation.id); void loadConversations(); }}
        />
      )}
    </section>
  );
}

function MessageBubble({ conversationId, message, mine, onChanged }: {
  conversationId: string;
  message: MessageView;
  mine: boolean;
  onChanged: () => Promise<void>;
}) {
  const [editing, setEditing] = useState(false);
  const [body, setBody] = useState(message.body);
  const [error, setError] = useState<string | null>(null);

  async function save() {
    try { await editMessage(conversationId, message.id, body.trim()); setEditing(false); await onChanged(); }
    catch (e) { setError(messageFor(e)); }
  }
  async function retract() {
    try { await retractMessage(conversationId, message.id); await onChanged(); }
    catch (e) { setError(messageFor(e)); }
  }

  return (
    <div className={`messaging-bubble${mine ? ' is-mine' : ''}${message.status === 'Retracted' ? ' is-retracted' : ''}`}>
      <div className="messaging-bubble-head">
        <span className="messaging-bubble-author">{mine ? 'You' : message.senderName}</span>
        <span className="messaging-bubble-time">{formatTime(message.createdAtUtc)}{message.status === 'Edited' ? ' (edited)' : ''}</span>
      </div>
      {editing ? (
        <div className="messaging-edit">
          <textarea aria-label="Edit message" value={body} onChange={(e) => setBody(e.target.value)} maxLength={20000} />
          <div className="community-actions">
            <button className="button button-primary" onClick={() => void save()} type="button">Save</button>
            <button className="button button-outline" onClick={() => setEditing(false)} type="button">Cancel</button>
          </div>
        </div>
      ) : (
        <div className="messaging-bubble-body">{message.body || (message.attachments.length > 0 ? '' : '…')}</div>
      )}
      {message.attachments.length > 0 && (
        <div className="community-attachments">
          {message.attachments.map((file) => (
            <a className="community-attachment" download={file.fileName} href={file.dataUrl} key={file.id} target="_blank" rel="noreferrer">{file.fileName}</a>
          ))}
        </div>
      )}
      {error && <p className="catalog-error" role="alert">{error}</p>}
      {message.status !== 'Retracted' && (message.canEdit || message.canRetract) && (
        <div className="messaging-bubble-actions">
          {message.canEdit && !editing && <button className="text-link" onClick={() => setEditing(true)} type="button">Edit</button>}
          {message.canRetract && <button className="text-link" onClick={() => void retract()} type="button">Retract</button>}
        </div>
      )}
    </div>
  );
}

function ComposeBox({ conversationId, onSent }: { conversationId: string; onSent: (message: MessageView) => void }) {
  const [body, setBody] = useState('');
  const [attachments, setAttachments] = useState<MessageAttachmentInput[]>([]);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function submit() {
    if (!body.trim() && attachments.length === 0) return;
    setSending(true);
    setError(null);
    try {
      const message = await sendMessage(conversationId, { body: body.trim(), attachments: attachments.length > 0 ? attachments : undefined });
      setBody('');
      setAttachments([]);
      onSent(message);
    } catch (sendError) {
      setError(messageFor(sendError));
    } finally {
      setSending(false);
    }
  }

  async function onFiles(files: FileList | null) {
    if (!files) return;
    setError(null);
    const selected = Array.from(files).slice(0, 3);
    const encoded: MessageAttachmentInput[] = [];
    for (const file of selected) {
      if (file.size > 1_500_000) { setError('Each attachment must be 1.5 MB or smaller.'); return; }
      encoded.push({ fileName: file.name.slice(0, 260), contentType: file.type || 'application/octet-stream', dataUrl: await readAsDataUrl(file) });
    }
    setAttachments(encoded);
  }

  return (
    <div className="messaging-compose">
      {error && <p className="catalog-error" role="alert">{error}</p>}
      <textarea aria-label="Message" placeholder="Write a message…" value={body} onChange={(e) => setBody(e.target.value)} maxLength={20000} />
      <div className="messaging-compose-actions">
        <input aria-label="Attachments" type="file" multiple onChange={(e) => void onFiles(e.target.files)} />
        {attachments.length > 0 && <span className="community-card-meta">{attachments.map((a) => a.fileName).join(', ')}</span>}
        <button className="button button-primary" disabled={sending || !body.trim() && attachments.length === 0} onClick={() => void submit()} type="button">
          {sending ? 'Sending…' : 'Send'}
        </button>
      </div>
    </div>
  );
}

function ReportButton({ conversationId }: { conversationId: string }) {
  const [open, setOpen] = useState(false);
  return (
    <>
      <button className="button button-outline" onClick={() => setOpen(true)} type="button">Report</button>
      {open && <ReportModal conversationId={conversationId} onClose={() => setOpen(false)} />}
    </>
  );
}

function ReportModal({ conversationId, onClose }: { conversationId: string; onClose: () => void }) {
  const [reason, setReason] = useState('Harassment');
  const [details, setDetails] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function submit() {
    setSaving(true);
    setError(null);
    try { await reportConversation(conversationId, { reason, details: details.trim() || undefined }); onClose(); }
    catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  return (
    <div className="community-modal-backdrop" role="dialog" aria-modal="true" aria-label="Report conversation" onMouseDown={(e) => { if (e.target === e.currentTarget) onClose(); }}>
      <div className="community-modal">
        <h2>Report conversation</h2>
        <div className="community-report-form">
          <select aria-label="Reason" value={reason} onChange={(e) => setReason(e.target.value)}>
            {['Spam', 'Harassment', 'InappropriateContent', 'SharingPrivateInfo', 'Other'].map((value) => <option key={value} value={value}>{value}</option>)}
          </select>
          <textarea aria-label="Details" placeholder="Additional details (optional)" value={details} onChange={(e) => setDetails(e.target.value)} maxLength={2000} />
          {error && <p className="catalog-error" role="alert">{error}</p>}
          <div className="community-actions">
            <button className="button button-primary" disabled={saving} onClick={() => void submit()} type="button">{saving ? 'Sending…' : 'Submit report'}</button>
            <button className="button button-outline" disabled={saving} onClick={onClose} type="button">Cancel</button>
          </div>
        </div>
      </div>
    </div>
  );
}

function NewConversationModal({ onClose, onCreated }: { onClose: () => void; onCreated: (conversation: ConversationDetail) => void }) {
  const [recipient, setRecipient] = useState('');
  const [subject, setSubject] = useState('');
  const [kind, setKind] = useState<'Direct' | 'Support'>('Direct');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function submit() {
    setSaving(true);
    setError(null);
    try {
      const conversation = await createConversation({ recipientUserId: recipient.trim(), subject: subject.trim() || null, kind });
      onCreated(conversation);
    } catch (e) { setError(messageFor(e)); }
    finally { setSaving(false); }
  }

  return (
    <div className="community-modal-backdrop" role="dialog" aria-modal="true" aria-label="New message" onMouseDown={(e) => { if (e.target === e.currentTarget) onClose(); }}>
      <div className="community-modal">
        <h2>New message</h2>
        <div className="community-form">
          <input aria-label="Recipient user ID" placeholder="Recipient user ID (guid)" value={recipient} onChange={(e) => setRecipient(e.target.value)} />
          <select aria-label="Kind" value={kind} onChange={(e) => setKind(e.target.value as 'Direct' | 'Support')}>
            <option value="Direct">Direct message</option>
            <option value="Support">Support conversation</option>
          </select>
          <input aria-label="Subject" placeholder="Subject (optional)" value={subject} onChange={(e) => setSubject(e.target.value)} />
          {error && <p className="catalog-error" role="alert">{error}</p>}
          <div className="community-actions">
            <button className="button button-primary" disabled={saving || recipient.trim().length === 0} onClick={() => void submit()} type="button">{saving ? 'Starting…' : 'Start conversation'}</button>
            <button className="button button-outline" disabled={saving} onClick={onClose} type="button">Cancel</button>
          </div>
        </div>
      </div>
    </div>
  );
}

function readAsDataUrl(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(String(reader.result));
    reader.onerror = () => reject(new Error('The file could not be read.'));
    reader.readAsDataURL(file);
  });
}

function formatTime(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The request could not be completed.';
}