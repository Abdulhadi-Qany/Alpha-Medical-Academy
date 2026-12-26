import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowDown, ArrowLeft, ArrowUp } from 'lucide-react';
import { ApiError } from '../../services/api';
import { useAuth } from '../auth/authContext';
import {
  CATEGORY_LABELS,
  REPORT_REASON_LABELS,
  addReply,
  deleteDiscussion,
  deleteReply,
  getDiscussion,
  lockDiscussion,
  markAnswer,
  pinDiscussion,
  reportDiscussion,
  reportReply,
  updateDiscussion,
  updateReply,
  voteDiscussion,
  voteReply,
} from './communityApi';
import type {
  AttachmentView,
  DiscussionDetail,
  ReplyView,
  ReportReason,
} from './communityApi';

export function DiscussionDetailPage() {
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const { user } = useAuth();
  const [detail, setDetail] = useState<DiscussionDetail | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [refresh, setRefresh] = useState(0);
  const [replyBody, setReplyBody] = useState('');
  const [replyParent, setReplyParent] = useState<string | null>(null);
  const [posting, setPosting] = useState(false);
  const [showReport, setShowReport] = useState(false);
  const [editing, setEditing] = useState(false);

  const load = useCallback(() => {
    setError(null);
    getDiscussion(id)
      .then(setDetail)
      .catch((loadError: unknown) => setError(messageFor(loadError)));
  }, [id]);

  useEffect(() => { load(); }, [load, refresh]);

  const canAnswer = !!detail && !!user && (detail.canModerate || detail.authorUserId === user.id);

  async function submitReply() {
    if (!replyBody.trim()) return;
    setPosting(true);
    setError(null);
    try {
      await addReply(id, { body: replyBody.trim(), parentReplyId: replyParent });
      setReplyBody('');
      setReplyParent(null);
      setRefresh((value) => value + 1);
    } catch (replyError) {
      setError(messageFor(replyError));
    } finally {
      setPosting(false);
    }
  }

  async function onVote(value: number) {
    try { await voteDiscussion(id, value); setRefresh((v) => v + 1); } catch (voteError) { setError(messageFor(voteError)); }
  }

  async function togglePin() {
    if (!detail) return;
    try { await pinDiscussion(id, !detail.isPinned); setRefresh((v) => v + 1); } catch (e) { setError(messageFor(e)); }
  }

  async function toggleLock() {
    if (!detail) return;
    try { await lockDiscussion(id, !detail.isLocked); setRefresh((v) => v + 1); } catch (e) { setError(messageFor(e)); }
  }

  async function clearAnswer() {
    try { await markAnswer(id, null); setRefresh((v) => v + 1); } catch (e) { setError(messageFor(e)); }
  }

  async function remove() {
    try { await deleteDiscussion(id); navigate('/community'); } catch (e) { setError(messageFor(e)); }
  }

  if (error && !detail) {
    return (
      <section className="dashboard-page community-page">
        <Link className="back-link" to="/community"><ArrowLeft size={16} aria-hidden="true" /> Community</Link>
        <div className="catalog-error catalog-error-panel" role="alert">{error}</div>
      </section>
    );
  }

  if (!detail) {
    return <section className="dashboard-page community-page"><div className="catalog-loading" role="status">Loading discussion…</div></section>;
  }

  return (
    <section className="dashboard-page community-detail">
      <Link className="back-link" to="/community"><ArrowLeft size={16} aria-hidden="true" /> Community</Link>
      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="community-detail-head">
        <div className="community-card-head">
          {detail.isPinned && <span className="community-badge">Pinned</span>}
          <span className="community-badge">{CATEGORY_LABELS[detail.category]}</span>
          {detail.isAnswered && <span className="community-badge is-answered">Answered</span>}
          {detail.isLocked && <span className="community-badge is-locked">Locked</span>}
        </div>
        <h1 className="community-detail-title">{detail.title}</h1>
        <div className="community-card-meta">
          <span>{detail.authorName}</span>
          {detail.courseTitle && <span>{detail.courseTitle}</span>}
          <span>{formatDate(detail.createdAtUtc)}</span>
          <span>{detail.viewCount} views</span>
        </div>
      </div>

      <div className="community-detail-body">{detail.body}</div>

      {detail.tags && <div className="community-tag-row">{detail.tags.split(',').map((t) => <span className="community-tag" key={t}>#{t}</span>)}</div>}

      {detail.attachments.length > 0 && <Attachments attachments={detail.attachments} />}

      <div className="community-actions">
        <VoteControl score={detail.score} viewerVote={detail.viewerVote} onVote={(v) => void onVote(v)} disabled={detail.authorUserId === user?.id} />
        {detail.canEdit && <button className="button button-outline" onClick={() => setEditing((v) => !v)} type="button">Edit</button>}
        {detail.canEdit && <button className="button button-outline" onClick={() => void remove()} type="button">Delete</button>}
        {detail.canModerate && <button className="button button-outline" onClick={() => void togglePin()} type="button">{detail.isPinned ? 'Unpin' : 'Pin'}</button>}
        {detail.canModerate && <button className="button button-outline" onClick={() => void toggleLock()} type="button">{detail.isLocked ? 'Unlock' : 'Lock'}</button>}
        {canAnswer && detail.isAnswered && <button className="button button-outline" onClick={() => void clearAnswer()} type="button">Clear answer</button>}
        <button className="button button-outline" onClick={() => setShowReport(true)} type="button">Report</button>
      </div>

      {editing && (
        <EditDiscussionForm
          detail={detail}
          onCancel={() => setEditing(false)}
          onSaved={() => { setEditing(false); setRefresh((v) => v + 1); }}
        />
      )}

      <h2>Replies ({countReplies(detail.replies)})</h2>
      {detail.replies.length === 0 ? (
        <div className="community-empty">No replies yet. Be the first to respond.</div>
      ) : (
        <div className="community-replies">
          {detail.replies.map((reply) => (
            <ReplyNode
              key={reply.id}
              discussionId={id}
              reply={reply}
              canAnswer={canAnswer}
              currentUserId={user?.id ?? ''}
              onReply={(parentId) => { setReplyParent(parentId); window.scrollTo({ top: document.body.scrollHeight, behavior: 'smooth' }); }}
              onChanged={() => setRefresh((v) => v + 1)}
            />
          ))}
        </div>
      )}

      {detail.canReply ? (
        <div className="community-reply-form">
          {replyParent && (
            <div className="community-card-meta">
              Replying to a comment
              <button className="text-link" onClick={() => setReplyParent(null)} type="button">Cancel</button>
            </div>
          )}
          <textarea
            aria-label="Write a reply"
            placeholder={replyParent ? 'Write your reply…' : 'Join the discussion…'}
            value={replyBody}
            onChange={(event) => setReplyBody(event.target.value)}
            maxLength={20000}
          />
          <div className="community-actions">
            <button className="button button-primary" disabled={posting || replyBody.trim().length < 2} onClick={() => void submitReply()} type="button">
              {posting ? 'Posting…' : 'Post reply'}
            </button>
          </div>
        </div>
      ) : (
        <div className="community-info-banner">{detail.isLocked ? 'This discussion is locked.' : 'You do not have access to reply here.'}</div>
      )}

      {showReport && (
        <ReportModal
          onClose={() => setShowReport(false)}
          onSubmit={async (reason, details) => {
            await reportDiscussion(id, reason, details);
            setShowReport(false);
          }}
        />
      )}
    </section>
  );
}

function ReplyNode({ discussionId, reply, canAnswer, currentUserId, onReply, onChanged, depth = 0 }: {
  discussionId: string;
  reply: ReplyView;
  canAnswer: boolean;
  currentUserId: string;
  onReply: (parentId: string) => void;
  onChanged: () => void;
  depth?: number;
}) {
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState(false);
  const [body, setBody] = useState(reply.body);

  async function vote(value: number) {
    try { await voteReply(discussionId, reply.id, value); onChanged(); } catch (e) { setError(messageFor(e)); }
  }

  async function removeReply() {
    try { await deleteReply(discussionId, reply.id); onChanged(); } catch (e) { setError(messageFor(e)); }
  }

  async function saveEdit() {
    try { await updateReply(discussionId, reply.id, body.trim()); setEditing(false); onChanged(); } catch (e) { setError(messageFor(e)); }
  }

  async function setAnswer() {
    try { await markAnswer(discussionId, reply.isAnswer ? null : reply.id); onChanged(); } catch (e) { setError(messageFor(e)); }
  }

  return (
    <div className={`community-reply${reply.isAnswer ? ' is-answer' : ''}${depth > 0 ? ' is-nested' : ''}`}>
      <div className="community-reply-head">
        {reply.isInstructor && <span className="community-badge">Instructor</span>}
        {reply.isAnswer && <span className="community-badge is-answered">Answer</span>}
        <span className="community-card-meta">{reply.authorName} · {formatDate(reply.createdAtUtc)}</span>
      </div>
      {editing ? (
        <div className="community-reply-form">
          <textarea aria-label="Edit reply" value={body} onChange={(e) => setBody(e.target.value)} maxLength={20000} />
          <div className="community-actions">
            <button className="button button-primary" onClick={() => void saveEdit()} type="button">Save</button>
            <button className="button button-outline" onClick={() => setEditing(false)} type="button">Cancel</button>
          </div>
        </div>
      ) : (
        <div className="community-reply-body">{reply.body}</div>
      )}

      {reply.attachments.length > 0 && <Attachments attachments={reply.attachments} />}

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="community-reply-actions">
        <VoteControl score={reply.score} viewerVote={reply.viewerVote} onVote={(v) => void vote(v)} disabled={reply.authorUserId === currentUserId} small />
        {depth < 3 && <button className="text-link" onClick={() => onReply(reply.id)} type="button">Reply</button>}
        {reply.canEdit && !editing && <button className="text-link" onClick={() => setEditing(true)} type="button">Edit</button>}
        {reply.canEdit && <button className="text-link" onClick={() => void removeReply()} type="button">Delete</button>}
        {canAnswer && <button className="text-link" onClick={() => void setAnswer()} type="button">{reply.isAnswer ? 'Unmark answer' : 'Mark as answer'}</button>}
        <ReplyReportButton discussionId={discussionId} replyId={reply.id} />
      </div>

      {reply.children.map((child) => (
        <ReplyNode key={child.id} discussionId={discussionId} reply={child} canAnswer={canAnswer} currentUserId={currentUserId} onReply={onReply} onChanged={onChanged} depth={depth + 1} />
      ))}
    </div>
  );
}

function VoteControl({ score, viewerVote, onVote, disabled, small }: {
  score: number;
  viewerVote: number | null;
  onVote: (value: number) => void;
  disabled?: boolean;
  small?: boolean;
}) {
  return (
    <span className="community-vote" style={small ? { transform: 'scale(0.9)' } : undefined}>
      <button aria-label="Upvote" className={viewerVote === 1 ? 'is-active' : ''} disabled={disabled} onClick={() => onVote(1)} type="button"><ArrowUp size={16} aria-hidden="true" /></button>
      <span>{score}</span>
      <button aria-label="Downvote" className={viewerVote === -1 ? 'is-active' : ''} disabled={disabled} onClick={() => onVote(-1)} type="button"><ArrowDown size={16} aria-hidden="true" /></button>
    </span>
  );
}

function Attachments({ attachments }: { attachments: AttachmentView[] }) {
  return (
    <div className="community-attachments">
      {attachments.map((file) => (
        <a className="community-attachment" download={file.fileName} href={file.dataUrl} key={file.id} target="_blank" rel="noreferrer">
          {file.fileName}
        </a>
      ))}
    </div>
  );
}

function ReplyReportButton({ discussionId, replyId }: { discussionId: string; replyId: string }) {
  const [open, setOpen] = useState(false);
  return (
    <>
      <button className="text-link" onClick={() => setOpen(true)} type="button">Report</button>
      {open && (
        <ReportModal
          onClose={() => setOpen(false)}
          onSubmit={async (reason, details) => { await reportReply(discussionId, replyId, reason, details); setOpen(false); }}
        />
      )}
    </>
  );
}

function EditDiscussionForm({ detail, onCancel, onSaved }: { detail: DiscussionDetail; onCancel: () => void; onSaved: () => void }) {
  const [title, setTitle] = useState(detail.title);
  const [body, setBody] = useState(detail.body);
  const [tags, setTags] = useState(detail.tags);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function save() {
    setSaving(true);
    setError(null);
    try {
      await updateDiscussion(detail.id, { title: title.trim(), body: body.trim(), tags: tags.trim() || null });
      onSaved();
    } catch (saveError) {
      setError(messageFor(saveError));
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="community-form">
      <input aria-label="Title" value={title} onChange={(e) => setTitle(e.target.value)} maxLength={180} />
      <input aria-label="Tags" value={tags} onChange={(e) => setTags(e.target.value)} />
      <textarea aria-label="Body" value={body} onChange={(e) => setBody(e.target.value)} maxLength={20000} />
      {error && <p className="catalog-error" role="alert">{error}</p>}
      <div className="community-actions">
        <button className="button button-primary" disabled={saving || title.trim().length < 5 || body.trim().length < 10} onClick={() => void save()} type="button">
          {saving ? 'Saving…' : 'Save changes'}
        </button>
        <button className="button button-outline" disabled={saving} onClick={onCancel} type="button">Cancel</button>
      </div>
    </div>
  );
}

function ReportModal({ onClose, onSubmit }: { onClose: () => void; onSubmit: (reason: ReportReason, details?: string) => Promise<void> }) {
  const [reason, setReason] = useState<ReportReason>('Spam');
  const [details, setDetails] = useState('');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function submit() {
    setSaving(true);
    setError(null);
    try {
      await onSubmit(reason, details.trim() || undefined);
    } catch (submitError) {
      setError(messageFor(submitError));
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="community-modal-backdrop" role="dialog" aria-modal="true" aria-label="Report content" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
      <div className="community-modal">
        <h2>Report content</h2>
        <div className="community-report-form">
          <select aria-label="Reason" value={reason} onChange={(e) => setReason(e.target.value as ReportReason)}>
            {(Object.keys(REPORT_REASON_LABELS) as ReportReason[]).map((value) => <option key={value} value={value}>{REPORT_REASON_LABELS[value]}</option>)}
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

function countReplies(replies: ReplyView[]): number {
  return replies.reduce((total, reply) => total + 1 + countReplies(reply.children), 0);
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The request could not be completed.';
}