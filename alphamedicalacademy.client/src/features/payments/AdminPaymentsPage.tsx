import { useCallback, useEffect, useState } from 'react';
import { CreditCard } from 'lucide-react';
import {
  adminConfirm,
  adminList,
  adminRefund,
  exportPayments,
  reconcile
} from './paymentApi';
import type { AdminTransaction, PaymentStatus, ReconcileSummary } from './paymentApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

const STATUSES: PaymentStatus[] = ['Pending', 'Processing', 'Succeeded', 'Failed', 'Cancelled', 'Refunded', 'PartiallyRefunded'];

export function AdminPaymentsPage() {
  const [items, setItems] = useState<AdminTransaction[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [status, setStatus] = useState<PaymentStatus | ''>('');
  const [provider, setProvider] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [summary, setSummary] = useState<ReconcileSummary | null>(null);

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await adminList({ search: debouncedSearch || undefined, status: status || undefined, provider: provider || undefined, page, pageSize });
      setItems(result.items);
      setTotal(result.total);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Payments could not be loaded.');
    } finally { setLoading(false); }
  }, [debouncedSearch, status, provider, page, pageSize]);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => { reconcile().then(setSummary).catch(() => setSummary(null)); }, []);

  async function handleConfirm(transaction: AdminTransaction) {
    if (!window.confirm(`Manually confirm ${transaction.transactionNumber} as succeeded?`)) return;
    try {
      await adminConfirm(transaction.id);
      await load();
      setSummary(await reconcile());
    } catch (err) { setError(err instanceof Error ? err.message : 'Confirmation failed.'); }
  }

  async function handleRefund(transaction: AdminTransaction) {
    const reason = window.prompt(`Refund ${transaction.transactionNumber}. Enter a reason (blank = full refund):`, 'Refund');
    if (reason === null) return;
    try {
      await adminRefund(transaction.id, null, reason);
      await load();
      setSummary(await reconcile());
    } catch (err) { setError(err instanceof Error ? err.message : 'Refund failed.'); }
  }

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <section className="dashboard-page admin-payments-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Payments Management</h1>
          <p>Monitor, review, and manage student payments and transaction activity across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => exportPayments().catch((err) => setError(err instanceof Error ? err.message : 'Export failed.'))}>Export CSV</button>
          <button className="button button-outline" type="button" onClick={() => { load(); reconcile().then(setSummary).catch(() => {}); }}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      {summary && (
        <section className="dashboard-kpi-grid" aria-label="Payment metrics">
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CreditCard size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.totalAmount.toFixed(2)}</span>
            <span className="dashboard-kpi-label">Total Volume</span>
            <span className="dashboard-kpi-supporting">All transactions</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CreditCard size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.refundedAmount.toFixed(2)}</span>
            <span className="dashboard-kpi-label">Refunded</span>
            <span className="dashboard-kpi-supporting">Refunded amount</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CreditCard size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{summary.pendingWebhooks}</span>
            <span className="dashboard-kpi-label">Pending Webhooks</span>
            <span className="dashboard-kpi-supporting">Pending</span>
          </div>
          <div className="dashboard-kpi-card">
            <span className="dashboard-kpi-icon"><CreditCard size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{total}</span>
            <span className="dashboard-kpi-label">Transactions</span>
            <span className="dashboard-kpi-supporting">Total count</span>
          </div>
        </section>
      )}

      <section className="dashboard-section" aria-labelledby="payments-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="payments-title">Transactions</h2>
          {total > 0 && <span className="dashboard-section-count">{total}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Search transaction, order, reference or student" value={search} onChange={(e) => setSearch(e.target.value)} />
          <select className="admin-filter-select" value={status} onChange={(e) => { setStatus(e.target.value as PaymentStatus | ''); setPage(1); }}>
            <option value="">All statuses</option>
            {STATUSES.map((s) => <option key={s} value={s}>{s}</option>)}
          </select>
          <input className="admin-search-input" placeholder="Provider" value={provider} onChange={(e) => { setProvider(e.target.value); setPage(1); }} />
        </div>

        {loading ? (
          <div className="catalog-loading">Loading payments…</div>
        ) : items.length > 0 ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr><th>Transaction</th><th>Order</th><th>Student</th><th>Provider</th><th>Amount</th><th>Status</th><th>Date</th><th>Actions</th></tr>
                </thead>
                <tbody>
                  {items.map((t) => (
                    <tr key={t.id}>
                      <td><strong>{t.transactionNumber}</strong></td>
                      <td>{t.orderNumber}</td>
                      <td>{t.studentName}<br /><small>{t.studentEmail}</small></td>
                      <td>{t.provider}</td>
                      <td>{t.amount.toFixed(2)} {t.currency}</td>
                      <td><span className="admin-status-badge">{t.status}</span></td>
                      <td>{new Date(t.createdAtUtc).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })}</td>
                      <td>
                        <div className="admin-row-actions">
                          {(t.status === 'Pending' || t.status === 'Processing') && <button className="text-link" type="button" onClick={() => handleConfirm(t)}>Confirm</button>}
                          {(t.status === 'Succeeded' || t.status === 'PartiallyRefunded') && <button className="text-link" type="button" onClick={() => handleRefund(t)}>Refund</button>}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {total > pageSize && (
              <nav className="admin-user-pagination" aria-label="Payments">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
                <span>Page {page} of {totalPages}</span>
                <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No transactions found</h3>
            <p>Try changing your filters.</p>
          </div>
        )}
      </section>
    </section>
  );
}
