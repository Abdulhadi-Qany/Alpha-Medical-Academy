import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { myPayments } from './paymentApi';
import type { MyTransaction } from './paymentApi';

export function MyPaymentsPage() {
  const [items, setItems] = useState<MyTransaction[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    myPayments()
      .then((data) => { if (active) setItems(data); })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Payments could not be loaded.'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  return (
    <main className="admin-page certificate-admin-page">
      <div className="eyebrow">Payments</div>
      <h1>My payments</h1>
      {error && <p className="catalog-error" role="alert">{error}</p>}
      {loading ? <div className="catalog-loading" role="status">Loading…</div> : (
        <table className="gradebook-table">
          <thead><tr><th>Transaction</th><th>Order</th><th>Provider</th><th>Amount</th><th>Status</th><th>Date</th></tr></thead>
          <tbody>
            {items.map((t) => (
              <tr key={t.id}>
                <td>{t.transactionNumber}</td>
                <td>{t.orderNumber}</td>
                <td>{t.provider}</td>
                <td>{t.amount.toFixed(2)} {t.currency}</td>
                <td><span className={t.status === 'Succeeded' ? 'status-badge status-valid' : 'status-badge status-pending'}>{t.status}</span></td>
                <td>{new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(t.createdAtUtc))}</td>
              </tr>
            ))}
            {items.length === 0 && <tr><td colSpan={6}>No payments yet. <Link className="text-link" to="/courses">Browse courses</Link></td></tr>}
          </tbody>
        </table>
      )}
    </main>
  );
}