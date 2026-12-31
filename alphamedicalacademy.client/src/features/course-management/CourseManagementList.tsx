import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '../auth/authContext';
import { ArrowRight } from 'lucide-react';
import { ApiError } from '../../services/api';
import {
  approveCourse,
  archiveCourse,
  duplicateCourse,
  getCourses,
  lockCourseEditing,
  unlockCourseEditing,
  publishCourse,
  rejectCourse,
  submitForReview,
  type CourseFilters,
  type PagedCourseList,
} from './courseManagementApi';

const STATUSES = ['Draft', 'PendingReview', 'Approved', 'Published', 'Rejected', 'Archived'];

const INITIAL_FILTERS: CourseFilters = {
  search: '',
  status: '',
  departmentId: '',
  categoryId: '',
  subcategoryId: '',
  instructorId: '',
  page: 1,
  pageSize: 20,
  sortBy: 'CreatedAtUtc',
  sortDir: 'desc',
};

function labelFor(status: string): string {
  const map: Record<string, string> = {
    Draft: 'Draft',
    PendingReview: 'Pending Review',
    Approved: 'Approved',
    Published: 'Published',
    Rejected: 'Rejected',
    Archived: 'Archived',
  };
  return map[status] ?? status;
}

function statusClass(status: string): string {
  const map: Record<string, string> = {
    Draft: 'status-badge draft',
    PendingReview: 'status-badge pending',
    Approved: 'status-badge approved',
    Published: 'status-badge published',
    Rejected: 'status-badge rejected',
    Archived: 'status-badge archived',
  };
  return map[status] ?? 'status-badge';
}

