import { useCallback, useEffect, useState } from 'react';
import { GraduationCap } from 'lucide-react';
import './instructor.css';
import {
  getInstructorDiscussions,
  getInstructorDiscussion,
  replyToDiscussion,
  pinDiscussion,
  resolveDiscussion,
  deleteDiscussion,
} from './instructorApi';
import type { InstructorDiscussionPost, InstructorDiscussionDetail } from './instructorApi';

type Tab = 'list' | 'detail';

export function InstructorDiscussionPage() {
  const [tab, setTab] = useState<Tab>('list');
  const [courses, setCourses] = useState<Array<{ id: string; title: string }>>([]);
  const [selectedCourse, setSelectedCourse] = useState<string>('');
  const [posts, setPosts] = useState<InstructorDiscussionPost[]>([]);
  const [selectedPost, setSelectedPost] = useState<InstructorDiscussionDetail | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [replyContent, setReplyContent] = useState<string>('');

  const [filter, setFilter] = useState({
    search: '', sectionId: '', lessonId: '', isPinned: '', isResolved: '', sort: 'recent', page: 1, pageSize: 20
  });
  const [totalCount, setTotalCount] = useState(0);

  const loadCourses = useCallback(async () => {
    try {
      const data = await fetch('/api/v1/instructor/courses').then(r => r.json());
      setCourses(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    }
  }, []);

  const loadPosts = useCallback(async () => {
    if (!selectedCourse) return;
    setLoading(true);
    setError(null);
    try {
      const result = await getInstructorDiscussions(selectedCourse, filter);
      setPosts(result.items);
      setTotalCount(result.totalCount);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load discussions');
    } finally {
      setLoading(false);
    }
  }, [selectedCourse, filter]);

  const loadPostDetail = async (postId: string) => {
    setLoading(true);
    setError(null);
    try {
      const post = await getInstructorDiscussion(selectedCourse, postId);
      setSelectedPost(post);
      setTab('detail');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load discussion');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void loadCourses(); }, [loadCourses]);
  useEffect(() => { void loadPosts(); }, [loadPosts]);

  const handleReply = async (postId: string) => {
    if (!replyContent.trim()) return;
    setError(null);
    setSuccess(null);
    try {
      await replyToDiscussion(selectedCourse, postId, replyContent);
      setSuccess('Reply posted');
      setReplyContent('');
      await loadPostDetail(postId);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to post reply');
    }
  };

  const handlePin = async (postId: string, pinned: boolean) => {
    try {
      await pinDiscussion(selectedCourse, postId, pinned);
      setSuccess(pinned ? 'Discussion pinned' : 'Discussion unpinned');
      if (selectedPost) await loadPostDetail(selectedPost.id);
      await loadPosts();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update pin');
    }
  };

  const handleResolve = async (postId: string, resolved: boolean) => {
    try {
      await resolveDiscussion(selectedCourse, postId, resolved);
      setSuccess(resolved ? 'Discussion marked as resolved' : 'Discussion marked as unresolved');
      if (selectedPost) await loadPostDetail(selectedPost.id);
      await loadPosts();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update resolution');
    }
  };

  const handleDelete = async (postId: string) => {
    if (!window.confirm('Delete this discussion and all replies?')) return;
    try {
      await deleteDiscussion(selectedCourse, postId);
      setSuccess('Discussion deleted');
      if (selectedPost?.id === postId) setSelectedPost(null);
      await loadPosts();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to delete discussion');
    }
  };

  const formatDate = (dateStr: string) => new Date(dateStr).toLocaleDateString();
  const formatDateTime = (dateStr: string) => new Date(dateStr).toLocaleString();

  const sortOptions = [
    { value: 'recent', label: 'Most Recent' },
    { value: 'title', label: 'Title' },
    { value: 'oldest', label: 'Oldest' },
    { value: 'most_replies', label: 'Most Replies' },
    { value: 'latest_reply', label: 'Latest Reply' },
  ];

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Discussions</h1>
      <p className="admin-lead">Manage student discussions for your courses. Pin important posts, resolve questions, and reply as an instructor.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="instructor-toolbar">
        <label className="field">Course
          <select value={selectedCourse} onChange={e => { setSelectedCourse(e.target.value); setPosts([]); setSelectedPost(null); }}>
            <option value="">Select a course</option>
            {courses.map(c => <option key={c.id} value={c.id}>{c.title}</option>)}
          </select>
        </label>
        <label className="field">Search
          <input value={filter.search} onChange={e => setFilter({ ...filter, search: e.target.value, page: 1 })} placeholder="Search posts" />
        </label>
        <label className="field">Sort
          <select value={filter.sort} onChange={e => setFilter({ ...filter, sort: e.target.value })}>
            {sortOptions.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
          </select>
        </label>
        <label className="field">Pinned
          <select value={filter.isPinned} onChange={e => setFilter({ ...filter, isPinned: e.target.value, page: 1 })}>
            <option value="">All</option>
            <option value="true">Pinned</option>
            <option value="false">Not Pinned</option>
          </select>
        </label>
        <label className="field">Resolved
          <select value={filter.isResolved} onChange={e => setFilter({ ...filter, isResolved: e.target.value, page: 1 })}>
            <option value="">All</option>
            <option value="true">Resolved</option>
            <option value="false">Unresolved</option>
          </select>
        </label>
      </div>

      {loading && <div className="financial-empty">Loading…</div>}
      {!loading && !selectedCourse && <div className="financial-empty">Select a course to manage discussions.</div>}

      {tab === 'list' && (
        <>
          {!loading && posts.length === 0 && <div className="financial-empty">No discussion posts yet.</div>}

          {posts.length > 0 && (
            <table className="instructor-table">
              <thead><tr><th>Title</th><th>Author</th><th>Replies</th><th>Status</th><th>Created</th><th>Last Activity</th><th /></tr></thead>
              <tbody>
                {posts.map(post => (
                  <tr key={post.id}>
                    <td><strong>{post.title}</strong></td>
                    <td>{post.studentName}<br /><small>{post.studentEmail}</small></td>
                    <td>{post.replyCount}</td>
                    <td>
                      <div style={{ display: 'flex', gap: '0.25rem', alignItems: 'center' }}>
                        {post.isPinned && <span className="instructor-table status-badge status-active">Pinned</span>}
                        {post.isResolved && <span className="instructor-table status-badge status-processed">Resolved</span>}
                        {!post.isPinned && !post.isResolved && <span className="instructor-table status-badge status-pending">Open</span>}
                      </div>
                    </td>
                    <td>{formatDate(post.createdAtUtc)}</td>
                    <td>{post.lastReplyAtUtc ? formatDateTime(post.lastReplyAtUtc) : '—'}</td>
                    <td>
                      <button className="button button-primary" type="button" onClick={() => void loadPostDetail(post.id)}>View</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          <div className="instructor-toolbar">
            <span>Total: {totalCount}</span>
            <button className="button button-outline" type="button" disabled={filter.page <= 1} onClick={() => setFilter(p => ({ ...p, page: p.page - 1 }))}>Previous</button>
            <button className="button button-outline" type="button" disabled={filter.page * filter.pageSize >= totalCount} onClick={() => setFilter(p => ({ ...p, page: p.page + 1 }))}>Next</button>
          </div>
        </>
      )}

      {tab === 'detail' && selectedPost && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" onClick={() => { setTab('list'); setSelectedPost(null); }}>Back to List</button>
            <div style={{ display: 'flex', gap: '0.5rem', marginLeft: 'auto' }}>
              <button className="button button-primary" type="button" onClick={() => handlePin(selectedPost.id, !selectedPost.isPinned)}>
                {selectedPost.isPinned ? 'Unpin' : 'Pin'}
              </button>
              <button className="button button-primary" type="button" onClick={() => handleResolve(selectedPost.id, !selectedPost.isResolved)}>
                {selectedPost.isResolved ? 'Unresolve' : 'Resolve'}
              </button>
              <button className="button button-quiet" type="button" onClick={() => handleDelete(selectedPost.id)}>Delete</button>
            </div>
          </div>

          <div className="instructor-card" style={{ marginBottom: '1.5rem' }}>
            <h2>{selectedPost.title}</h2>
            <p style={{ color: '#64748b', marginBottom: '1rem' }}>
              Posted by <strong>{selectedPost.studentName}</strong> ({selectedPost.studentEmail})
              on {formatDateTime(selectedPost.createdAtUtc)}
            </p>
            <p>{selectedPost.content}</p>
            <div style={{ display: 'flex', gap: '1rem', marginTop: '1rem', flexWrap: 'wrap' }}>
              {selectedPost.isPinned && <span className="instructor-table status-badge status-active">Pinned</span>}
              {selectedPost.isResolved && <span className="instructor-table status-badge status-processed">Resolved</span>}
              {!selectedPost.isPinned && !selectedPost.isResolved && <span className="instructor-table status-badge status-pending">Open</span>}
              <span>Replies: {selectedPost.replies.length}</span>
            </div>
          </div>

          <section style={{ marginTop: '2rem' }}>
            <h3>Replies ({selectedPost.replies.length})</h3>
            {selectedPost.replies.length === 0 ? <div className="financial-empty">No replies yet.</div> : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
                {selectedPost.replies.map(reply => (
                  <div key={reply.id} className="instructor-card" style={{ borderLeft: reply.isInstructorReply ? '4px solid var(--accent, #2563eb)' : '4px solid var(--border, #e2e8f0)' }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '0.5rem' }}>
                      <strong>{reply.isInstructorReply ? <><GraduationCap size={15} aria-hidden="true" /> {reply.studentName} (Instructor)</> : reply.studentName}</strong>
                      <small>{formatDateTime(reply.createdAtUtc)}</small>
                    </div>
                    <p>{reply.content}</p>
                    {reply.updatedAtUtc !== reply.createdAtUtc && <small>Edited at {formatDateTime(reply.updatedAtUtc)}</small>}
                  </div>
                ))}
              </div>
            )}
          </section>

          <section style={{ marginTop: '2rem' }}>
            <h3>Post a Reply</h3>
            <form onSubmit={e => { e.preventDefault(); void handleReply(selectedPost.id); }}>
              <textarea
                value={replyContent}
                onChange={e => setReplyContent(e.target.value)}
                rows={4}
                style={{ width: '100%', padding: '0.75rem', border: '1px solid var(--border, #e2e8f0)', borderRadius: '0.5rem', fontFamily: 'inherit', resize: 'vertical' }}
                placeholder="Write your reply as an instructor..."
              />
              <div className="instructor-actions" style={{ marginTop: '1rem' }}>
                <button className="button button-primary" type="submit" disabled={!replyContent.trim()}>Post Reply</button>
              </div>
            </form>
          </section>
        </>
      )}
    </main>
  );
}