import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowLeft, Heart } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { CourseCard } from './CourseCard';
import type { CourseSummary } from './types';

interface WishlistItem {
  courseId: string;
  savedAtUtc: string;
  course: CourseSummary;
}

export function WishlistPage() {
  const [load, setLoad] = useState<{ items?: WishlistItem[]; error?: string } | null>(null);
  const [refresh, setRefresh] = useState(0);
  const [removingId, setRemovingId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    apiRequest<WishlistItem[]>('/wishlist/mine')
      .then((items) => { if (active) setLoad({ items }); })
      .catch((requestError: unknown) => { if (active) setLoad({ error: messageFor(requestError) }); });
    return () => { active = false; };
  }, [refresh]);

  async function remove(courseId: string) {
    setRemovingId(courseId);
    setActionError(null);
    try {
      await apiRequest(`/wishlist/courses/${encodeURIComponent(courseId)}`, { method: 'DELETE' });
      setRefresh((value) => value + 1);
    } catch (requestError) {
      setActionError(messageFor(requestError));
    } finally {
      setRemovingId(null);
    }
  }

  return (
    <section className="dashboard-page wishlist-page">
      <Link className="back-link" to="/student"><ArrowLeft size={16} aria-hidden="true" /> My learning</Link>
      <div className="eyebrow">Your saved courses</div><h1>Wishlist</h1>
      <p>Keep courses you’re interested in close at hand.</p>
      {actionError && <p className="catalog-error" role="alert">{actionError}</p>}
      {load === null ? <div className="catalog-loading" role="status">Loading your wishlist…</div> : load.error ? <div className="catalog-error catalog-error-panel" role="alert">{load.error}<button className="text-link" onClick={() => setRefresh((value) => value + 1)} type="button">Try again</button></div> : load.items?.length === 0 ? <div className="empty-panel"><span className="empty-icon" aria-hidden="true"><Heart size={28} /></span><h2>Your wishlist is empty</h2><p>Save a course from its details page to find it here later.</p><Link className="button button-primary" to="/courses">Explore courses</Link></div> : <div className="course-grid wishlist-course-grid">{load.items?.map((item) => <div className="wishlist-course-item" key={item.courseId}><CourseCard course={item.course} /><div className="wishlist-course-footer"><span>Saved {new Intl.DateTimeFormat(undefined, { dateStyle: 'medium' }).format(new Date(item.savedAtUtc))}</span><button className="filter-clear" disabled={removingId === item.courseId} onClick={() => void remove(item.courseId)} type="button">{removingId === item.courseId ? 'Removing…' : 'Remove'}</button></div></div>)}</div>}
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Your wishlist could not be loaded.';
}
