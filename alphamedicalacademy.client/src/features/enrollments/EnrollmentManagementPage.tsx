import { useEffect, useState, type FormEvent } from 'react';
import { useAuth } from '../../features/auth/authContext';
import { useSeo } from '../../features/public/useSeo';
import {
  listEnrollmentsAdmin,
  exportEnrollmentsAdmin,
  getEnrollmentAdmin,
  transitionEnrollmentAdmin,
  bulkEnroll,
  importEnrollments,
  type AdminEnrollmentResponse,
  type PagedEnrollmentsResponse,
  type EnrollmentStatus,
  type EnrollmentMethod,
  type EnrollmentHistoryEntryResponse,
} from './enrollmentApi';
import './EnrollmentManagementPage.css';

const STATUS_OPTIONS: EnrollmentStatus[] = ['Pending', 'Active', 'Completed', 'Suspended', 'Cancelled', 'Expired', 'Refunded'];
const METHOD_OPTIONS: EnrollmentMethod[] = ['Free', 'Paid', 'Subscription', 'Scholarship', 'InstitutionSponsored', 'Administrator', 'InvitationOnly'];
const SORT_OPTIONS = [
  { value: 'recent', label: 'Most recent' },
  { value: 'oldest', label: 'Oldest first' },
  { value: 'student', label: 'Student name' },
  { value: 'course', label: 'Course title' },
];

