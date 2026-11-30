import { useEffect, useState } from 'react';
import { ApiError } from '../../services/api';
import { apiRequest } from '../../services/api';
import type { PagedResult } from '../catalog/types';

interface ReviewCourse {
  id: string;
  title: string;
  slug: string;
  status: string;
  department: string;
  category: string;
  updatedAtUtc: string;
}

export function AcademicReviewPage() {
  const [pendingLoad, setPendingLoad] = useState<{ items?: ReviewCourse[]; error?: string } | null>(null);
  const [approvedLoad, setApprovedLoad] = useState<{ items?: ReviewCourse[]; error?: string } | null>(null);
  const [refresh, setRefresh] = useState(0);
  const [activeAction, setActiveAction] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<PagedResult<ReviewCourse>>('/admin/catalog/courses?status=PendingReview&page=1&pageSize=100'),
      apiRequest<PagedResult<ReviewCourse>>('/admin/catalog/courses?status=Approved&page=1&pageSize=100')
    ]).then(([pending, approved]) => {
      if (!active) return;
      setPendingLoad({ items: pending.items });
      setApprovedLoad({ items: approved.items });
    }).catch((error: unknown) => {
      if (!active) return;
      const message = messageFor(error);
      setPendingLoad({ error: message });
      setApprovedLoad({ error: message });
    });
    return () => { active = false; };
  }, [refresh]);

  async function review(courseId: string, approved: boolean) {
    setActiveAction(courseId);
    setActionError(null);
    try {
      await apiRequest<unknown>(`/admin/catalog/courses/${courseId}/review`, {
        method: 'POST',
        body: JSON.stringify({ approved })
      });
      setRefresh((count) => count + 1);
    } catch (error: unknown) {
      setActionError(messageFor(error));
    } finally {
      setActiveAction(null);
    }
  }

  async function publish(courseId: string) {
    setActiveAction(courseId);
    setActionError(null);
    try {
      await apiRequest<unknown>(`/admin/catalog/courses/${courseId}/publish`, { method: 'POST' });
      setRefresh((count) => count + 1);
    } catch (error: unknown) {
      setActionError(messageFor(error));
    } finally {
      setActiveAction(null);
    }
  }

  return (
    <section className="instructor-courses-page review-page">
      <div className="eyebrow">Academic operations</div>
      <h1>Course review</h1>
      <p className="content-manager-intro">Review submitted courses before publication. Approved courses remain private until an academic reviewer publishes them.</p>
      {actionError && <p className="catalog-error" role="alert">{actionError}</p>}
      <ReviewList title="Awaiting review" load={pendingLoad} activeAction={activeAction} onAction={(courseId) => review(courseId, true)} onReject={(courseId) => review(courseId, false)} />
      <ReviewList title="Approved and ready to publish" load={approvedLoad} activeAction={activeAction} onAction={publish} />
    </section>
  );
}

function ReviewList({ title, load, activeAction, onAction, onReject }: {
  title: string;
  load: { items?: ReviewCourse[]; error?: string } | null;
  activeAction: string | null;
  onAction: (courseId: string) => void;
  onReject?: (courseId: string) => void;
}) {
  return (
    <section className="instructor-course-list" aria-label={title}>
      <h2>{title} {load?.items && <span>{load.items.length}</span>}</h2>
      {load === null ? <p className="catalog-muted" role="status">Loading courses…</p> : load.error ? <p className="catalog-error" role="alert">{load.error}</p> : load.items?.length ? load.items.map((course) => (
        <article className="instructor-course-row" key={course.id}>
          <div><h3>{course.title}</h3><p>{course.department} · {course.category}</p><span className={`course-status course-status-${course.status.toLowerCase()}`}>{course.status}</span></div>
          <div className="instructor-course-actions">
            {onReject && <button className="button button-outline" disabled={activeAction === course.id} onClick={() => onReject(course.id)} type="button">Request revisions</button>}
            <button className="button button-primary" disabled={activeAction === course.id} onClick={() => onAction(course.id)} type="button">{activeAction === course.id ? 'Saving…' : onReject ? 'Approve' : 'Publish'}</button>
          </div>
        </article>
      )) : <p className="catalog-muted">There are no courses in this queue.</p>}
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The academic review request failed.';
}
