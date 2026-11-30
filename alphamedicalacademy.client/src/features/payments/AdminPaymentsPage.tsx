import { useCallback, useEffect, useState } from 'react';
import {
  adminConfirm,
  adminList,
  adminRefund,
  exportPayments,
  reconcile
} from './paymentApi';
import type { AdminTransaction, PaymentStatus, ReconcileSummary } from './paymentApi';

const STATUSES: PaymentStatus[] = ['Pending', 'Processing', 'Succeeded', 'Failed', 'Cancelled', 'Refunded', 'PartiallyRefunded'];

export function AdminPaymentsPage() {
  const [items, setItems] = useState<AdminTransaction[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState<PaymentStatus | ''>('');
  const [provider, setProvider] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [summary, setSummary] = useState<ReconcileSummary | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await adminList({ search: search || undefined, status: status || undefined, provider: provider || undefined, page, pageSize });
      setItems(result.items);
      setTotal(result.total);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Payments could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, [search, status, provider, page, pageSize]);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => { reconcile().then(setSummary).catch(() => setSummary(null)); }, []);

  async function handleConfirm(transaction: AdminTransaction) {
    if (!window.confirm(`Manually confirm ${transaction.transactionNumber} as succeeded?`)) return;
    try {
      await adminConfirm(transaction.id);
      await load();
      setSummary(await reconcile());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Confirmation failed.');
    }
  }

  async function handleRefund(transaction: AdminTransaction) {
    const reason = window.prompt(`Refund ${transaction.transactionNumber}. Enter a reason (blank = full refund):`, 'Refund');
    if (reason === null) return;
    try {
      await adminRefund(transaction.id, null, reason);
      await load();
      setSummary(await reconcile());
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Refund failed.');
    }
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <main className="admin-page certificate-admin-page">
      <div className="eyebrow">Payments</div>
      <h1>Transaction management</h1>
      <p className="admin-lead">Search, filter, reconcile, confirm, refund and export payment transactions.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      {summary && (
        <div className="gradebook-summary">
          <div><span>Total volume</span><strong>{summary.totalAmount.toFixed(2)}</strong></div>
          <div><span>Refunded</span><strong>{summary.refundedAmount.toFixed(2)}</strong></div>
          <div><span>Pending webhooks</span><strong>{summary.pendingWebhooks}</strong></div>
          <div><span>Statuses</span><strong>{summary.byStatus.length}</strong></div>
        </div>
      )}

      <div className="certificate-filters">
        <input placeholder="Search transaction, order, reference or student" value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} />
        <select value={status} onChange={(e) => { setStatus(e.target.value as PaymentStatus | ''); setPage(1); }}>
          <option value="">All statuses</option>
          {STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
        </select>
        <input placeholder="Provider" value={provider} onChange={(e) => { setProvider(e.target.value); setPage(1); }} />
        <button className="button button-outline" type="button" onClick={() => exportPayments().catch((err) => setError(err instanceof Error ? err.message : 'Export failed.'))}>Export CSV</button>
      </div>

      {loading ? <div className="catalog-loading" role="status">Loading payments…</div> : (
        <table className="gradebook-table">
          <thead>
            <tr><th>Transaction</th><th>Order</th><th>Student</th><th>Provider</th><th>Amount</th><th>Status</th><th>Date</th><th>Actions</th></tr>
          </thead>
          <tbody>
            {items.map((t) => (
              <tr key={t.id}>
                <td>{t.transactionNumber}</td>
                <td>{t.orderNumber}</td>
                <td>{t.studentName}<br /><small>{t.studentEmail}</small></td>
                <td>{t.provider}</td>
                <td>{t.amount.toFixed(2)} {t.currency}</td>
                <td><span className={statusClass(t.status)}>{t.status}</span></td>
                <td>{formatDate(t.createdAtUtc)}</td>
                <td>
                  <div className="grade-actions">
                    {(t.status === 'Pending' || t.status === 'Processing') && <button className="action-btn" type="button" onClick={() => handleConfirm(t)}>Confirm</button>}
                    {(t.status === 'Succeeded' || t.status === 'PartiallyRefunded') && <button className="action-btn" type="button" onClick={() => handleRefund(t)}>Refund</button>}
                  </div>
                </td>
              </tr>
            ))}
            {items.length === 0 && <tr><td colSpan={8}>No transactions found.</td></tr>}
          </tbody>
        </table>
      )}

      <div className="pagination">
        <button className="button button-outline" type="button" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Previous</button>
        <span>Page {page} of {totalPages} · {total} total</span>
        <button className="button button-outline" type="button" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>Next</button>
      </div>
    </main>
  );
}

function statusClass(status: PaymentStatus): string {
  if (status === 'Succeeded') return 'status-badge status-valid';
  if (status === 'Failed' || status === 'Cancelled') return 'status-badge status-revoked';
  return 'status-badge status-pending';
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short', timeZone: 'UTC' }).format(new Date(value));
}