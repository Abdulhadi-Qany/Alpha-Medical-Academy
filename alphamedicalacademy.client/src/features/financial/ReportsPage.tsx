import { useCallback, useEffect, useState } from 'react';
import './financial.css';
import { getFinancialReport, exportFinancialReportCsv, exportFinancialReportExcel, exportFinancialReportPdf } from './financialApi';
import type { FinancialReportFilter, Invoice } from './financialApi';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}

function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString();
}

function statusClass(status: string): string {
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

export function ReportsPage() {
  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [filters, setFilters] = useState<FinancialReportFilter>({
    studentId: '',
    organizationId: '',
    courseId: '',
    paymentMethod: '',
    status: '',
    fromDate: '',
    toDate: '',
    search: '',
  });
  const [generatedAt, setGeneratedAt] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await getFinancialReport(filters);
      setInvoices(result.invoices);
      setGeneratedAt(result.generatedAt);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load report');
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => { void load(); }, [load]);

  const handleFilterChange = (key: keyof FinancialReportFilter, value: string) => {
    setFilters(prev => ({ ...prev, [key]: value }));
  };

  const handleExport = async (format: 'csv' | 'excel' | 'pdf') => {
    try {
      let blob: Blob;
      if (format === 'csv') blob = await exportFinancialReportCsv(filters);
      else if (format === 'excel') blob = await exportFinancialReportExcel(filters);
      else blob = await exportFinancialReportPdf(filters);

      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `financial-report-${new Date().toISOString().slice(0, 10)}.${format === 'excel' ? 'xlsx' : format}`;
      document.body.appendChild(a);
      a.click();
      a.remove();
      URL.revokeObjectURL(url);
    } catch (err) {
      setError(err instanceof Error ? err.message : `Failed to export ${format.toUpperCase()}`);
    }
  };

  const totals = invoices.reduce(
    (acc, inv) => ({
      subtotal: acc.subtotal + inv.subtotal,
      discount: acc.discount + inv.discountAmount,
      tax: acc.tax + inv.taxAmount,
      total: acc.total + inv.totalAmount,
      paid: acc.paid + inv.paidAmount,
      refunded: acc.refunded + inv.refundedAmount,
    }),
    { subtotal: 0, discount: 0, tax: 0, total: 0, paid: 0, refunded: 0 }
  );

  return (
    <main className="checkout-page">
      <div className="eyebrow">Finance</div>
      <h1>Financial Reports</h1>
      <p className="admin-lead">Filter, view, and export financial data. Supports CSV, Excel, and PDF exports.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="financial-filters">
        <div className="filter-group">
          <label>Search</label>
          <input value={filters.search ?? ''} onChange={e => handleFilterChange('search', e.target.value)} placeholder="Invoice #, student email" />
        </div>
        <div className="filter-group">
          <label>Student ID</label>
          <input value={filters.studentId ?? ''} onChange={e => handleFilterChange('studentId', e.target.value)} placeholder="Filter by student" />
        </div>
        <div className="filter-group">
          <label>Course ID</label>
          <input value={filters.courseId ?? ''} onChange={e => handleFilterChange('courseId', e.target.value)} placeholder="Filter by course" />
        </div>
        <div className="filter-group">
          <label>Status</label>
          <select value={filters.status ?? ''} onChange={e => handleFilterChange('status', e.target.value)}>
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
          <input type="date" value={filters.fromDate ?? ''} onChange={e => handleFilterChange('fromDate', e.target.value)} />
        </div>
        <div className="filter-group">
          <label>To</label>
          <input type="date" value={filters.toDate ?? ''} onChange={e => handleFilterChange('toDate', e.target.value)} />
        </div>
      </div>

      <div className="financial-toolbar">
        <button className="button button-primary" type="button" onClick={() => handleExport('csv')}>
          Export CSV
        </button>
        <button className="button button-primary" type="button" onClick={() => handleExport('excel')}>
          Export Excel
        </button>
        <button className="button button-primary" type="button" onClick={() => handleExport('pdf')}>
          Export PDF
        </button>
      </div>

      {loading && <div className="financial-empty">Loading…</div>}
      {!loading && invoices.length === 0 && <div className="financial-empty">No invoices match the selected filters.</div>}

      {invoices.length > 0 && (
        <>
          <div className="financial-grid" style={{ marginBottom: '1rem' }}>
            <div className="financial-card">
              <div className="label">Subtotal</div>
              <div className="value">{formatCurrency(totals.subtotal)}</div>
            </div>
            <div className="financial-card">
              <div className="label">Discount</div>
              <div className="value negative">{formatCurrency(totals.discount)}</div>
            </div>
            <div className="financial-card">
              <div className="label">Tax</div>
              <div className="value">{formatCurrency(totals.tax)}</div>
            </div>
            <div className="financial-card">
              <div className="label">Total</div>
              <div className="value">{formatCurrency(totals.total)}</div>
            </div>
            <div className="financial-card">
              <div className="label">Paid</div>
              <div className="value positive">{formatCurrency(totals.paid)}</div>
            </div>
            <div className="financial-card">
              <div className="label">Refunded</div>
              <div className="value warning">{formatCurrency(totals.refunded)}</div>
            </div>
            <div className="financial-card">
              <div className="label">Records</div>
              <div className="value">{invoices.length}</div>
            </div>
          </div>

          <table className="financial-table">
            <thead>
              <tr>
                <th>Invoice #</th>
                <th>Date</th>
                <th>Student / Org</th>
                <th>Status</th>
                <th>Currency</th>
                <th>Subtotal</th>
                <th>Discount</th>
                <th>Tax</th>
                <th>Total</th>
                <th>Paid</th>
                <th>Refunded</th>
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
                  <td>{formatCurrency(invoice.subtotal, invoice.currency)}</td>
                  <td>{formatCurrency(invoice.discountAmount, invoice.currency)}</td>
                  <td>{formatCurrency(invoice.taxAmount, invoice.currency)}</td>
                  <td>{formatCurrency(invoice.totalAmount, invoice.currency)}</td>
                  <td>{formatCurrency(invoice.paidAmount, invoice.currency)}</td>
                  <td>{formatCurrency(invoice.refundedAmount, invoice.currency)}</td>
                </tr>
              ))}
            </tbody>
          </table>

          {generatedAt && (
            <p className="financial-empty" style={{ marginTop: '1rem' }}>
              Report generated at {new Date(generatedAt).toLocaleString()}
            </p>
          )}
        </>
      )}
    </main>
  );
}