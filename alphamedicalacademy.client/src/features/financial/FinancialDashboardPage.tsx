import { useEffect, useState } from 'react';
import './financial.css';
import { getFinancialDashboard } from './financialApi';
import type { FinancialDashboardData, DailyRevenue } from './financialApi';

function formatCurrency(amount: number, currency = 'USD'): string {
  return new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
}

function RevenueChart({ data, title, color = '#0ea5e9' }: { data: DailyRevenue[]; title: string; color?: string }) {
  if (data.length === 0) return <div className="chart-placeholder">No data</div>;
  const maxRevenue = Math.max(...data.map(d => d.revenue), 1);
  const width = 600;
  const height = 200;
  const barWidth = width / data.length * 0.8;
  const spacing = width / data.length * 0.2;

  return (
    <div>
      <h4 style={{ marginBottom: '0.5rem' }}>{title}</h4>
      <svg width={width} height={height} style={{ background: '#fafafa', borderRadius: '0.5rem' }}>
        <rect x={0} y={0} width={width} height={height} fill="#fafafa" />
        {data.map((d, i) => (
          <rect
            key={i}
            x={i * (barWidth + spacing) + spacing}
            y={height - 20 - (d.revenue / maxRevenue) * (height - 40)}
            width={barWidth}
            height={(d.revenue / maxRevenue) * (height - 40)}
            fill={color}
            rx={2}
          />
        ))}
      </svg>
      <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: '0.5rem', fontSize: '0.75rem', color: '#64748b' }}>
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

  if (loading) return <div className="financial-empty">Loading dashboard…</div>;

  return (
    <main className="checkout-page">
      <div className="eyebrow">Finance</div>
      <h1>Financial Dashboard</h1>
      <p className="admin-lead">Real-time revenue metrics, refunds, and payment insights.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      <div className="financial-toolbar">
        <label className="field">From
          <input type="date" value={from} onChange={e => setFrom(e.target.value)} />
        </label>
        <label className="field">To
          <input type="date" value={to} onChange={e => setTo(e.target.value)} />
        </label>
        <button className="button button-primary" type="button" onClick={() => void load()}>Refresh</button>
      </div>

      {data && (
        <>
          <div className="financial-grid">
            <div className="financial-card">
              <div className="label">Total Revenue</div>
              <div className="value">{formatCurrency(data.totalRevenue, 'USD')}</div>
            </div>
            <div className="financial-card">
              <div className="label">Gross Sales</div>
              <div className="value">{formatCurrency(data.grossSales, 'USD')}</div>
            </div>
            <div className="financial-card">
              <div className="label">Net Revenue</div>
              <div className="value positive">{formatCurrency(data.netRevenue, 'USD')}</div>
            </div>
            <div className="financial-card">
              <div className="label">Total Refunds</div>
              <div className="value negative">{formatCurrency(data.totalRefunds, 'USD')}</div>
            </div>
            <div className="financial-card">
              <div className="label">Pending Payments</div>
              <div className="value warning">{formatCurrency(data.pendingPayments, 'USD')}</div>
            </div>
            <div className="financial-card">
              <div className="label">Failed Payments</div>
              <div className="value">{data.failedPaymentsCount}</div>
            </div>
          </div>

          <div className="financial-grid" style={{ marginTop: '1rem' }}>
            <div className="financial-card">
              <div className="label">Course Revenue</div>
              <div className="value">{formatCurrency(data.courseRevenue, 'USD')}</div>
            </div>
            <div className="financial-card">
              <div className="label">Subscription Revenue</div>
              <div className="value">{formatCurrency(data.subscriptionRevenue, 'USD')}</div>
            </div>
            <div className="financial-card">
              <div className="label">Institutional Revenue</div>
              <div className="value">{formatCurrency(data.institutionalRevenue, 'USD')}</div>
            </div>
          </div>

          <section style={{ marginTop: '2rem' }}>
            <h2>Revenue by Day</h2>
            <RevenueChart data={data.revenueByDay} title="Daily Revenue" color="#0ea5e9" />
          </section>

          <section style={{ marginTop: '2rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: '1rem' }}>
            <div>
              <h3>Revenue by Payment Method</h3>
              <table className="financial-table">
                <thead><tr><th>Provider</th><th>Revenue</th></tr></thead>
                <tbody>
                  {data.revenueByPaymentMethod.map((item, i) => (
                    <tr key={i}><td>{item.provider}</td><td>{formatCurrency(item.revenue)}</td></tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div>
              <h3>Top Courses</h3>
              <table className="financial-table">
                <thead><tr><th>Course</th><th>Revenue</th><th>Orders</th></tr></thead>
                <tbody>
                  {data.topCourses.map((item, i) => (
                    <tr key={i}><td>{item.courseTitle}</td><td>{formatCurrency(item.revenue)}</td><td>{item.count}</td></tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </>
      )}
    </main>
  );
}