import { useCallback, useEffect, useState } from 'react';
import { Receipt } from 'lucide-react';
import { listInvoices, downloadReceipt, updateInvoiceStatus } from './financialApi';
import type { Invoice, InvoiceStatus } from './financialApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}
function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString();
}

export function InvoicesPage() {
  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [filters, setFilters] = useState({
    studentId: '', organizationId: '', status: '' as InvoiceStatus | '',
    fromDate: '', toDate: '', search: '',
  });

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const filter = { ...filters, page, pageSize };
      const result = await listInvoices(filter as any);
      setInvoices(result.items);
      setTotal(result.total);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load invoices');
    } finally { setLoading(false); }
  }, [filters, page, pageSize]);

  useEffect(() => { void load(); }, [load]);

  const handleFilterChange = (key: keyof typeof filters, value: string) => {
    setFilters(prev => ({ ...prev, [key]: value }));
    setPage(1);
  };

  const handleStatusChange = async (invoice: Invoice, newStatus: InvoiceStatus) => {
    try { await updateInvoiceStatus(invoice.id, newStatus); await load(); }
    catch (err) { setError(err instanceof Error ? err.message : 'Failed to update status'); }
  };

  const handleDownloadReceipt = async (invoice: Invoice) => {
    try {
      const blob = await downloadReceipt(invoice.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url; a.download = `receipt-${invoice.invoiceNumber}.pdf`;
      document.body.appendChild(a); a.click(); a.remove();
      URL.revokeObjectURL(url);
    } catch (err) { setError(err instanceof Error ? err.message : 'Failed to download receipt'); }
  };

  const totalPages = Math.max(1, Math.ceil(total / pageSize));

  return (
    <section className="dashboard-page admin-invoices-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Invoices</h1>
          <p>Manage platform invoices, payment documentation, billing records, and financial transactions across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => void load()}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      <section className="dashboard-kpi-grid" aria-label="Invoice metrics">
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><Receipt size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{total}</span>
          <span className="dashboard-kpi-label">Total Invoices</span>
          <span className="dashboard-kpi-supporting">All invoices</span>
        </div>
      </section>

      <section className="dashboard-section" aria-labelledby="invoices-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="invoices-title">All Invoices</h2>
          {total > 0 && <span className="dashboard-section-count">{total}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" value={filters.search} onChange={e => handleFilterChange('search', e.target.value)} placeholder="Invoice #, student email" />
          <select className="admin-filter-select" value={filters.status} onChange={e => handleFilterChange('status', e.target.value)}>
            <option value="">All statuses</option>
            <option value="Draft">Draft</option>
            <option value="Issued">Issued</option>
            <option value="Paid">Paid</option>
            <option value="PartiallyPaid">Partially Paid</option>
            <option value="Overdue">Overdue</option>
            <option value="Cancelled">Cancelled</option>
            <option value="Refunded">Refunded</option>
            <option value="PartiallyRefunded">Partially Refunded</option>
          </select>
          <input className="admin-search-input" type="date" value={filters.fromDate} onChange={e => handleFilterChange('fromDate', e.target.value)} />
          <input className="admin-search-input" type="date" value={filters.toDate} onChange={e => handleFilterChange('toDate', e.target.value)} />
        </div>

        {loading ? (
          <div className="catalog-loading">Loading…</div>
        ) : invoices.length > 0 ? (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead>
                  <tr>
                    <th>Invoice #</th><th>Date</th><th>Student / Org</th><th>Status</th><th>Currency</th>
                    <th>Total</th><th>Paid</th><th>Refunded</th><th>Actions</th>
                  </tr>
                </thead>
                <tbody>
                  {invoices.map((invoice) => (
                    <tr key={invoice.id}>
                      <td><strong>{invoice.invoiceNumber}</strong></td>
                      <td>{formatDate(invoice.invoiceDateUtc)}</td>
                      <td>
                        {invoice.student ? (
                          <>{invoice.student.firstName} {invoice.student.lastName}<br /><small>{invoice.student.email}</small></>
                        ) : invoice.organization ? invoice.organization.name : '—'}
                      </td>
                      <td><span className="admin-status-badge">{invoice.status}</span></td>
                      <td>{invoice.currency}</td>
                      <td>{formatCurrency(invoice.totalAmount, invoice.currency)}</td>
                      <td>{formatCurrency(invoice.paidAmount, invoice.currency)}</td>
                      <td>{formatCurrency(invoice.refundedAmount, invoice.currency)}</td>
                      <td>
                        <div className="admin-row-actions">
                          <button className="text-link" type="button" onClick={() => void handleDownloadReceipt(invoice)}>Receipt</button>
                          <select value={invoice.status}
                            onChange={e => void handleStatusChange(invoice, e.target.value as InvoiceStatus)}
                            disabled={invoice.status === 'Paid' || invoice.status === 'Refunded' || invoice.status === 'Cancelled'}>
                            <option value="Draft">Draft</option>
                            <option value="Issued">Issued</option>
                            <option value="Paid">Paid</option>
                            <option value="PartiallyPaid">Partially Paid</option>
                            <option value="Overdue">Overdue</option>
                            <option value="Cancelled">Cancelled</option>
                            <option value="Refunded">Refunded</option>
                            <option value="PartiallyRefunded">Partially Refunded</option>
                          </select>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {total > pageSize && (
              <nav className="admin-user-pagination" aria-label="Invoices">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
                <span>Page {page} of {totalPages}</span>
                <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No invoices found</h3>
            <p>Try changing your filters.</p>
          </div>
        )}
      </section>
    </section>
  );
}
