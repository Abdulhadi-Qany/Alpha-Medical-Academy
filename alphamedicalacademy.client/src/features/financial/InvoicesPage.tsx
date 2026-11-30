import { useCallback, useEffect, useState } from 'react';
import './financial.css';
import { listInvoices, downloadReceipt, updateInvoiceStatus } from './financialApi';
import type { Invoice, InvoiceStatus } from './financialApi';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}

function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString();
}

function statusClass(status: InvoiceStatus): string {
  const map: Record<string, string> = {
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

export function InvoicesPage() {
  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize] = useState(20);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [filters, setFilters] = useState({
    studentId: '',
    organizationId: '',
    status: '' as InvoiceStatus | '',
    fromDate: '',
    toDate: '',
    search: '',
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
    } finally {
      setLoading(false);
    }
  }, [filters, page, pageSize]);

  useEffect(() => { void load(); }, [load]);

  const handleFilterChange = (key: keyof typeof filters, value: string) => {
    setFilters(prev => ({ ...prev, [key]: value }));
    setPage(1);
  };

  const handleStatusChange = async (invoice: Invoice, newStatus: InvoiceStatus) => {
    try {
      await updateInvoiceStatus(invoice.id, newStatus);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update status');
    }
  };

  const handleDownloadReceipt = async (invoice: Invoice) => {
    try {
      const blob = await downloadReceipt(invoice.id);
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `receipt-${invoice.invoiceNumber}.pdf`;
      document.body.appendChild(a);
      a.click();
      a.remove();
      URL.revokeObjectURL(url);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to download receipt');
    }
  };

  return (
    <main className="checkout-page">
      <div className="eyebrow">Finance</div>
      <h1>Invoices</h1>
      <p className="admin-lead">Manage and view all invoices. Download receipts and update statuses.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="financial-filters">
        <div className="filter-group">
          <label>Search</label>
          <input value={filters.search} onChange={e => handleFilterChange('search', e.target.value)} placeholder="Invoice #, student email" />
        </div>
        <div className="filter-group">
          <label>Status</label>
          <select value={filters.status} onChange={e => handleFilterChange('status', e.target.value)}>
            <option value="">All</option>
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
      {!loading && invoices.length === 0 && <div className="financial-empty">No invoices found.</div>}

      <table className="financial-table">
        <thead>
          <tr>
            <th>Invoice #</th>
            <th>Date</th>
            <th>Student / Org</th>
            <th>Status</th>
            <th>Currency</th>
            <th>Total</th>
            <th>Paid</th>
            <th>Refunded</th>
            <th>Actions</th>
          </tr>
        </thead>
        <tbody>
          {invoices.map((invoice) => (
            <tr key={invoice.id}>
              <td><strong>{invoice.invoiceNumber}</strong></td>
              <td>{formatDate(invoice.invoiceDateUtc)}</td>
              <td>
                {invoice.student ? (
                  <>
                    {invoice.student.firstName} {invoice.student.lastName}<br />
                    <small>{invoice.student.email}</small>
                  </>
                ) : invoice.organization ? (
                  invoice.organization.name
                ) : (
                  '—'
                )}
              </td>
              <td><span className={`financial-table status-badge ${statusClass(invoice.status)}`}>{invoice.status}</span></td>
              <td>{invoice.currency}</td>
              <td>{formatCurrency(invoice.totalAmount, invoice.currency)}</td>
              <td>{formatCurrency(invoice.paidAmount, invoice.currency)}</td>
              <td>{formatCurrency(invoice.refundedAmount, invoice.currency)}</td>
              <td>
                <div className="financial-actions">
                  <button className="button button-quiet" type="button" onClick={() => void handleDownloadReceipt(invoice)}>
                    Receipt
                  </button>
                  <select
                    value={invoice.status}
                    onChange={e => void handleStatusChange(invoice, e.target.value as InvoiceStatus)}
                    disabled={invoice.status === 'Paid' || invoice.status === 'Refunded' || invoice.status === 'Cancelled'}
                  >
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

      <div className="financial-toolbar">
        <span>Total: {total} invoices</span>
        <div style={{ display: 'flex', gap: '0.5rem' }}>
          <button className="button button-outline" type="button" disabled={page <= 1} onClick={() => setPage(p => p - 1)}>Previous</button>
          <button className="button button-outline" type="button" disabled={page * pageSize >= total} onClick={() => setPage(p => p + 1)}>Next</button>
        </div>
      </div>
    </main>
  );
}