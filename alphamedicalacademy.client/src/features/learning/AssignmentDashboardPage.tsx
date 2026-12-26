import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, ClipboardCheck } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';

interface AssignmentSummary {
  assignmentId: string;
  courseId: string;
  courseTitle: string;
  title: string;
  dueAtUtc: string | null;
  status: string;
  score: number | null;
  maxScore: number;
  isLate: boolean;
  deadlinePassed: boolean;
  canSubmit: boolean;
  allowLateSubmissions: boolean;
  allowResubmissions: boolean;
  lastSubmittedAtUtc: string | null;
  groupMode: 'Individual' | 'Group';
  groupId?: string;
}

type AssignmentFilter = 'all' | 'active' | 'overdue' | 'completed';

export function AssignmentDashboardPage() {
  const [assignments, setAssignments] = useState<AssignmentSummary[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [retryCount, setRetryCount] = useState(0);
  const [filter, setFilter] = useState<AssignmentFilter>('all');

  useEffect(() => {
    let active = true;
    apiRequest<AssignmentSummary[]>('/learning/assignments/mine')
      .then((items) => { if (active) setAssignments(items); })
      .catch((requestError: unknown) => {
        if (active) setError(messageFor(requestError));
      });
    return () => { active = false; };
  }, [retryCount]);

  const visibleAssignments = (assignments ?? []).filter((assignment) => {
    const completed = assignment.status === 'Graded';
    if (filter === 'completed') return completed;
    if (filter === 'overdue') return assignment.deadlinePassed && assignment.status !== 'Graded';
    if (filter === 'active') return !completed && !assignment.deadlinePassed;
    return true;
  });

  const dueCount = (assignments ?? []).filter((assignment) =>
    !assignment.deadlinePassed && assignment.status !== 'Graded').length;
  const overdueCount = (assignments ?? []).filter((assignment) =>
    assignment.deadlinePassed && assignment.status !== 'Graded').length;
  const completedCount = (assignments ?? []).filter((assignment) => assignment.status === 'Graded').length;

  return (
    <section className="dashboard-page assignment-dashboard">
      <div className="eyebrow">Student portal</div>
      <div className="assignment-dashboard-heading">
        <div>
          <h1>Assignments</h1>
          <p>Track deadlines and continue assignment work across your enrolled courses.</p>
        </div>
        <Link className="button button-quiet" to="/student">Back to dashboard</Link>
      </div>

      {assignments === null && !error && <div className="catalog-loading" role="status">Loading assignments…</div>}
      {error && <div className="catalog-error catalog-error-panel" role="alert"><strong>Your assignments couldn’t be loaded.</strong><span>{error}</span><button className="text-link" type="button" onClick={() => { setError(null); setAssignments(null); setRetryCount((count) => count + 1); }}>Try again <ArrowRight size={14} aria-hidden="true" /></button></div>}

      {assignments !== null && !error && (
        <>
          <div className="assignment-dashboard-summary" aria-label="Assignment summary">
            <div><strong>{dueCount}</strong><span>Upcoming or active</span></div>
            <div><strong>{overdueCount}</strong><span>Past deadline</span></div>
            <div><strong>{completedCount}</strong><span>Graded</span></div>
          </div>
          <div className="assignment-dashboard-filters" aria-label="Assignment filters">
            {(['all', 'active', 'overdue', 'completed'] as AssignmentFilter[]).map((value) => (
              <button key={value} type="button" className={filter === value ? 'is-active' : ''} onClick={() => setFilter(value)}>
                {value === 'all' ? 'All' : value[0].toUpperCase() + value.slice(1)}
              </button>
            ))}
          </div>

          {visibleAssignments.length === 0 ? (
            <div className="empty-panel"><span className="empty-icon" aria-hidden="true"><ClipboardCheck size={28} /></span><h2>No assignments in this view</h2><p>Assignments from your published course enrollments will appear here.</p></div>
          ) : (
            <div className="assignment-dashboard-list">
              {visibleAssignments.map((assignment) => (
                <article className={assignment.deadlinePassed && assignment.status !== 'Graded' ? 'assignment-dashboard-card is-overdue' : 'assignment-dashboard-card'} key={assignment.assignmentId}>
                  <div className="assignment-dashboard-card-main">
                    <div>
                      <span className="assignment-dashboard-course">{assignment.courseTitle}</span>
                      <h2>{assignment.title}{assignment.groupMode === 'Group' && <span className="group-badge">Group</span>}</h2>
                    </div>
                    <span className={`assignment-status assignment-status-${assignment.status.toLowerCase().replace(/[^a-z]/g, '')}`}>{formatStatus(assignment.status)}</span>
                  </div>
                  <div className="assignment-dashboard-meta">
                    <span><strong>Deadline</strong>{assignment.dueAtUtc ? formatDate(assignment.dueAtUtc) : 'No deadline'}</span>
                    <span><strong>Score</strong>{assignment.score === null ? `— / ${assignment.maxScore}` : `${assignment.score} / ${assignment.maxScore}`}</span>
                    <span><strong>Late work</strong>{assignment.allowLateSubmissions ? 'Allowed' : 'Not allowed'}</span>
                    {assignment.groupMode === 'Group' && <span><strong>Group</strong>{assignment.groupId ? 'Joined' : 'Not joined'}</span>}
                  </div>
                  {assignment.lastSubmittedAtUtc && <p className="assignment-dashboard-submitted">Last submitted {formatDate(assignment.lastSubmittedAtUtc)}{assignment.isLate ? ' (late)' : ''}</p>}
                  <div className="assignment-dashboard-actions">
                    <Link className="button button-primary" to={`/student/courses/${assignment.courseId}`}>Open course</Link>
                    {!assignment.canSubmit && assignment.status !== 'Graded' && <span className="assignment-dashboard-lock">Submission is awaiting review or has passed the deadline.</span>}
                  </div>
                </article>
              ))}
            </div>
          )}
        </>
      )}
    </section>
  );
}

function formatStatus(status: string): string {
  switch (status) {
    case 'NotStarted': return 'Not started';
    case 'ReturnedForRevision': return 'Revision requested';
    case 'UnderReview': return 'Under review';
    default: return status;
  }
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value));
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Your assignments could not be loaded.';
}