export function EnrollmentManagementPage() {
  useSeo({
    title: 'Enrollment Management — Alpha Medical Academy',
    description: 'Search, filter, and manage all course enrollments. Bulk enroll, import, export, and manage enrollment statuses.',
    canonicalPath: '/admin/enrollments',
  });

  const { user } = useAuth();
  const isAdmin = user?.roles?.includes('SuperAdministrator') || user?.roles?.includes('Administrator') || user?.roles?.includes('AcademicManager');

  const [data, setData] = useState<PagedEnrollmentsResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [filters, setFilters] = useState({
    search: '',
    status: '',
    method: '',
    courseId: '',
    studentId: '',
    from: '',
    to: '',
    sort: 'recent',
    page: 1,
    pageSize: 20,
  });

  const [bulkModal, setBulkModal] = useState<{ open: boolean; courseId?: string }>({ open: false });
  const [bulkStudents, setBulkStudents] = useState('');
  const [bulkMethod, setBulkMethod] = useState<EnrollmentMethod>('Free');
  const [bulkLoading, setBulkLoading] = useState(false);

  const [importModal, setImportModal] = useState(false);
  const [importData, setImportData] = useState('');
  const [importLoading, setImportLoading] = useState(false);

  interface DetailModalData {
  enrollment: AdminEnrollmentResponse;
  history: EnrollmentHistoryEntryResponse[];
}

const [detailModal, setDetailModal] = useState<{ open: boolean; enrollmentId?: string; data?: DetailModalData }>({ open: false });
  const [detailLoading, setDetailLoading] = useState(false);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect
    let active = true;
    // eslint-disable-next-line react-hooks/set-state-in-effect
    setLoading(true);
    // eslint-disable-next-line react-hooks/set-state-in-effect
    setError(null);
    listEnrollmentsAdmin(filters)
      .then((result) => { if (active) setData(result); })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load enrollments'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [filters]);

  const handleFilterChange = (key: string, value: string) => {
    setFilters((prev) => ({ ...prev, [key]: value, page: 1 }));
  };

  const handlePageChange = (page: number) => {
    setFilters((prev) => ({ ...prev, page }));
  };

  const handleExport = async () => {
    try {
      const blob = await exportEnrollmentsAdmin(filters);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `enrollments-${new Date().toISOString().slice(0, 10)}.csv`;
      document.body.appendChild(a);
      a.click();
      document.body.removeChild(a);
      URL.revokeObjectURL(url);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Export failed');
    }
  };

  const openBulkModal = (courseId?: string) => {
    setBulkModal({ open: true, courseId });
    setBulkStudents('');
  };

  const handleBulkSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!bulkModal.courseId) return;
    const studentIds = bulkStudents.split(/[\s,]+/).filter(Boolean);
    if (studentIds.length === 0) return;

    setBulkLoading(true);
    try {
      const result = await bulkEnroll({ courseId: bulkModal.courseId, studentIds, method: bulkMethod });
      alert(`Bulk enroll complete: ${result.created} created, ${result.skipped} skipped`);
      setBulkModal({ open: false });
      const refreshed = await listEnrollmentsAdmin(filters);
      setData(refreshed);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Bulk enroll failed');
    } finally {
      setBulkLoading(false);
    }
  };

  const handleImportSubmit = async (e: FormEvent) => {
    e.preventDefault();
    const lines = importData.trim().split('\n').filter(Boolean);
    if (lines.length === 0) return;

    setImportLoading(true);
    try {
      const items = lines.map((line) => {
        const [email, courseId, method] = line.split(',').map((s) => s.trim());
        return { email, courseId, method: method as EnrollmentMethod | undefined };
      });
      const result = await importEnrollments({ items });
      alert(`Import complete: ${result.created} created, ${result.errors.length} errors`);
      if (result.errors.length) alert(result.errors.join('\n'));
      setImportModal(false);
      setImportData('');
      const refreshed = await listEnrollmentsAdmin(filters);
      setData(refreshed);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Import failed');
    } finally {
      setImportLoading(false);
    }
  };

  const openDetail = async (id: string) => {
    setDetailLoading(true);
    try {
      const data = await getEnrollmentAdmin(id);
      setDetailModal({ open: true, enrollmentId: id, data });
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to load details');
    } finally {
      setDetailLoading(false);
    }
  };

  const handleTransition = async (action: 'approve' | 'cancel' | 'suspend' | 'reactivate' | 'complete' | 'expire' | 'refund') => {
    if (!detailModal.enrollmentId) return;
    try {
      await transitionEnrollmentAdmin(detailModal.enrollmentId, action);
      setDetailModal((prev) => ({ ...prev, open: false }));
      const refreshed = await listEnrollmentsAdmin(filters);
      setData(refreshed);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Transition failed');
    }
  };

  if (!isAdmin) {
    return (
      <section className="admin-page">
        <div className="access-denied">
          <h1>Access Denied</h1>
          <p>Administrator privileges required.</p>
        </div>
      </section>
    );
  }

  return (
    <section className="admin-page enrollment-management">
      <header className="page-header">
        <h1>Enrollment Management</h1>
        <p>Search, filter, and manage all course enrollments.</p>
      </header>

      {error && <div className="admin-error" role="alert">{error}</div>}

      <div className="admin-toolbar">
        <div className="toolbar-filters">
          <input
            type="search"
            placeholder="Search student, course, email…"
            value={filters.search}
            onChange={(e) => handleFilterChange('search', e.target.value)}
            className="filter-input"
          />
          <select value={filters.status} onChange={(e) => handleFilterChange('status', e.target.value)} className="filter-select">
            <option value="">All statuses</option>
            {STATUS_OPTIONS.map((s) => <option key={s} value={s}>{s}</option>)}
          </select>
          <select value={filters.method} onChange={(e) => handleFilterChange('method', e.target.value)} className="filter-select">
            <option value="">All methods</option>
            {METHOD_OPTIONS.map((m) => <option key={m} value={m}>{m}</option>)}
          </select>
          <input type="date" value={filters.from} onChange={(e) => handleFilterChange('from', e.target.value)} className="filter-input" title="From date" />
          <input type="date" value={filters.to} onChange={(e) => handleFilterChange('to', e.target.value)} className="filter-input" title="To date" />
          <select value={filters.sort} onChange={(e) => handleFilterChange('sort', e.target.value)} className="filter-select">
            {SORT_OPTIONS.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
          </select>
        </div>

        <div className="toolbar-actions">
          <button className="button button-outline" onClick={handleExport} disabled={loading}>Export CSV</button>
          <button className="button button-primary" onClick={() => openBulkModal()}>Bulk Enroll</button>
          <button className="button button-primary" onClick={() => setImportModal(true)}>Import CSV</button>
        </div>
      </div>

      {loading ? (
        <div className="admin-loading" role="status">Loading enrollments…</div>
      ) : data ? (
        <>
          <div className="results-header">
            <span>{data.totalCount} {data.totalCount === 1 ? 'enrollment' : 'enrollments'}</span>
            <span>Page {data.page} of {Math.ceil(data.totalCount / data.pageSize)}</span>
          </div>

          <div className="table-container">
            <table className="admin-table">
              <thead>
                <tr>
                  <th>Student</th>
                  <th>Course</th>
                  <th>Status</th>
                  <th>Method</th>
                  <th>Enrolled</th>
                  <th>Expires</th>
                  <th>Amount</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((row) => (
                  <tr key={row.id}>
                    <td>
                      <div className="student-info">
                        <strong>{row.studentName}</strong>
                        <span className="student-email">{row.studentEmail}</span>
                      </div>
                    </td>
                    <td>{row.courseTitle}</td>
                    <td><StatusBadge status={row.status} /></td>
                    <td><MethodBadge method={row.method} /></td>
                    <td>{new Date(row.enrolledAtUtc).toLocaleDateString()}</td>
                    <td>{row.expiresAtUtc ? new Date(row.expiresAtUtc).toLocaleDateString() : '—'}</td>
                    <td>{row.amountPaid.toFixed(2)} {row.currency}</td>
                    <td>
                      <button className="action-btn" onClick={() => openDetail(row.id)}>View</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="pagination">
            <button className="button button-outline" onClick={() => handlePageChange(filters.page - 1)} disabled={filters.page <= 1 || loading}>Previous</button>
            <span>Page {filters.page} of {Math.ceil((data?.totalCount ?? 0) / filters.pageSize)}</span>
            <button className="button button-outline" onClick={() => handlePageChange(filters.page + 1)} disabled={(filters.page * filters.pageSize) >= (data?.totalCount ?? 0) || loading}>Next</button>
          </div>
        </>
      ) : (
        <div className="admin-empty">No enrollments found.</div>
      )}

      {bulkModal.open && (
        <Modal onClose={() => setBulkModal({ open: false })} title="Bulk Enroll Students">
          <form onSubmit={handleBulkSubmit}>
            <input type="hidden" value={bulkModal.courseId} />
            <div className="form-group">
              <label>Course ID <span className="required">*</span></label>
              <input type="text" value={bulkModal.courseId || ''} readOnly className="form-input" />
            </div>
            <div className="form-group">
              <label>Student IDs (comma or space separated) <span className="required">*</span></label>
              <textarea value={bulkStudents} onChange={(e) => setBulkStudents(e.target.value)} className="form-textarea" placeholder="student-id-1, student-id-2, ..." required />
            </div>
            <div className="form-group">
              <label>Method</label>
              <select value={bulkMethod} onChange={(e) => setBulkMethod(e.target.value as EnrollmentMethod)} className="form-select">
                {METHOD_OPTIONS.map((m) => <option key={m} value={m}>{m}</option>)}
              </select>
            </div>
            <div className="modal-actions">
              <button type="button" className="button button-outline" onClick={() => setBulkModal({ open: false })}>Cancel</button>
              <button type="submit" className="button button-primary" disabled={bulkLoading}>{bulkLoading ? 'Processing…' : 'Enroll Students'}</button>
            </div>
          </form>
        </Modal>
      )}

      {importModal && (
        <Modal onClose={() => setImportModal(false)} title="Import Enrollments (CSV)">
          <form onSubmit={handleImportSubmit}>
            <p className="import-hint">Paste CSV lines: email,courseId,method (method optional, defaults to Free)</p>
            <textarea value={importData} onChange={(e) => setImportData(e.target.value)} className="form-textarea" placeholder="student@example.com, course-id, Free&#10;admin@example.org, another-course-id, Paid" rows={8} required />
            <div className="modal-actions">
              <button type="button" className="button button-outline" onClick={() => setImportModal(false)}>Cancel</button>
              <button type="submit" className="button button-primary" disabled={importLoading}>{importLoading ? 'Importing…' : 'Import'}</button>
            </div>
          </form>
        </Modal>
      )}

      {detailModal.open && detailModal.data && (
        <Modal onClose={() => setDetailModal({ open: false })} title="Enrollment Details" large>
          {detailLoading ? (
            <div className="detail-loading">Loading…</div>
          ) : (
            <>
              <div className="detail-grid">
                <div><label>Student</label>{detailModal.data.enrollment.studentName} ({detailModal.data.enrollment.studentEmail})</div>
                <div><label>Course</label>{detailModal.data.enrollment.courseTitle}</div>
                <div><label>Status</label><StatusBadge status={detailModal.data.enrollment.status} /></div>
                <div><label>Method</label><MethodBadge method={detailModal.data.enrollment.method} /></div>
                <div><label>Enrolled</label>{new Date(detailModal.data.enrollment.enrolledAtUtc).toLocaleString()}</div>
                <div><label>Expires</label>{detailModal.data.enrollment.expiresAtUtc ? new Date(detailModal.data.enrollment.expiresAtUtc).toLocaleString() : 'Never'}</div>
                <div><label>Amount Paid</label>{detailModal.data.enrollment.amountPaid.toFixed(2)} {detailModal.data.enrollment.currency}</div>
                {detailModal.data.enrollment.sponsorName && <div><label>Sponsor</label>{detailModal.data.enrollment.sponsorName}</div>}
                {detailModal.data.enrollment.scholarshipReference && <div><label>Scholarship Ref</label>{detailModal.data.enrollment.scholarshipReference}</div>}
                {detailModal.data.enrollment.subscriptionId && <div><label>Subscription ID</label>{detailModal.data.enrollment.subscriptionId}</div>}
              </div>
              {detailModal.data.history.length > 0 && (
                <div className="detail-history">
                  <h4>Status History</h4>
                  <table className="history-table">
                    <thead><tr><th>From</th><th>To</th><th>By</th><th>Date</th><th>Note</th></tr></thead>
                    <tbody>
                      {detailModal.data.history.map((h: EnrollmentHistoryEntryResponse) => (
                        <tr key={h.id}>
                          <td>{h.fromStatus ? <StatusBadge status={h.fromStatus} /> : '—'}</td>
                          <td><StatusBadge status={h.toStatus} /></td>
                          <td>{h.changedByUserId ? h.changedByUserId.slice(0, 8) + '…' : 'System'}</td>
                          <td>{new Date(h.changedAtUtc).toLocaleString()}</td>
                          <td>{h.note || '—'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
              <div className="detail-actions">
                <button className="button button-outline" onClick={() => setDetailModal({ open: false })}>Close</button>
                {detailModal.data.enrollment.status === 'Pending' && <button className="button button-primary" onClick={() => handleTransition('approve')}>Approve</button>}
                {detailModal.data.enrollment.status === 'Active' && (
                  <>
                    <button className="button button-outline" onClick={() => handleTransition('suspend')}>Suspend</button>
                    <button className="button button-outline" onClick={() => handleTransition('cancel')}>Cancel</button>
                    <button className="button button-outline" onClick={() => handleTransition('complete')}>Complete</button>
                    <button className="button button-outline" onClick={() => handleTransition('expire')}>Expire</button>
                  </>
                )}
                {detailModal.data.enrollment.status === 'Suspended' && (
                  <button className="button button-primary" onClick={() => handleTransition('reactivate')}>Reactivate</button>
                )}
                {detailModal.data.enrollment.status === 'Cancelled' && (
                  <button className="button button-primary" onClick={() => handleTransition('reactivate')}>Reactivate</button>
                )}
                {detailModal.data.enrollment.status === 'Expired' && (
                  <button className="button button-primary" onClick={() => handleTransition('reactivate')}>Reactivate</button>
                )}
                {detailModal.data.enrollment.status === 'Active' && detailModal.data.enrollment.method === 'Paid' && (
                  <button className="button button-outline" onClick={() => handleTransition('refund')}>Refund</button>
                )}
              </div>
            </>
          )}
        </Modal>
      )}
    </section>
  );
}

function StatusBadge({ status }: { status: string }) {
  const cls = `status-badge status-${status.toLowerCase()}`;
  return <span className={cls}>{status}</span>;
}

function MethodBadge({ method }: { method: string }) {
  const cls = `method-badge method-${method.toLowerCase()}`;
  return <span className={cls}>{method}</span>;
}

function Modal({ onClose, title, children, large = false }: { onClose: () => void; title: string; children: React.ReactNode; large?: boolean }) {
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div className={`modal ${large ? 'modal-large' : ''}`} onClick={(e) => e.stopPropagation()}>
        <header className="modal-header">
          <h3>{title}</h3>
          <button className="modal-close" onClick={onClose} aria-label="Close">×</button>
        </header>
        <div className="modal-body">{children}</div>
      </div>
    </div>
  );
}