import { useCallback, useEffect, useState } from 'react';
import { FileBarChart } from 'lucide-react';
import { getFinancialReport, exportFinancialReportCsv, exportFinancialReportExcel, exportFinancialReportPdf } from './financialApi';
import type { FinancialReportFilter, Invoice } from './financialApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}
function formatDate(dateStr: string): string {
  return new Date(dateStr).toLocaleDateString();
}

export function ReportsPage() {
  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [filters, setFilters] = useState<FinancialReportFilter>({
    studentId: '', organizationId: '', courseId: '', paymentMethod: '', status: '', fromDate: '', toDate: '', search: '',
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
    } finally { setLoading(false); }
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
      document.body.appendChild(a); a.click(); a.remove();
      URL.revokeObjectURL(url);
    } catch (err) {
      setError(err instanceof Error ? err.message : `Failed to export ${format.toUpperCase()}`);
    }
  };

  const totals = invoices.reduce((acc, inv) => ({
    subtotal: acc.subtotal + inv.subtotal,
    discount: acc.discount + inv.discountAmount,
    tax: acc.tax + inv.taxAmount,
    total: acc.total + inv.totalAmount,
    paid: acc.paid + inv.paidAmount,
    refunded: acc.refunded + inv.refundedAmount,
  }), { subtotal: 0, discount: 0, tax: 0, total: 0, paid: 0, refunded: 0 });

  return (
    <section className="dashboard-page admin-reports-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Financial Reports</h1>
          <p>Analyze revenue, payments, refunds, invoices, and the financial performance of Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => void load()}>Refresh</button>
          <button className="button button-primary" type="button" onClick={() => handleExport('csv')}>Export CSV</button>
          <button className="button button-primary" type="button" onClick={() => handleExport('excel')}>Export Excel</button>
          <button className="button button-primary" type="button" onClick={() => handleExport('pdf')}>Export PDF</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      <section className="dashboard-kpi-grid" aria-label="Report metrics">
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><FileBarChart size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{formatCurrency(totals.total)}</span>
          <span className="dashboard-kpi-label">Total</span>
          <span className="dashboard-kpi-supporting">Invoiced</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><FileBarChart size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{formatCurrency(totals.paid)}</span>
          <span className="dashboard-kpi-label">Paid</span>
          <span className="dashboard-kpi-supporting">Collected</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><FileBarChart size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{formatCurrency(totals.refunded)}</span>
          <span className="dashboard-kpi-label">Refunded</span>
          <span className="dashboard-kpi-supporting">Refunds</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><FileBarChart size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{invoices.length}</span>
          <span className="dashboard-kpi-label">Records</span>
          <span className="dashboard-kpi-supporting">Invoices</span>
        </div>
      </section>

      <section className="dashboard-section" aria-labelledby="filters-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="filters-title">Filters</h2>
        </div>
        <div className="admin-user-toolbar">
          <input className="admin-search-input" value={filters.search ?? ''} onChange={e => handleFilterChange('search', e.target.value)} placeholder="Invoice #, student email" />
          <input className="admin-search-input" value={filters.studentId ?? ''} onChange={e => handleFilterChange('studentId', e.target.value)} placeholder="Student ID" />
          <input className="admin-search-input" value={filters.courseId ?? ''} onChange={e => handleFilterChange('courseId', e.target.value)} placeholder="Course ID" />
          <select className="admin-filter-select" value={filters.status ?? ''} onChange={e => handleFilterChange('status', e.target.value)}>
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
          <input className="admin-search-input" type="date" value={filters.fromDate ?? ''} onChange={e => handleFilterChange('fromDate', e.target.value)} />
          <input className="admin-search-input" type="date" value={filters.toDate ?? ''} onChange={e => handleFilterChange('toDate', e.target.value)} />
        </div>
      </section>

      <section className="dashboard-section" aria-labelledby="report-title" style={{ marginTop: 16 }}>
        <div className="dashboard-section-head">
          <h2 id="report-title">Report</h2>
          {invoices.length > 0 && <span className="dashboard-section-count">{invoices.length}</span>}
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
                    <th>Subtotal</th><th>Discount</th><th>Tax</th><th>Total</th><th>Paid</th><th>Refunded</th>
                  </tr>
                </thead>
                <tbody>
                  {invoices.map((invoice) => (
                    <tr key={invoice.id}>
                      <td><strong>{invoice.invoiceNumber}</strong></td>
                      <td>{formatDate(invoice.invoiceDateUtc)}</td>
                      <td>{invoice.student ? `${invoice.student.firstName} ${invoice.student.lastName}` : invoice.organization ? invoice.organization.name : '—'}</td>
                      <td><span className="admin-status-badge">{invoice.status}</span></td>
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
            </div>
            {generatedAt && <p style={{ marginTop: 12, color: 'var(--text-secondary)', fontSize: 13 }}>Report generated at {new Date(generatedAt).toLocaleString()}</p>}
          </>
        ) : (
          <div className="dashboard-empty-inline">
            <h3>No invoices match</h3>
            <p>Try changing your filters.</p>
          </div>
        )}
      </section>
    </section>
  );
}
