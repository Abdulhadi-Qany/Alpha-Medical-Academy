import { useCallback, useEffect, useState } from 'react';
import './financial.css';
import { listInvoices, requestRefund, listMyRefunds } from './financialApi';
import type { Invoice, InvoiceStatus, Refund, RefundStatus, RefundType, RefundReason } from './financialApi';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}

function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString();
}

function statusClass(status: RefundStatus | InvoiceStatus): string {
  const map: Record<string, string> = {
    Requested: 'status-pending',
    UnderReview: 'status-pending',
    Approved: 'status-approved',
    Rejected: 'status-rejected',
    Processed: 'status-processed',
    Failed: 'status-failed',
    Paid: 'status-paid',
    Issued: 'status-issued',
    Draft: 'status-draft',
    Overdue: 'status-overdue',
    Refunded: 'status-refunded',
    PartiallyRefunded: 'status-partial',
    PartiallyPaid: 'status-partial',
    Cancelled: 'status-cancelled',
  };
  return map[status] ?? '';
}

function reasonLabel(reason: RefundReason): string {
  return reason.replace(/([A-Z])/g, ' $1').trim();
}

export function StudentRefundsPage() {
  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [myRefunds, setMyRefunds] = useState<Refund[]>([]);
  const [loadingInvoices, setLoadingInvoices] = useState(true);
  const [loadingRefunds, setLoadingRefunds] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [modal, setModal] = useState<{ invoice: Invoice; type: 'full' | 'partial' } | null>(null);
  const [requestForm, setRequestForm] = useState({
    type: 'Full' as RefundType,
    reason: 'CourseNotStarted' as RefundReason,
    reasonNotes: '',
    amount: '',
    lineAmounts: {} as Record<string, number>,
  });
  const [busy, setBusy] = useState(false);

  const loadInvoices = useCallback(async () => {
    setLoadingInvoices(true);
    try {
      const result = await listInvoices({ status: 'Paid', pageSize: 100 });
      setInvoices(result.items);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load invoices');
    } finally {
      setLoadingInvoices(false);
    }
  }, []);

  const loadMyRefunds = useCallback(async () => {
    setLoadingRefunds(true);
    try {
      const result = await listMyRefunds({ pageSize: 50 });
      setMyRefunds(result.items);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load refunds');
    } finally {
      setLoadingRefunds(false);
    }
  }, []);

  useEffect(() => {
    void loadInvoices();
    void loadMyRefunds();
  }, [loadInvoices, loadMyRefunds]);

  const openRequestModal = (invoice: Invoice, type: 'full' | 'partial') => {
    setRequestForm({
      type: type === 'full' ? 'Full' : 'Partial',
      reason: 'CourseNotStarted',
      reasonNotes: '',
      amount: type === 'full' ? String(invoice.totalAmount - invoice.refundedAmount) : '',
      lineAmounts: {},
    });
    setModal({ invoice, type });
  };

  const closeModal = () => setModal(null);

  const handleSubmit = async () => {
    if (!modal) return;
    setBusy(true);
    setError(null);
    setSuccess(null);
    try {
      const amount = requestForm.type === 'Partial' && requestForm.amount ? Number(requestForm.amount) : undefined;
      if (requestForm.type === 'Partial' && (!amount || amount <= 0)) {
        throw new Error('Please enter a valid refund amount');
      }
      const lineAmounts = requestForm.type === 'Partial' && Object.keys(requestForm.lineAmounts).length > 0
        ? requestForm.lineAmounts
        : undefined;

      await requestRefund({
        invoiceId: modal.invoice.id,
        type: requestForm.type,
        reason: requestForm.reason,
        reasonNotes: requestForm.reasonNotes || null,
        amount,
        lineAmounts,
      });
      setSuccess('Refund request submitted successfully.');
      closeModal();
      await loadMyRefunds();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to submit refund request');
    } finally {
      setBusy(false);
    }
  };

  const handleLineAmountChange = (lineId: string, value: string) => {
    setRequestForm(prev => ({
      ...prev,
      lineAmounts: { ...prev.lineAmounts, [lineId]: value ? Number(value) : 0 }
    }));
  };

  const refundableAmount = modal?.invoice.totalAmount ?? 0;
  const alreadyRefunded = modal?.invoice.refundedAmount ?? 0;
  const maxRefundable = refundableAmount - alreadyRefunded;

  return (
    <main className="checkout-page">
      <div className="eyebrow">Financial Support</div>
      <h1>Refund Requests</h1>
      <p className="admin-lead">Request refunds for eligible purchases and track your refund history.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <section style={{ marginBottom: '2rem' }}>
        <h2>Refund History</h2>
        {loadingRefunds ? <div className="financial-empty">Loading…</div> :
        myRefunds.length === 0 ? <div className="financial-empty">No refund requests yet.</div> : (
          <table className="financial-table">
            <thead>
              <tr>
                <th>Refund ID</th>
                <th>Invoice</th>
                <th>Type</th>
                <th>Reason</th>
                <th>Amount</th>
                <th>Status</th>
                <th>Requested</th>
              </tr>
            </thead>
            <tbody>
              {myRefunds.map((refund) => (
                <tr key={refund.id}>
                  <td><code>{refund.id.slice(0, 8)}…</code></td>
                  <td>{refund.invoice?.invoiceNumber ?? '—'}</td>
                  <td>{refund.type}</td>
                  <td>{reasonLabel(refund.reason)}</td>
                  <td>{formatCurrency(refund.amount, refund.currency)}</td>
                  <td><span className={`financial-table status-badge ${statusClass(refund.status)}`}>{refund.status}</span></td>
                  <td>{formatDate(refund.requestedAtUtc)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>

      <section>
        <h2>Request a Refund</h2>
        <p className="admin-lead">Select a paid invoice to request a full or partial refund.</p>
        {loadingInvoices ? <div className="financial-empty">Loading invoices…</div> :
        invoices.length === 0 ? <div className="financial-empty">No paid invoices eligible for refund.</div> : (
          <table className="financial-table">
            <thead>
              <tr>
                <th>Invoice #</th>
                <th>Date</th>
                <th>Items</th>
                <th>Total</th>
                <th>Refunded</th>
                <th>Available</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {invoices.map((invoice) => {
                const available = invoice.totalAmount - invoice.refundedAmount;
                return (
                  <tr key={invoice.id}>
                    <td><strong>{invoice.invoiceNumber}</strong></td>
                    <td>{formatDate(invoice.invoiceDateUtc)}</td>
                    <td>
                      {invoice.lines.map((line, i) => (
                        <div key={i} style={{ fontSize: '0.875rem' }}>
                          {line.description} × {line.quantity}
                        </div>
                      ))}
                    </td>
                    <td>{formatCurrency(invoice.totalAmount, invoice.currency)}</td>
                    <td>{formatCurrency(invoice.refundedAmount, invoice.currency)}</td>
                    <td><strong>{formatCurrency(available, invoice.currency)}</strong></td>
                    <td>
                      <div className="financial-actions">
                        {available > 0 && (
                          <>
                            <button
                              className="button button-primary"
                              type="button"
                              disabled={busy}
                              onClick={() => openRequestModal(invoice, 'full')}
                            >
                              Full Refund
                            </button>
                            <button
                              className="button button-outline"
                              type="button"
                              disabled={busy}
                              onClick={() => openRequestModal(invoice, 'partial')}
                            >
                              Partial Refund
                            </button>
                          </>
                        )}
                        {available <= 0 && <span className="status-badge status-refunded">Fully Refunded</span>}
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        )}
      </section>

      {modal && (
        <div className="refund-modal-overlay" onClick={closeModal}>
          <div className="refund-modal" onClick={e => e.stopPropagation()}>
            <h3>{modal.type === 'full' ? 'Request Full Refund' : 'Request Partial Refund'}</h3>
            <p><strong>Invoice:</strong> {modal.invoice.invoiceNumber}</p>
            <p><strong>Date:</strong> {formatDate(modal.invoice.invoiceDateUtc)}</p>
            <p><strong>Total:</strong> {formatCurrency(modal.invoice.totalAmount, modal.invoice.currency)}</p>
            <p><strong>Already Refunded:</strong> {formatCurrency(modal.invoice.refundedAmount, modal.invoice.currency)}</p>
            <p><strong>Maximum Refundable:</strong> {formatCurrency(maxRefundable, modal.invoice.currency)}</p>

            <div className="field">
              <label>Refund Type
                <select
                  value={requestForm.type}
                  onChange={e => setRequestForm({ ...requestForm, type: e.target.value as RefundType })}
                  disabled={busy}
                >
                  <option value="Full">Full Refund</option>
                  <option value="Partial">Partial Refund</option>
                </select>
              </label>
            </div>

            {requestForm.type === 'Partial' && (
              <div className="field">
                <label>Amount
                  <input
                    type="number"
                    step="0.01"
                    min="0.01"
                    max={maxRefundable}
                    value={requestForm.amount}
                    onChange={e => setRequestForm({ ...requestForm, amount: e.target.value })}
                    disabled={busy}
                    placeholder={maxRefundable.toFixed(2)}
                  />
                </label>
                <small>Maximum: {formatCurrency(maxRefundable, modal.invoice.currency)}</small>
              </div>
            )}

            <div className="field">
              <label>Reason
                <select
                  value={requestForm.reason}
                  onChange={e => setRequestForm({ ...requestForm, reason: e.target.value as RefundReason })}
                  disabled={busy}
                >
                  <option value="CourseNotStarted">Course Not Started</option>
                  <option value="Dissatisfaction">Dissatisfaction</option>
                  <option value="TechnicalIssue">Technical Issue</option>
                  <option value="DuplicatePayment">Duplicate Payment</option>
                  <option value="CourseCancelled">Course Cancelled</option>
                  <option value="ScholarshipAdjustment">Scholarship Adjustment</option>
                  <option value="InstitutionalAdjustment">Institutional Adjustment</option>
                  <option value="Other">Other</option>
                </select>
              </label>
            </div>

            <div className="field">
              <label>Additional Notes (optional)
                <textarea
                  rows={3}
                  value={requestForm.reasonNotes}
                  onChange={e => setRequestForm({ ...requestForm, reasonNotes: e.target.value })}
                  disabled={busy}
                  placeholder="Provide any additional context for your refund request..."
                />
              </label>
            </div>

            {requestForm.type === 'Partial' && modal.invoice.lines.length > 0 && (
              <fieldset style={{ marginTop: '1rem', padding: '1rem', border: '1px solid #e2e8f0', borderRadius: '0.5rem' }}>
                <legend>Allocate to Specific Items (optional)</legend>
                <p style={{ fontSize: '0.875rem', color: '#64748b', marginBottom: '0.5rem' }}>
                  Leave blank to distribute proportionally across all items.
                </p>
                {modal.invoice.lines.map((line) => (
                  <div key={line.id} className="field" style={{ marginBottom: '0.5rem' }}>
                    <label>
                      {line.description} (Max: {formatCurrency(line.lineTotal, modal.invoice.currency)})
                      <input
                        type="number"
                        step="0.01"
                        min="0"
                        max={line.lineTotal}
                        value={requestForm.lineAmounts[line.id] ?? ''}
                        onChange={e => handleLineAmountChange(line.id, e.target.value)}
                        disabled={busy}
                        placeholder="0.00"
                        style={{ width: '120px', marginLeft: '0.5rem' }}
                      />
                    </label>
                  </div>
                ))}
              </fieldset>
            )}

            <div className="modal-actions">
              <button className="button button-outline" type="button" onClick={closeModal} disabled={busy}>Cancel</button>
              <button className="button button-primary" type="button" onClick={handleSubmit} disabled={busy}>
                {busy ? 'Submitting…' : 'Submit Request'}
              </button>
            </div>
          </div>
        </div>
      )}
    </main>
  );
}