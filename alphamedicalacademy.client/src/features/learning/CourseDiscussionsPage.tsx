import { useEffect, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';

interface DiscussionPost {
  id: string;
  title: string;
  body: string;
  authorName: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  isPinned: boolean;
  isLocked: boolean;
  replyCount: number;
  canEdit: boolean;
  canModerate: boolean;
}

interface DiscussionReply {
  id: string;
  body: string;
  authorName: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  canEdit: boolean;
  canModerate: boolean;
}

interface DiscussionPage {
  items: DiscussionPost[];
  page: number;
  pageSize: number;
  totalCount: number;
}

interface DiscussionThread {
  post: DiscussionPost;
  replies: DiscussionReply[];
  hasMoreReplies: boolean;
}

export function CourseDiscussionsPage() {
  const { courseId = '' } = useParams();
  const [page, setPage] = useState(1);
  const [listState, setListState] = useState<{ courseId: string; page: number; data: DiscussionPage } | null>(null);
  const [selectedPostId, setSelectedPostId] = useState<string | null>(null);
  const [threadState, setThreadState] = useState<{ courseId: string; postId: string; thread: DiscussionThread } | null>(null);
  const list = listState?.courseId === courseId && listState.page === page ? listState.data : null;
  const thread = threadState?.courseId === courseId && threadState.postId === selectedPostId ? threadState.thread : null;
  const [refresh, setRefresh] = useState(0);
  const [title, setTitle] = useState('');
  const [body, setBody] = useState('');
  const [replyBody, setReplyBody] = useState('');
  const [editingPost, setEditingPost] = useState(false);
  const [editingReplyId, setEditingReplyId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    let active = true;
    apiRequest<DiscussionPage>(`/courses/${courseId}/discussions?page=${page}&pageSize=20`)
      .then((result) => { if (active) { setListState({ courseId, page, data: result }); setError(null); } })
      .catch((requestError: unknown) => { if (active) setError(messageFor(requestError)); });
    return () => { active = false; };
  }, [courseId, page, refresh]);

  useEffect(() => {
    if (!selectedPostId) return;
    let active = true;
    apiRequest<DiscussionThread>(`/courses/${courseId}/discussions/${selectedPostId}`)
      .then((result) => { if (active) { setThreadState({ courseId, postId: selectedPostId, thread: result }); setError(null); } })
      .catch((requestError: unknown) => { if (active) setError(messageFor(requestError)); });
    return () => { active = false; };
  }, [courseId, selectedPostId, refresh]);

  async function submitPost(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      const created = await apiRequest<DiscussionPost>(`/courses/${courseId}/discussions`, {
        method: 'POST', body: JSON.stringify({ title, body })
      });
      setTitle('');
      setBody('');
      setPage(1);
      setSelectedPostId(created.id);
      setRefresh((version) => version + 1);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setIsSubmitting(false);
    }
  }

  async function submitReply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selectedPostId) return;
    await performAction(async () => {
      await apiRequest<DiscussionReply>(`/courses/${courseId}/discussions/${selectedPostId}/replies`, {
        method: 'POST', body: JSON.stringify({ body: replyBody })
      });
      setReplyBody('');
    });
  }

  async function savePost(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!thread) return;
    await performAction(async () => {
      await apiRequest<DiscussionPost>(`/courses/${courseId}/discussions/${thread.post.id}`, {
        method: 'PUT', body: JSON.stringify({ title, body })
      });
      setEditingPost(false);
      setRefresh((version) => version + 1);
    });
  }

  async function saveReply(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!thread || !editingReplyId) return;
    await performAction(async () => {
      await apiRequest<DiscussionReply>(`/courses/${courseId}/discussions/${thread.post.id}/replies/${editingReplyId}`, {
        method: 'PUT', body: JSON.stringify({ body: replyBody })
      });
      setEditingReplyId(null);
      setReplyBody('');
      setRefresh((version) => version + 1);
    });
  }

  async function deletePost() {
    if (!thread || !window.confirm('Delete this discussion and all its replies?')) return;
    await performAction(async () => {
      await apiRequest<void>(`/courses/${courseId}/discussions/${thread.post.id}`, { method: 'DELETE' });
      setSelectedPostId(null);
      setRefresh((version) => version + 1);
    });
  }

  async function deleteReply(replyId: string) {
    if (!thread || !window.confirm('Delete this reply?')) return;
    await performAction(async () => {
      await apiRequest<void>(`/courses/${courseId}/discussions/${thread.post.id}/replies/${replyId}`, { method: 'DELETE' });
      setRefresh((version) => version + 1);
    });
  }

  async function toggleModeration() {
    if (!thread) return;
    await performAction(async () => {
      await apiRequest<DiscussionPost>(`/courses/${courseId}/discussions/${thread.post.id}/moderation`, {
        method: 'PUT', body: JSON.stringify({ isLocked: !thread.post.isLocked, isPinned: thread.post.isPinned })
      });
      setRefresh((version) => version + 1);
    });
  }

  async function togglePin() {
    if (!thread) return;
    await performAction(async () => {
      await apiRequest<DiscussionPost>(`/courses/${courseId}/discussions/${thread.post.id}/moderation`, {
        method: 'PUT', body: JSON.stringify({ isLocked: thread.post.isLocked, isPinned: !thread.post.isPinned })
      });
      setRefresh((version) => version + 1);
    });
  }

  async function performAction(action: () => Promise<void>) {
    setError(null);
    setIsSubmitting(true);
    try {
      await action();
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setIsSubmitting(false);
    }
  }

  function startPostEdit() {
    if (!thread) return;
    setTitle(thread.post.title);
    setBody(thread.post.body);
    setEditingPost(true);
  }

  function startReplyEdit(reply: DiscussionReply) {
    setEditingReplyId(reply.id);
    setReplyBody(reply.body);
  }

  return (
    <section className="learning-page discussion-page">
      <Link className="back-link" to={`/student/courses/${courseId}`}><ArrowLeft size={16} aria-hidden="true" /> Back to course</Link>
      <header className="learning-header"><div className="eyebrow">Course community</div><h1>Course discussions</h1><p>Ask questions, share explanations, and learn together. Keep posts respectful and relevant to the course.</p></header>
      {error && <div className="catalog-error catalog-error-panel" role="alert">{error}</div>}
      <form className="discussion-compose" onSubmit={submitPost}>
        <h2>Start a discussion</h2>
        <label className="form-field"><span>Question or topic</span><input maxLength={180} minLength={5} onChange={(event) => setTitle(event.target.value)} required value={title} /></label>
        <label className="form-field"><span>Details</span><textarea maxLength={10000} minLength={10} onChange={(event) => setBody(event.target.value)} required rows={4} value={body} /></label>
        <button className="button button-primary" disabled={isSubmitting} type="submit">Post discussion</button>
      </form>
      {!list ? <div className="catalog-loading" role="status">Loading discussions…</div> : (
        <div className="discussion-layout">
          <section className="discussion-list" aria-label="Course discussion topics">
            <h2>Topics <span>{list.totalCount}</span></h2>
            {list.items.length === 0 ? <p className="catalog-muted">No discussions yet. Start the first one.</p> : list.items.map((post) => (
              <button className={`discussion-topic${selectedPostId === post.id ? ' is-selected' : ''}`} key={post.id} onClick={() => { setSelectedPostId(post.id); setEditingPost(false); setEditingReplyId(null); }} type="button">
                <span className="discussion-topic-title">{post.isPinned && <span className="discussion-badge">Pinned</span>}{post.isLocked && <span className="discussion-badge is-locked">Locked</span>}{post.title}</span>
                <span className="discussion-topic-meta">{post.authorName} · {post.replyCount} {post.replyCount === 1 ? 'reply' : 'replies'} · {formatDate(post.updatedAtUtc)}</span>
              </button>
            ))}
            {list.totalCount > list.pageSize && <div className="discussion-pagination"><button className="button button-outline" disabled={page <= 1} onClick={() => setPage((value) => value - 1)} type="button">Previous</button><span>Page {page} of {Math.ceil(list.totalCount / list.pageSize)}</span><button className="button button-outline" disabled={page * list.pageSize >= list.totalCount} onClick={() => setPage((value) => value + 1)} type="button">Next</button></div>}
          </section>
          <section className="discussion-thread" aria-label="Selected discussion">
            {!selectedPostId ? <div className="catalog-empty"><h3>Select a topic</h3><p>Choose a discussion to read and reply.</p></div> : !thread ? <div className="catalog-loading" role="status">Loading discussion…</div> : <>
              {editingPost ? <form className="discussion-edit-form" onSubmit={savePost}><label className="form-field"><span>Topic</span><input maxLength={180} minLength={5} onChange={(event) => setTitle(event.target.value)} required value={title} /></label><label className="form-field"><span>Details</span><textarea maxLength={10000} minLength={10} onChange={(event) => setBody(event.target.value)} required rows={5} value={body} /></label><button className="button button-primary" disabled={isSubmitting} type="submit">Save changes</button><button className="text-link" onClick={() => setEditingPost(false)} type="button">Cancel</button></form> : <article className="discussion-message"><div className="discussion-message-heading"><h2>{thread.post.title}</h2><span>{thread.post.authorName} · {formatDate(thread.post.createdAtUtc)}</span></div><p>{thread.post.body}</p><div className="discussion-actions">
                {thread.post.canEdit && !thread.post.isLocked && <button className="text-link" onClick={startPostEdit} type="button">Edit</button>}
                {thread.post.canEdit && !thread.post.isLocked && <button className="text-link" onClick={() => void deletePost()} type="button">Delete</button>}
                {thread.post.canModerate && <button className="text-link" disabled={isSubmitting} onClick={() => void toggleModeration()} type="button">{thread.post.isLocked ? 'Unlock discussion' : 'Lock discussion'}</button>}
                {thread.post.canModerate && <button className="text-link" disabled={isSubmitting} onClick={() => void togglePin()} type="button">{thread.post.isPinned ? 'Unpin discussion' : 'Pin discussion'}</button>}
                {thread.post.isPinned && <span className="discussion-badge">Pinned</span>}
              </div></article>}
              {thread.hasMoreReplies && <p className="analytics-caption">Showing the first 200 replies. Older replies are not displayed.</p>}
              <div className="discussion-replies"><h3>Replies <span>{thread.post.replyCount}</span></h3>
                {thread.replies.map((reply) => <article className="discussion-reply" key={reply.id}>
                  {editingReplyId === reply.id ? <form onSubmit={saveReply}><label className="form-field"><span>Edit reply</span><textarea maxLength={10000} minLength={2} onChange={(event) => setReplyBody(event.target.value)} required rows={3} value={replyBody} /></label><button className="button button-primary" disabled={isSubmitting} type="submit">Save reply</button><button className="text-link" onClick={() => setEditingReplyId(null)} type="button">Cancel</button></form> : <><div className="discussion-message-heading"><strong>{reply.authorName}</strong><span>{formatDate(reply.createdAtUtc)}{reply.updatedAtUtc !== reply.createdAtUtc ? ' · edited' : ''}</span></div><p>{reply.body}</p>{reply.canEdit && !thread.post.isLocked && <div className="discussion-actions"><button className="text-link" onClick={() => startReplyEdit(reply)} type="button">Edit</button><button className="text-link" onClick={() => void deleteReply(reply.id)} type="button">Delete</button></div>}</>}
                </article>)}
              </div>
              {!thread.post.isLocked ? <form className="discussion-reply-form" onSubmit={submitReply}><label className="form-field"><span>Add a reply</span><textarea maxLength={10000} minLength={2} onChange={(event) => setReplyBody(event.target.value)} required rows={3} value={replyBody} /></label><button className="button button-primary" disabled={isSubmitting} type="submit">Post reply</button></form> : <p className="catalog-muted">This discussion is locked.</p>}
            </>}
          </section>
        </div>
      )}
    </section>
  );
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The discussion request failed.';
}
