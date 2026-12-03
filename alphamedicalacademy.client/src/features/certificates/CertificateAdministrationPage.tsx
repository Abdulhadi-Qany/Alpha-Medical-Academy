import { useCallback, useEffect, useState } from 'react';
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

export function CertificateAdministrationPage() {
  const [items, setItems] = useState<AdminCertificate[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState<CertificateStatus | ''>('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [templates, setTemplates] = useState<CertificateTemplate[]>([]);
  const [history, setHistory] = useState<VerificationHistoryEntry[] | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await listCertificates({ search: search || undefined, status: status || undefined, page, pageSize });
      setItems(result.items);
      setTotal(result.total);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Certificates could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, [search, status, page, pageSize]);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => { listTemplates().then(setTemplates).catch(() => setTemplates([])); }, []);

  async function handleRevoke(certificate: AdminCertificate) {
    const reason = window.prompt(`Revoke certificate ${certificate.certificateNumber}? Enter a reason:`, 'Revoked by administrator');
    if (reason === null) return;
    try {
      await revokeCertificate(certificate.id, reason);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Certificate could not be revoked.');
    }
  }

  async function handleReissue(certificate: AdminCertificate) {
    if (!window.confirm(`Reissue certificate ${certificate.certificateNumber}? A new number and verification code will be generated.`)) return;
    try {
      await reissueCertificate(certificate.id);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Certificate could not be reissued.');
    }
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
    try {
      await correctCertificate(certificate.id, request);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Certificate could not be corrected.');
    }
  }

  async function handleHistory(certificate: AdminCertificate) {
    try {
      setHistory(await getCertificateHistory(certificate.id));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'History could not be loaded.');
    }
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <main className="admin-page certificate-admin-page">
      <div className="eyebrow">Certificates</div>
      <h1>Certificate administration</h1>
      <p className="admin-lead">Search, filter, issue, download, revoke and audit completion certificates.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="certificate-filters">
        <input placeholder="Search recipient, number or course" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        <select value={status} onChange={(e) => { setStatus(e.target.value as CertificateStatus | ''); setPage(1); }}>
          <option value="">All statuses</option>
          <option value="Issued">Issued</option>
          <option value="Revoked">Revoked</option>
        </select>
      </div>

      <IssuePanels templates={templates} onChanged={load} onError={setError} />

      {loading ? <div className="catalog-loading" role="status">Loading certificates…</div> : (
        <table className="gradebook-table">
          <thead>
            <tr><th>Recipient</th><th>Course</th><th>Certificate no.</th><th>Type</th><th>Learning Hours</th><th>Issued</th><th>Status</th><th>Actions</th></tr>
          </thead>
          <tbody>
            {items.map((certificate) => (
              <tr key={certificate.id}>
                <td>{certificate.recipientName}</td>
                <td>{certificate.courseTitle}</td>
                <td>{certificate.certificateNumber}</td>
                <td>{certificate.certificateType}</td>
                <td>{certificate.learningHours > 0 ? certificate.learningHours : '—'}</td>
                <td>{formatDate(certificate.issuedAtUtc)}</td>
                <td><span className={certificate.status === 'Revoked' ? 'status-badge status-revoked' : 'status-badge status-valid'}>{certificate.status}</span></td>
                  <td>
                    <div className="grade-actions">
                      <button className="action-btn" type="button" onClick={() => downloadCertificate(certificate.id).catch((err) => setError(err instanceof Error ? err.message : 'Download failed.'))}>Download</button>
                      <button className="action-btn" type="button" onClick={() => handleHistory(certificate)}>History</button>
                      {certificate.status === 'Issued'
                        ? <>
                            <button className="action-btn" type="button" onClick={() => handleCorrect(certificate)}>Correct</button>
                            <button className="action-btn" type="button" onClick={() => handleRevoke(certificate)}>Revoke</button>
                          </>
                        : <button className="action-btn" type="button" onClick={() => handleReissue(certificate)}>Reissue</button>}
                    </div>
                  </td>
              </tr>
            ))}
            {items.length === 0 && <tr><td colSpan={8}>No certificates found.</td></tr>}
          </tbody>
        </table>
      )}

      <div className="pagination">
        <button className="button button-outline" type="button" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Previous</button>
        <span>Page {page} of {totalPages} · {total} total</span>
        <button className="button button-outline" type="button" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>Next</button>
      </div>

      {history && (
        <div className="modal-backdrop" role="dialog" aria-modal="true">
          <div className="modal-card">
            <h2>Verification history</h2>
            {history.length === 0 ? <p>No verification attempts recorded.</p> : (
              <table className="gradebook-table">
                <thead><tr><th>When</th><th>Result</th><th>Method</th><th>IP</th></tr></thead>
                <tbody>
                  {history.map((entry) => (
                    <tr key={entry.id}>
                      <td>{formatDateTime(entry.verifiedAtUtc)}</td>
                      <td>{entry.result}</td>
                      <td>{entry.method}</td>
                      <td>{entry.ipAddress ?? '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
            <div className="modal-actions"><button className="button button-primary" type="button" onClick={() => setHistory(null)}>Close</button></div>
          </div>
        </div>
      )}
    </main>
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
    <div className="gradebook-panel">
      <h3>Issue certificates</h3>
      <div className="issue-panel-grid">
        <div>
          <label className="field">Template
            <select value={templateId} onChange={(e) => setTemplateId(e.target.value)}>
              <option value="">Default template</option>
              {templates.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}
            </select>
          </label>
          <div className="bulk-issue">
            <input placeholder="Search courses" value={courseSearch} onChange={(e) => setCourseSearch(e.target.value)} />
            <select value={courseId} onChange={(e) => setCourseId(e.target.value)}>
              <option value="">Select course…</option>
              {courses.map((c) => <option key={c.id} value={c.id}>{c.title}</option>)}
            </select>
            <button className="button button-primary" type="button" disabled={busy} onClick={runBulk}>Bulk issue for eligible students</button>
          </div>
        </div>
        <div>
          <label className="field">Manual issue by enrollment id
            <input value={enrollmentId} onChange={(e) => setEnrollmentId(e.target.value)} placeholder="Enrollment GUID" />
          </label>
          <button className="button button-outline" type="button" disabled={busy} onClick={runManual}>Issue manually</button>
        </div>
      </div>
    </div>
  );
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value));
}

function formatDateTime(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short', timeZone: 'UTC' }).format(new Date(value));
}