import { useEffect, useState } from 'react';
import { DollarSign, Receipt, TrendingUp, AlertCircle } from 'lucide-react';
import { getFinancialDashboard } from './financialApi';
import type { FinancialDashboardData, DailyRevenue } from './financialApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}

function RevenueChart({ data }: { data: DailyRevenue[] }) {
  if (data.length === 0) return <div className="dashboard-empty-inline"><h3>No data</h3></div>;
  const maxRevenue = Math.max(...data.map(d => d.revenue), 1);
  const width = 700; const height = 220;
  const barWidth = width / data.length * 0.75;
  const spacing = width / data.length * 0.25;
  return (
    <div className="admin-table-wrap" style={{ padding: 12 }}>
      <svg width="100%" viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none" style={{ display: 'block' }}>
        <rect x={0} y={0} width={width} height={height} fill="transparent" />
        {data.map((d, i) => (
          <rect key={i}
            x={i * (barWidth + spacing) + spacing}
            y={height - 20 - (d.revenue / maxRevenue) * (height - 40)}
            width={barWidth}
            height={(d.revenue / maxRevenue) * (height - 40)}
            fill="#05696B" rx={2} />
        ))}
      </svg>
      <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: 8, fontSize: 12, color: 'var(--text-secondary)' }}>
        <span>{data[0]?.date}</span>
        <span>{data[data.length - 1]?.date}</span>
      </div>
    </div>
  );
}

export function FinancialDashboardPage() {
  const [data, setData] = useState<FinancialDashboardData | null>(null);
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await getFinancialDashboard(from || undefined, to || undefined);
      setData(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load dashboard');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void load(); }, []);

  return (
    <section className="dashboard-page admin-financial-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Financial Dashboard</h1>
          <p>Monitor platform revenue, payments, transactions, refunds, and financial performance across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => void load()}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      <div className="admin-user-toolbar" style={{ marginBottom: 16 }}>
        <label className="admin-field" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>From
          <input type="date" value={from} onChange={e => setFrom(e.target.value)} />
        </label>
        <label className="admin-field" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>To
          <input type="date" value={to} onChange={e => setTo(e.target.value)} />
        </label>
        <button className="button button-primary" type="button" onClick={() => void load()}>Apply</button>
      </div>

      {loading ? (
        <div className="catalog-loading">Loading dashboard…</div>
      ) : data ? (
        <>
          <section className="dashboard-kpi-grid" aria-label="Financial metrics">
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-icon"><DollarSign size={18} aria-hidden="true" /></span>
              <span className="dashboard-kpi-value">{formatCurrency(data.totalRevenue)}</span>
              <span className="dashboard-kpi-label">Total Revenue</span>
              <span className="dashboard-kpi-supporting">Gross sales</span>
            </div>
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-icon"><TrendingUp size={18} aria-hidden="true" /></span>
              <span className="dashboard-kpi-value">{formatCurrency(data.netRevenue)}</span>
              <span className="dashboard-kpi-label">Net Revenue</span>
              <span className="dashboard-kpi-supporting">After refunds</span>
            </div>
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-icon"><Receipt size={18} aria-hidden="true" /></span>
              <span className="dashboard-kpi-value">{formatCurrency(data.totalRefunds)}</span>
              <span className="dashboard-kpi-label">Total Refunds</span>
              <span className="dashboard-kpi-supporting">Refunded</span>
            </div>
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-icon"><AlertCircle size={18} aria-hidden="true" /></span>
              <span className="dashboard-kpi-value">{formatCurrency(data.pendingPayments)}</span>
              <span className="dashboard-kpi-label">Pending</span>
              <span className="dashboard-kpi-supporting">Pending payments</span>
            </div>
            <div className="dashboard-kpi-card">
              <span className="dashboard-kpi-icon"><AlertCircle size={18} aria-hidden="true" /></span>
              <span className="dashboard-kpi-value">{data.failedPaymentsCount}</span>
              <span className="dashboard-kpi-label">Failed</span>
              <span className="dashboard-kpi-supporting">Failed payments</span>
            </div>
          </section>

          <section className="dashboard-section" aria-labelledby="revenue-title" style={{ marginTop: 16 }}>
            <div className="dashboard-section-head">
              <h2 id="revenue-title">Revenue by Day</h2>
            </div>
            <RevenueChart data={data.revenueByDay} />
          </section>

          <section className="dashboard-section" aria-labelledby="breakdown-title" style={{ marginTop: 16 }}>
            <div className="dashboard-section-head">
              <h2 id="breakdown-title">Revenue by Payment Method</h2>
            </div>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Provider</th><th>Revenue</th></tr></thead>
                <tbody>
                  {data.revenueByPaymentMethod.length === 0 ? (
                    <tr><td colSpan={2}>No data</td></tr>
                  ) : data.revenueByPaymentMethod.map((item, i) => (
                    <tr key={i}><td>{item.provider}</td><td>{formatCurrency(item.revenue)}</td></tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          <section className="dashboard-section" aria-labelledby="topcourses-title" style={{ marginTop: 16 }}>
            <div className="dashboard-section-head">
              <h2 id="topcourses-title">Top Courses</h2>
            </div>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Course</th><th>Revenue</th><th>Orders</th></tr></thead>
                <tbody>
                  {data.topCourses.length === 0 ? (
                    <tr><td colSpan={3}>No data</td></tr>
                  ) : data.topCourses.map((item, i) => (
                    <tr key={i}><td>{item.courseTitle}</td><td>{formatCurrency(item.revenue)}</td><td>{item.count}</td></tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          <section className="dashboard-section" aria-labelledby="other-title" style={{ marginTop: 16 }}>
            <div className="dashboard-section-head">
              <h2 id="other-title">Other Revenue</h2>
            </div>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <tbody>
                  <tr><td>Course Revenue</td><td>{formatCurrency(data.courseRevenue)}</td></tr>
                  <tr><td>Subscription Revenue</td><td>{formatCurrency(data.subscriptionRevenue)}</td></tr>
                  <tr><td>Institutional Revenue</td><td>{formatCurrency(data.institutionalRevenue)}</td></tr>
                  <tr><td>Gross Sales</td><td>{formatCurrency(data.grossSales)}</td></tr>
                </tbody>
              </table>
            </div>
          </section>
        </>
      ) : (
        <div className="dashboard-empty-inline"><h3>No data</h3></div>
      )}
    </section>
  );
}
