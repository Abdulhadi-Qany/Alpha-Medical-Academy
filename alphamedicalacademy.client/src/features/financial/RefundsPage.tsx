import { useCallback, useEffect, useState } from 'react';
import './financial.css';
import { listRefunds, reviewRefund, processRefund } from './financialApi';
import type { Refund, RefundStatus, RefundType, RefundReason } from './financialApi';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}

function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString();
}

function statusClass(status: RefundStatus): string {
  const map: Record<string, string> = {
    Requested: 'status-pending',
    UnderReview: 'status-pending',
    Approved: 'status-approved',
    Rejected: 'status-rejected',
    Processed: 'status-processed',
    Failed: 'status-failed',
  };
  return map[status] ?? '';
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
    invoiceId: '',
    studentId: '',
    status: '' as RefundStatus | '',
    type: '' as RefundType | '',
    fromDate: '',
    toDate: '',
  });
  const [modal, setModal] = useState<{ refund: Refund; action: 'review' | 'process' } | null>(null);
  const [reviewForm, setReviewForm] = useState({ approve: true, notes: '', amount: '' });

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
    } finally {
      setLoading(false);
    }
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
    setModal({ refund, action: 'process' });
  };

  const closeModal = () => setModal(null);

  const handleReviewSubmit = async () => {
    if (!modal) return;
    try {
      await reviewRefund(modal.refund.id, reviewForm.approve, reviewForm.notes || null, reviewForm.amount ? Number(reviewForm.amount) : null);
      closeModal();
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to review refund');
    }
  };

  const handleProcessSubmit = async (paymentReference: string) => {
    if (!modal) return;
    try {
      await processRefund(modal.refund.id, paymentReference || null);
      closeModal();
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to process refund');
    }
  };

  return (
    <main className="checkout-page">
      <div className="eyebrow">Finance</div>
      <h1>Refund Management</h1>
      <p className="admin-lead">Review, approve, reject, and process refund requests.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="financial-filters">
        <div className="filter-group">
          <label>Invoice ID</label>
          <input value={filters.invoiceId} onChange={e => handleFilterChange('invoiceId', e.target.value)} placeholder="Filter by invoice" />
        </div>
        <div className="filter-group">
          <label>Status</label>
          <select value={filters.status} onChange={e => handleFilterChange('status', e.target.value)}>
            <option value="">All</option>
            <option value="Requested">Requested</option>
            <option value="UnderReview">Under Review</option>
            <option value="Approved">Approved</option>
            <option value="Rejected">Rejected</option>
            <option value="Processed">Processed</option>
            <option value="Failed">Failed</option>
          </select>
        </div>
        <div className="filter-group">
          <label>Type</label>
          <select value={filters.type} onChange={e => handleFilterChange('type', e.target.value)}>
            <option value="">All</option>
            <option value="Full">Full</option>
            <option value="Partial">Partial</option>
          </select>
        </div>
        <div className="filter-group">
          <label>From</label>
          <input type="date" value={filters.fromDate} onChange={e => handleFilterChange('fromDate', e.target.value)} />
        </div>
        <div className="filter-group">
          <label>To</label>
          <input type="date" value={filters.toDate} onChange={e => handleFilterChange('toDate', e.target.value)} />
        </div>
      </div>

      {loading && <div className="financial-empty">Loading…</div>}
      {!loading && refunds.length === 0 && <div className="financial-empty">No refunds found.</div>}

      <table className="financial-table">
        <thead>
          <tr>
            <th>Refund ID</th>
            <th>Invoice</th>
            <th>Student</th>
            <th>Type</th>
            <th>Reason</th>
            <th>Amount</th>
            <th>Status</th>
            <th>Requested</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          {refunds.map((refund) => (
            <tr key={refund.id}>
              <td><code>{refund.id.slice(0, 8)}…</code></td>
              <td>{refund.invoice?.invoiceNumber ?? '—'}</td>
              <td>{refund.requestedBy ? `${refund.requestedBy.firstName} {refund.requestedBy.lastName}` : '—'}</td>
              <td>{refund.type}</td>
              <td>{reasonLabel(refund.reason)}</td>
              <td>{formatCurrency(refund.amount, refund.currency)}</td>
              <td><span className={`financial-table status-badge ${statusClass(refund.status)}`}>{refund.status}</span></td>
              <td>{formatDate(refund.requestedAtUtc)}</td>
              <td>
                <div className="financial-actions">
                  {(refund.status === 'Requested' || refund.status === 'UnderReview') && (
                    <button className="button button-primary" type="button" onClick={() => openReviewModal(refund)}>Review</button>
                  )}
                  {refund.status === 'Approved' && (
                    <button className="button button-primary" type="button" onClick={() => openProcessModal(refund)}>Process</button>
                  )}
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      <div className="financial-toolbar">
        <span>Total: {total} refunds</span>
        <div style={{ display: 'flex', gap: '0.5rem' }}>
          <button className="button button-outline" type="button" disabled={page <= 1} onClick={() => setPage(p => p - 1)}>Previous</button>
          <button className="button button-outline" type="button" disabled={page * pageSize >= total} onClick={() => setPage(p => p + 1)}>Next</button>
        </div>
      </div>

      {modal && (
        <div className="refund-modal-overlay" onClick={closeModal}>
          <div className="refund-modal" onClick={e => e.stopPropagation()}>
            <h3>{modal.action === 'review' ? 'Review Refund' : 'Process Refund'}</h3>
            <p><strong>Invoice:</strong> {modal.refund.invoice?.invoiceNumber ?? '—'}</p>
            <p><strong>Amount:</strong> {formatCurrency(modal.refund.amount, modal.refund.currency)}</p>
            <p><strong>Reason:</strong> {reasonLabel(modal.refund.reason)}</p>
            {modal.refund.reasonNotes && <p><strong>Notes:</strong> {modal.refund.reasonNotes}</p>}

            {modal.action === 'review' && (
              <>
                <div className="field">
                  <label>
                    <input type="radio" name="decision" checked={reviewForm.approve} onChange={() => setReviewForm({ ...reviewForm, approve: true })} />
                    Approve
                  </label>
                  <label style={{ marginLeft: '1rem' }}>
                    <input type="radio" name="decision" checked={!reviewForm.approve} onChange={() => setReviewForm({ ...reviewForm, approve: false })} />
                    Reject
                  </label>
                </div>
                {reviewForm.approve && (
                  <div className="field">
                    <label>Approved Amount
                      <input type="number" step="0.01" value={reviewForm.amount} onChange={e => setReviewForm({ ...reviewForm, amount: e.target.value })} />
                    </label>
                  </div>
                )}
                <div className="field">
                  <label>Review Notes
                    <textarea value={reviewForm.notes} onChange={e => setReviewForm({ ...reviewForm, notes: e.target.value })} rows={3} />
                  </label>
                </div>
                <div className="modal-actions">
                  <button className="button button-outline" type="button" onClick={closeModal}>Cancel</button>
                  <button className="button button-primary" type="button" onClick={handleReviewSubmit}>
                    {reviewForm.approve ? 'Approve' : 'Reject'}
                  </button>
                </div>
              </>
            )}

            {modal.action === 'process' && (
              <>
                <div className="field">
                  <label>Payment Reference (optional)
                    <input type="text" placeholder="External refund ID" />
                  </label>
                </div>
                <div className="modal-actions">
                  <button className="button button-outline" type="button" onClick={closeModal}>Cancel</button>
                  <button className="button button-primary" type="button" onClick={() => handleProcessSubmit('')}>Process Refund</button>
                </div>
              </>
            )}
          </div>
        </div>
      )}
    </main>
  );
}