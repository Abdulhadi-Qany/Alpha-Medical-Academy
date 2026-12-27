import { useCallback, useEffect, useState } from 'react';
import { RotateCcw } from 'lucide-react';
import { listRefunds, reviewRefund, processRefund } from './financialApi';
import type { Refund, RefundStatus, RefundType, RefundReason } from './financialApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}
function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString();
}
function reasonLabel(reason: RefundReason): string {
  return reason.replace(/([A-Z])/g, ' $1').trim();
}

export function RefundsPage() {
  const [refunds, setRefunds] = useState<Refund[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [filters, setFilters] = useState({
    invoiceId: '', studentId: '', status: '' as RefundStatus | '', type: '' as RefundType | '',
    fromDate: '', toDate: '',
  });
  const [modal, setModal] = useState<{ refund: Refund; action: 'review' | 'process' } | null>(null);
  const [reviewForm, setReviewForm] = useState({ approve: true, notes: '', amount: '' });
  const [processRef, setProcessRef] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const filter = { ...filters, page, pageSize };
      const result = await listRefunds(filter as any);
      setRefunds(result.items);
      setTotal(result.total);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load refunds');
    } finally { setLoading(false); }
  }, [filters, page, pageSize]);

  useEffect(() => { void load(); }, [load]);

  const handleFilterChange = (key: keyof typeof filters, value: string) => {
    setFilters(prev => ({ ...prev, [key]: value }));
    setPage(1);
  };

  const openReviewModal = (refund: Refund) => {
    setReviewForm({ approve: true, notes: '', amount: String(refund.amount) });
    setModal({ refund, action: 'review' });
  };
  const openProcessModal = (refund: Refund) => {
    setProcessRef('');
    setModal({ refund, action: 'process' });
  };
  const closeModal = () => setModal(null);

  const handleReviewSubmit = async () => {
    if (!modal) return;
    try {
      await reviewRefund(modal.refund.id, reviewForm.approve, reviewForm.notes || null, reviewForm.amount ? Number(reviewForm.amount) : null);
      closeModal();
      await load();
    } catch (err) { setError(err instanceof Error ? err.message : 'Failed to review refund'); }
  };

  const handleProcessSubmit = async () => {
    if (!modal) return;
    try {
      await processRefund(modal.refund.id, processRef || null);
      closeModal();
      await load();
    } catch (err) { setError(err instanceof Error ? err.message : 'Failed to process refund'); }
  };

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <section className="dashboard-page admin-refunds-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Refund Management</h1>
          <p>Review, process, and track student refund requests and payment reversals across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => void load()}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      <section className="dashboard-kpi-grid" aria-label="Refund metrics">
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><RotateCcw size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{total}</span>
          <span className="dashboard-kpi-label">Total Refunds</span>
          <span className="dashboard-kpi-supporting">All requests</span>
        </div>
      </section>

      <section className="dashboard-section" aria-labelledby="refunds-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="refunds-title">Refund Requests</h2>
          {total > 0 && <span className="dashboard-section-count">{total}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" value={filters.invoiceId} onChange={e => handleFilterChange('invoiceId', e.target.value)} placeholder="Filter by invoice" />
          <select className="admin-filter-select" value={filters.status} onChange={e => handleFilterChange('status', e.target.value)}>
            <option value="">All statuses</option>
            <option value="Requested">Requested</option>
            <option value="UnderReview">Under Review</option>
            <option value="Approved">Approved</option>
            <option value="Rejected">Rejected</option>
            <option value="Processed">Processed</option>
            <option value="Failed">Failed</option>
          </select>
          <select className="admin-filter-select" value={filters.type} onChange={e => handleFilterChange('type', e.target.value)}>
            <option value="">All types</option>
            <option value="Full">Full</option>
            <option value="Partial">Partial</option>
          </select>
          <input className="admin-search-input" type="date" value={filters.fromDate} onChange={e => handleFilterChange('fromDate', e.target.value)} />
          <input className="admin-search-input" type="date" value={filters.toDate} onChange={e => handleFilterChange('toDate', e.target.value)} />
        </div>

        {loading ? (
          <div className="catalog-loading">Loading…</div>
        ) : refunds.length > 0 ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>Refund ID</th><th>Invoice</th><th>Student</th><th>Type</th><th>Reason</th>
                    <th>Amount</th><th>Status</th><th>Requested</th><th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {refunds.map((refund) => (
                    <tr key={refund.id}>
                      <td><code>{refund.id.slice(0, 8)}…</code></td>
                      <td>{refund.invoice?.invoiceNumber ?? '—'}</td>
                      <td>{refund.requestedBy ? `${refund.requestedBy.firstName} ${refund.requestedBy.lastName}` : '—'}</td>
                      <td>{refund.type}</td>
                      <td>{reasonLabel(refund.reason)}</td>
                      <td>{formatCurrency(refund.amount, refund.currency)}</td>
                      <td><span className="admin-status-badge">{refund.status}</span></td>
                      <td>{formatDate(refund.requestedAtUtc)}</td>
                      <td>
                        <div className="admin-row-actions">
                          {(refund.status === 'Requested' || refund.status === 'UnderReview') && (
                            <button className="text-link" type="button" onClick={() => openReviewModal(refund)}>Review</button>
                          )}
                          {refund.status === 'Approved' && (
                            <button className="text-link" type="button" onClick={() => openProcessModal(refund)}>Process</button>
                          )}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {total > pageSize && (
              <nav className="admin-user-pagination" aria-label="Refunds">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
                <span>Page {page} of {totalPages}</span>
                <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No refunds found</h3>
            <p>Try changing your filters.</p>
          </div>
        )}
      </section>

      {modal && (
        <div className="modal-overlay" role="dialog" aria-modal="true" onClick={closeModal}>
          <div className="modal" onClick={e => e.stopPropagation()}>
            <header className="modal-header">
              <h3>{modal.action === 'review' ? 'Review Refund' : 'Process Refund'}</h3>
              <button className="modal-close" onClick={closeModal} aria-label="Close">×</button>
            </header>
            <div className="modal-body">
              <p><strong>Invoice:</strong> {modal.refund.invoice?.invoiceNumber ?? '—'}</p>
              <p><strong>Amount:</strong> {formatCurrency(modal.refund.amount, modal.refund.currency)}</p>
              <p><strong>Reason:</strong> {reasonLabel(modal.refund.reason)}</p>
              {modal.refund.reasonNotes && <p><strong>Notes:</strong> {modal.refund.reasonNotes}</p>}

              {modal.action === 'review' && (
                <>
                  <div className="admin-form-grid" style={{ marginTop: 8 }}>
                    <label className="admin-checkbox-field">
                      <input type="radio" name="decision" checked={reviewForm.approve} onChange={() => setReviewForm({ ...reviewForm, approve: true })} />
                      Approve
                    </label>
                    <label className="admin-checkbox-field">
                      <input type="radio" name="decision" checked={!reviewForm.approve} onChange={() => setReviewForm({ ...reviewForm, approve: false })} />
                      Reject
                    </label>
                    {reviewForm.approve && (
                      <label className="admin-field">Approved Amount
                        <input type="number" step="0.01" value={reviewForm.amount} onChange={e => setReviewForm({ ...reviewForm, amount: e.target.value })} />
                      </label>
                    )}
                    <label className="admin-field span-2">Review Notes
                      <textarea value={reviewForm.notes} onChange={e => setReviewForm({ ...reviewForm, notes: e.target.value })} rows={3} />
                    </label>
                  </div>
                  <div className="modal-actions" style={{ marginTop: 12 }}>
                    <button className="button button-outline" type="button" onClick={closeModal}>Cancel</button>
                    <button className="button button-primary" type="button" onClick={handleReviewSubmit}>
                      {reviewForm.approve ? 'Approve' : 'Reject'}
                    </button>
                  </div>
                </>
              )}

              {modal.action === 'process' && (
                <>
                  <div className="admin-form-grid" style={{ marginTop: 8 }}>
                    <label className="admin-field span-2">Payment Reference (optional)
                      <input type="text" value={processRef} onChange={e => setProcessRef(e.target.value)} placeholder="External refund ID" />
                    </label>
                  </div>
                  <div className="modal-actions" style={{ marginTop: 12 }}>
                    <button className="button button-outline" type="button" onClick={closeModal}>Cancel</button>
                    <button className="button button-primary" type="button" onClick={handleProcessSubmit}>Process Refund</button>
                  </div>
                </>
              )}
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
