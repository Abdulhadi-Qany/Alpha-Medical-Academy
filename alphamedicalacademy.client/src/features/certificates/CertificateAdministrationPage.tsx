import { useCallback, useEffect, useState } from 'react';
import { Award, CheckCircle2, XCircle, FileText } from 'lucide-react';
import {
  bulkIssue,
  correctCertificate,
  downloadCertificate,
  getCertificateHistory,
  issueCertificate,
  listCertificates,
  listTemplates,
  lookupCourses,
  reissueCertificate,
  revokeCertificate
} from './certificateApi';
import type {
  AdminCertificate,
  CertificateStatus,
  CertificateTemplate,
  CourseLookup,
  CorrectionRequest,
  VerificationHistoryEntry
} from './certificateApi';
import { apiRequest } from '../../services/api';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

export function CertificateAdministrationPage() {
  const [items, setItems] = useState<AdminCertificate[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [status, setStatus] = useState<CertificateStatus | ''>('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [templates, setTemplates] = useState<CertificateTemplate[]>([]);
  const [history, setHistory] = useState<VerificationHistoryEntry[] | null>(null);
  const [stats, setStats] = useState<{ total: number; issued: number; revoked: number; templates: number; thisMonth: number } | null>(null);

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await listCertificates({ search: debouncedSearch || undefined, status: status || undefined, page, pageSize });
      setItems(result.items);
      setTotal(result.total);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Certificates could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, [debouncedSearch, status, page, pageSize]);

  const fetchStats = useCallback(async () => {
    try {
      const s = await apiRequest<{ total: number; issued: number; revoked: number; templates: number; thisMonth: number }>(`/admin/certificates/statistics`);
      setStats(s);
    } catch { /* ignore */ }
  }, []);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => { fetchStats(); }, [fetchStats]);
  useEffect(() => { listTemplates().then(setTemplates).catch(() => setTemplates([])); }, []);

  async function handleRevoke(certificate: AdminCertificate) {
    const reason = window.prompt(`Revoke certificate ${certificate.certificateNumber}? Enter a reason:`, 'Revoked by administrator');
    if (reason === null) return;
    try { await revokeCertificate(certificate.id, reason); await load(); fetchStats(); }
    catch (err) { setError(err instanceof Error ? err.message : 'Certificate could not be revoked.'); }
  }

  async function handleReissue(certificate: AdminCertificate) {
    if (!window.confirm(`Reissue certificate ${certificate.certificateNumber}? A new number and verification code will be generated.`)) return;
    try { await reissueCertificate(certificate.id); await load(); fetchStats(); }
    catch (err) { setError(err instanceof Error ? err.message : 'Certificate could not be reissued.'); }
  }

  async function handleCorrect(certificate: AdminCertificate) {
    const reason = window.prompt(`Correct certificate ${certificate.certificateNumber}? Enter a reason (required):`);
    if (!reason) return;
    const recipientName = window.prompt('New recipient name (optional):');
    const courseTitle = window.prompt('New course title (optional):');
    const instructorName = window.prompt('New instructor name (optional):');
    const completionDate = window.prompt('New completion date (ISO format, optional):');
    const request: CorrectionRequest = {
      reason,
      recipientName: recipientName || undefined,
      courseTitle: courseTitle || undefined,
      instructorName: instructorName || undefined,
      completionDateUtc: completionDate || undefined,
    };
    try { await correctCertificate(certificate.id, request); await load(); fetchStats(); }
    catch (err) { setError(err instanceof Error ? err.message : 'Certificate could not be corrected.'); }
  }

  async function handleHistory(certificate: AdminCertificate) {
    try { setHistory(await getCertificateHistory(certificate.id)); }
    catch (err) { setError(err instanceof Error ? err.message : 'History could not be loaded.'); }
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <section className="dashboard-page admin-certificate-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Certificates Management</h1>
          <p>Create, issue, manage, verify, and monitor student achievement certificates across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => { load(); fetchStats(); }}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      {stats && (
        <section className="dashboard-kpi-grid" aria-label="Certificate metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><Award size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.total}</span>
            <span className="dashboard-kpi-label">Total Certificates</span>
            <span className="dashboard-kpi-supporting">All issued</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CheckCircle2 size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.issued}</span>
            <span className="dashboard-kpi-label">Active</span>
            <span className="dashboard-kpi-supporting">Valid</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><XCircle size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.revoked}</span>
            <span className="dashboard-kpi-label">Revoked</span>
            <span className="dashboard-kpi-supporting">Revoked</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><FileText size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{stats.templates}</span>
            <span className="dashboard-kpi-label">Templates</span>
            <span className="dashboard-kpi-supporting">Available</span>
          </div>
        </section>
      )}

      <IssuePanels templates={templates} onChanged={() => { load(); fetchStats(); }} onError={setError} />

      <section className="dashboard-section" aria-labelledby="cert-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="cert-title">All Certificates</h2>
          {total > 0 && <span className="dashboard-section-count">{total}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Search recipient, number or course" value={search} onChange={(e) => setSearch(e.target.value)} />
          <select className="admin-filter-select" value={status} onChange={(e) => { setStatus(e.target.value as CertificateStatus | ''); setPage(1); }}>
            <option value="">All statuses</option>
            <option value="Issued">Issued</option>
            <option value="Revoked">Revoked</option>
          </select>
        </div>

        {loading ? (
          <div className="catalog-loading">Loading certificates…</div>
        ) : items.length > 0 ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>Recipient</th>
                    <th>Course</th>
                    <th>Certificate no.</th>
                    <th>Type</th>
                    <th>Learning Hours</th>
                    <th>Issued</th>
                    <th>Status</th>
                    <th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {items.map((certificate) => (
                    <tr key={certificate.id}>
                      <td><strong>{certificate.recipientName}</strong></td>
                      <td>{certificate.courseTitle}</td>
                      <td><code>{certificate.certificateNumber}</code></td>
                      <td>{certificate.certificateType}</td>
                      <td>{certificate.learningHours > 0 ? certificate.learningHours : '—'}</td>
                      <td>{new Date(certificate.issuedAtUtc).toLocaleDateString(undefined, { dateStyle: 'medium' })}</td>
                      <td>
                        <span className={`admin-status-badge ${certificate.status === 'Revoked' ? 'is-locked' : 'is-active'}`}>
                          {certificate.status}
                        </span>
                      </td>
                      <td>
                        <div className="admin-row-actions">
                          <button className="text-link" type="button" onClick={() => downloadCertificate(certificate.id).catch((err) => setError(err instanceof Error ? err.message : 'Download failed.'))}>Download</button>
                          <button className="text-link" type="button" onClick={() => handleHistory(certificate)}>History</button>
                          {certificate.status === 'Issued' ? (
                            <>
                              <button className="text-link" type="button" onClick={() => handleCorrect(certificate)}>Correct</button>
                              <button className="text-link is-danger" type="button" onClick={() => handleRevoke(certificate)}>Revoke</button>
                            </>
                          ) : (
                            <button className="text-link" type="button" onClick={() => handleReissue(certificate)}>Reissue</button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {total > pageSize && (
              <nav className="admin-user-pagination" aria-label="Certificates">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
                <span>Page {page} of {totalPages}</span>
                <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No certificates found</h3>
            <p>Try changing your search or filters.</p>
          </div>
        )}
      </section>

      {history && (
        <div className="modal-overlay" role="dialog" aria-modal="true">
          <div className="modal">
            <header className="modal-header">
              <h3>Verification history</h3>
              <button className="modal-close" onClick={() => setHistory(null)} aria-label="Close">×</button>
            </header>
            <div className="modal-body">
              {history.length === 0 ? <p>No verification attempts recorded.</p> : (
                <table className="admin-table">
                  <thead><tr><th>When</th><th>Result</th><th>Method</th><th>IP</th></tr></thead>
                  <tbody>
                    {history.map((entry) => (
                      <tr key={entry.id}>
                        <td>{new Date(entry.verifiedAtUtc).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })}</td>
                        <td>{entry.result}</td>
                        <td>{entry.method}</td>
                        <td>{entry.ipAddress ?? '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
              <div className="modal-actions" style={{ marginTop: 12 }}>
                <button className="button button-primary" type="button" onClick={() => setHistory(null)}>Close</button>
              </div>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}

function IssuePanels({ templates, onChanged, onError }: {
  templates: CertificateTemplate[];
  onChanged: () => void | Promise<void>;
  onError: (message: string | null) => void;
}) {
  const [courseSearch, setCourseSearch] = useState('');
  const [courses, setCourses] = useState<CourseLookup[]>([]);
  const [courseId, setCourseId] = useState('');
  const [templateId, setTemplateId] = useState('');
  const [enrollmentId, setEnrollmentId] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    const handle = setTimeout(() => {
      lookupCourses(courseSearch).then(setCourses).catch(() => setCourses([]));
    }, 250);
    return () => clearTimeout(handle);
  }, [courseSearch]);

  async function runBulk() {
    if (!courseId) { onError('Select a course first.'); return; }
    setBusy(true);
    onError(null);
    try {
      const result = await bulkIssue(courseId, templateId || null);
      await onChanged();
      onError(null);
      window.alert(`Bulk issue complete: ${result.created} created, ${result.skipped} skipped.`);
    } catch (err) {
      onError(err instanceof Error ? err.message : 'Bulk issue failed.');
    } finally {
      setBusy(false);
    }
  }

  async function runManual() {
    if (!enrollmentId.trim()) { onError('Enter an enrollment id.'); return; }
    setBusy(true);
    onError(null);
    try {
      await issueCertificate(enrollmentId.trim(), templateId || null);
      setEnrollmentId('');
      await onChanged();
    } catch (err) {
      onError(err instanceof Error ? err.message : 'Manual issue failed.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="dashboard-section" style={{ marginTop: 16 }}>
      <div className="dashboard-section-head">
        <h3>Issue certificates</h3>
      </div>
      <div className="admin-form-grid">
        <div>
          <label className="admin-field">Template
            <select value={templateId} onChange={(e) => setTemplateId(e.target.value)}>
              <option value="">Default template</option>
              {templates.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
            </select>
          </label>
          <div className="admin-user-toolbar" style={{ marginTop: 8 }}>
            <input className="admin-search-input" placeholder="Search courses" value={courseSearch} onChange={(e) => setCourseSearch(e.target.value)} />
            <select className="admin-filter-select" value={courseId} onChange={(e) => setCourseId(e.target.value)}>
              <option value="">Select course…</option>
              {courses.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
            </select>
            <button className="button button-primary" type="button" disabled={busy} onClick={runBulk}>Bulk issue for eligible students</button>
          </div>
        </div>
        <div>
          <label className="admin-field">Manual issue by enrollment id
            <input value={enrollmentId} onChange={(e) => setEnrollmentId(e.target.value)} placeholder="Enrollment GUID" />
          </label>
          <div style={{ marginTop: 8 }}>
            <button className="button button-outline" type="button" disabled={busy} onClick={runManual}>Issue manually</button>
          </div>
        </div>
      </div>
    </div>
  );
}