export function CourseManagementList() {
  const { user } = useAuth();
  const isAdmin = Boolean(user?.roles?.includes('SuperAdministrator'));
  const [data, setData] = useState<PagedCourseList | null>(null);
  const [filters, setFilters] = useState<CourseFilters>({ ...INITIAL_FILTERS });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());
  const [bulkStatus, setBulkStatus] = useState<string>('');
  const [bulkError, setBulkError] = useState<string | null>(null);
  const [bulkMessage, setBulkMessage] = useState<string | null>(null);
  const [retryCount, setRetryCount] = useState(0);

  useEffect(() => {
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const loaded = await getCourses(filters);
        if (active) {
          setData(loaded);
          setSelectedIds(new Set());
        }
      } catch (err: unknown) {
        if (active) setError(err instanceof ApiError ? err.message : 'Courses could not be loaded.');
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => {
      active = false;
    };
  }, [filters.search, filters.status, filters.departmentId, filters.categoryId, filters.subcategoryId, filters.instructorId, filters.page, filters.pageSize, filters.sortBy, filters.sortDir, retryCount]);

  async function applyBulkStatus() {
    if (!bulkStatus || selectedIds.size === 0) return;
    setBulkError(null);
    setBulkMessage(null);
    let failures = 0;
    for (const id of selectedIds) {
      try {
        switch (bulkStatus) {
          case 'Submit for Review': await submitForReview(id); break;
          case 'Approved': await approveCourse(id, 'Bulk approval'); break;
          case 'Rejected': await rejectCourse(id, 'Bulk rejection'); break;
          case 'Published': await publishCourse(id); break;
          case 'Archived': await archiveCourse(id, 'Bulk archive'); break;
        }
      } catch {
        failures++;
      }
    }
    setSelectedIds(new Set());
    setBulkStatus('');
    if (failures > 0) setBulkError(`Completed with ${failures} failure(s).`);
    else setBulkMessage(`Updated ${selectedIds.size} course(s).`);
    setRetryCount((c) => c + 1);
  }

  const items = data?.items ?? [];

  const headers = [
    { key: 'select', label: '' },
    { key: 'title', label: 'Title' },
    { key: 'status', label: 'Status' },
    { key: 'department', label: 'Department' },
    { key: 'category', label: 'Category' },
    { key: 'difficulty', label: 'Level' },
    { key: 'price', label: 'Price' },
    { key: 'actions', label: 'Actions' },
  ];

  return (
    <section className="dashboard-page course-management-page">
      <div className="eyebrow">Course Management</div>
      <h1>Courses</h1>

      {error && (
        <div className="catalog-error catalog-error-panel" role="alert">
          <strong>Courses could not be loaded.</strong>
          <span>{error}</span>
          <button className="text-link" onClick={() => setRetryCount((c) => c + 1)} type="button">Try again <ArrowRight size={14} aria-hidden="true" /></button>
        </div>
      )}

      <div className="course-toolbar">
        <div className="course-search">
          <input
            className="course-search-input"
            placeholder="Search courses…"
            value={filters.search ?? ''}
            onChange={(event) => setFilters({ ...filters, search: event.target.value, page: 1 })}
          />
        </div>
        <div className="course-filters">
          <select
            className="course-filter-select"
            value={filters.status ?? ''}
            onChange={(event) => setFilters({ ...filters, status: event.target.value, page: 1 })}
          >
            <option value="">All statuses</option>
            {STATUSES.map((s) => (
              <option key={s} value={s}>{labelFor(s)}</option>
            ))}
          </select>
          <button className="button button-primary" onClick={() => setFilters({ ...filters, page: 1 })}>
            Apply
          </button>
          <Link className="button button-outline" to="/course-management/create">
            Create course <ArrowRight size={15} aria-hidden="true" />
          </Link>
        </div>
      </div>

      <div className="course-list-header">
        <div className="course-selection">
          {selectedIds.size > 0 && (
            <>
              <span>{selectedIds.size} selected</span>
              <select
                className="course-bulk-select"
                value={bulkStatus}
                onChange={(event) => setBulkStatus(event.target.value)}
              >
                <option value="">Bulk action</option>
                <option value="Submit for Review">Submit for review</option>
                <option value="Approved">Approve</option>
                <option value="Rejected">Reject</option>
                <option value="Published">Publish</option>
                <option value="Archived">Archive</option>
              </select>
              <button
                className="button button-primary"
                disabled={!bulkStatus || selectedIds.size === 0}
                onClick={applyBulkStatus}
              >
                Apply
              </button>
              <button className="text-link" onClick={() => setSelectedIds(new Set())}>
                Clear
              </button>
            </>
          )}
        </div>
        {bulkMessage && <div className="account-action-result is-success" role="status">{bulkMessage}</div>}
        {bulkError && <div className="catalog-error catalog-error-panel" role="alert">{bulkError}</div>}
      </div>

      <table className="course-table">
        <thead>
          <tr>
            {headers.map((h) => (
              <th key={h.key}>{h.label}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {items.map((course) => (
            <tr key={course.id}>
              <td>
                <input
                  type="checkbox"
                  checked={selectedIds.has(course.id)}
                  onChange={() => {
                    const next = new Set(selectedIds);
                    if (next.has(course.id)) next.delete(course.id);
                    else next.add(course.id);
                    setSelectedIds(next);
                  }}
                />
              </td>
              <td>
                <Link to={`/course-management/${course.id}`}>{course.title}</Link>
                <p className="course-slug">{course.slug}</p>
              </td>
              <td>
                <span className={statusClass(course.status)}>{labelFor(course.status)}</span>
              </td>
              <td>{course.department}</td>
              <td>{course.category}</td>
              <td>{course.difficulty}</td>
              <td>
                {course.price === 0 ? 'Free' : `$${course.price.toFixed(2)}`}
                {course.discountPrice != null && course.discountPrice < course.price && (
                  <span className="course-discount">$${course.discountPrice.toFixed(2)}</span>
                )}
              </td>
              <td className="course-actions">
                <Link className="text-link" to={`/course-management/${course.id}`}>
                  View
                </Link>
                <Link className="text-link" to={`/course-management/${course.id}/edit`}>
                  Edit
                </Link>
                {course.status !== 'Archived' && (
                  <button
                    className="text-link text-link-danger"
                    onClick={() => {
                      if (window.confirm(`Archive "${course.title}"?`)) {
                        archiveCourse(course.id, 'Archived from management list').then(() => {
                          setRetryCount((c) => c + 1);
                        });
                      }
                    }}
                  >
                    Archive
                  </button>
                )}
                <button
                  className="text-link"
                  onClick={() => {
                    duplicateCourse(course.id).then(() => {
                      setRetryCount((c) => c + 1);
                    });
                  }}
                >
                  Duplicate
                </button>
                {isAdmin && (
                  course.isEditLocked ? (
                    <button
                      className="text-link"
                      onClick={() => {
                        unlockCourseEditing(course.id).then(() => {
                          setRetryCount((c) => c + 1);
                        });
                      }}
                    >
                      Unlock editing
                    </button>
                  ) : (
                    <button
                      className="text-link text-link-danger"
                      onClick={() => {
                        if (window.confirm(`Lock editing for "${course.title}"?`)) {
                          lockCourseEditing(course.id, 'Locked from management list').then(() => {
                            setRetryCount((c) => c + 1);
                          });
                        }
                      }}
                    >
                      Lock editing
                    </button>
                  )
                )}
              </td>
            </tr>
          ))}
          {items.length === 0 && (
            <tr>
              <td colSpan={headers.length} className="course-empty">
                No courses found.
              </td>
            </tr>
          )}
        </tbody>
      </table>

      <div className="course-pagination">
        <span>
          Showing {data?.items.length ?? 0} of {data?.total ?? 0} courses
        </span>
        <div className="course-pagination-controls">
          <button
            className="button button-outline"
            disabled={((filters.page ?? 1) <= 1) || loading}
            onClick={() => setFilters({ ...filters, page: (filters.page ?? 1) - 1 })}
          >
            Previous
          </button>
          <span className="course-page-info">
            Page {filters.page ?? 1} of {Math.ceil((data?.total ?? 0) / (filters.pageSize ?? 20))}
          </span>
          <button
            className="button button-outline"
            disabled={((filters.page ?? 1) * (filters.pageSize ?? 20)) >= (data?.total ?? 0) || loading}
            onClick={() => setFilters({ ...filters, page: (filters.page ?? 1) + 1 })}
          >
            Next
          </button>
        </div>
      </div>
    </section>
  );
}