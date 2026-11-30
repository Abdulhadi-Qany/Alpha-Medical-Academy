import { useCallback, useEffect, useState } from 'react';
import './instructor.css';
import { getEarnings, getEarningsSummary, requestPayout, getPayouts } from './instructorApi';
import type { InstructorEarnings, InstructorPayout, EarningsSummary, PayoutFilter } from './instructorApi';

type Tab = 'earnings' | 'summary' | 'payouts';

export function EarningsPage() {
  const [tab, setTab] = useState<Tab>('summary');
  const [earnings, setEarnings] = useState<InstructorEarnings[]>([]);
  const [summary, setSummary] = useState<EarningsSummary | null>(null);
  const [payouts, setPayouts] = useState<InstructorPayout[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  const [earningsFilter, setEarningsFilter] = useState({ courseId: '', fromDate: '', toDate: '', hasPayout: '', page: 1 });
  const [payoutFilter, setPayoutFilter] = useState<PayoutFilter>({ status: null, fromDate: null, toDate: null, page: 1, pageSize: 20 });
  const [showPayoutModal, setShowPayoutModal] = useState(false);
  const [payoutEarningIds, setPayoutEarningIds] = useState<string[]>([]);

  const loadSummary = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getEarningsSummary();
      setSummary(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load summary');
    } finally {
      setLoading(false);
    }
  }, []);

  const loadEarnings = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const filter = {
        courseId: earningsFilter.courseId || undefined,
        fromDate: earningsFilter.fromDate || undefined,
        toDate: earningsFilter.toDate || undefined,
        hasPayout: earningsFilter.hasPayout ? earningsFilter.hasPayout === 'true' : undefined,
        page: earningsFilter.page,
        pageSize: 20
      };
      const result = await getEarnings(filter);
      setEarnings(result.items);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load earnings');
    } finally {
      setLoading(false);
    }
  }, [earningsFilter]);

  const loadPayouts = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getPayouts(payoutFilter);
      setPayouts(data);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load payouts');
    } finally {
      setLoading(false);
    }
  }, [payoutFilter]);

  useEffect(() => { void loadSummary(); }, [loadSummary]);
  useEffect(() => { void loadEarnings(); }, [loadEarnings]);
  useEffect(() => { void loadPayouts(); }, [loadPayouts]);

  const formatCurrency = (amount: number, currency = 'USD') => new Intl.NumberFormat('en-US', { style: 'currency', currency, minimumFractionDigits: 2 }).format(amount);
  const formatDate = (dateStr: string) => new Date(dateStr).toLocaleDateString();

  const statusClass = (status: string) => {
    const map: Record<string, string> = {
      Pending: 'status-pending',
      Processing: 'status-pending',
      Completed: 'status-processed',
      Failed: 'status-failed',
      Cancelled: 'status-cancelled',
    };
    return map[status] ?? '';
  };

  const handleEarningsFilterChange = (key: string, value: string) => {
    setEarningsFilter(prev => ({ ...prev, [key]: value, page: 1 }));
  };

  const handlePayoutFilterChange = (key: string, value: string) => {
    setPayoutFilter(prev => ({ ...prev, [key]: value === '' ? null : value, page: 1 }));
  };

  const handleRequestPayout = async () => {
    if (payoutEarningIds.length === 0) {
      setError('Select at least one earning to payout');
      return;
    }
    setError(null);
    setSuccess(null);
    try {
      await requestPayout({ earningIds: payoutEarningIds, notes: '' });
      setSuccess('Payout requested');
      setShowPayoutModal(false);
      setPayoutEarningIds([]);
      await Promise.all([loadEarnings(), loadPayouts()]);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to request payout');
    }
  };

  const toggleEarningSelection = (id: string) => {
    setPayoutEarningIds(prev => prev.includes(id) ? prev.filter(x => x !== id) : [...prev, id]);
  };

  const selectAllEarnings = () => {
    const allIds = earnings.filter(e => !e.payoutId).map(e => e.id);
    setPayoutEarningIds(prev => prev.length === allIds.length ? [] : allIds);
  };

  const tabs: { key: Tab; label: string }[] = [
    { key: 'summary', label: 'Summary' },
    { key: 'earnings', label: 'Earnings' },
    { key: 'payouts', label: 'Payouts' }
  ];

  return (
    <main className="checkout-page">
      <div className="eyebrow">Finance</div>
      <h1>Earnings</h1>
      <p className="admin-lead">Track your course revenue, pending earnings, and payout history.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="instructor-tabs">
        {tabs.map(t => (
          <button key={t.key} type="button" className={tab === t.key ? 'active' : ''} onClick={() => setTab(t.key)}>
            {t.label}
          </button>
        ))}
      </div>

      {tab === 'summary' && summary && (
        <>
          <div className="instructor-grid">
            <div className="instructor-card">
              <div className="label">Total Earnings</div>
              <div className="value positive">{formatCurrency(summary.totalEarnings)}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Pending Earnings</div>
              <div className="value warning">{formatCurrency(summary.pendingEarnings)}</div>
            </div>
            <div className="instructor-card">
              <div className="label">Paid Earnings</div>
              <div className="value">{formatCurrency(summary.paidEarnings)}</div>
            </div>
          </div>

          <section style={{ marginTop: '2rem' }}>
            <h2>Earnings by Course</h2>
            {summary.earningsByCourse.length === 0 ? <div className="financial-empty">No earnings yet.</div> : (
              <table className="instructor-table">
                <thead><tr><th>Course</th><th>Students</th><th>Completion</th><th>Rating</th><th>Earnings</th></tr></thead>
                <tbody>
                  {summary.earningsByCourse.map((c, i) => (
                    <tr key={i}>
                      <td>{c.courseTitle}</td>
                      <td>{c.enrolledStudents}</td>
                      <td>{c.completionRate.toFixed(1)}%</td>
                      <td>{c.averageRating.toFixed(1)}</td>
                      <td>{formatCurrency(c.earnings)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </section>

          <section style={{ marginTop: '2rem' }}>
            <h2>Earnings by Day</h2>
            {summary.earningsByDay.length === 0 ? <div className="financial-empty">No earnings data.</div> : (
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem' }}>
                {summary.earningsByDay.slice(-30).map((d, i) => (
                  <div key={i} className="instructor-card" style={{ minWidth: '120px', textAlign: 'center' }}>
                    <div className="label">{d.date}</div>
                    <div className="value positive">{formatCurrency(d.earnings)}</div>
                  </div>
                ))}
              </div>
            )}
          </section>
        </>
      )}

      {tab === 'earnings' && (
        <>
          <div className="instructor-filters" style={{ marginBottom: '1rem' }}>
            <label className="field">Course ID
              <input value={earningsFilter.courseId} onChange={e => handleEarningsFilterChange('courseId', e.target.value)} placeholder="Filter by course" />
            </label>
            <label className="field">From
              <input type="date" value={earningsFilter.fromDate} onChange={e => handleEarningsFilterChange('fromDate', e.target.value)} />
            </label>
            <label className="field">To
              <input type="date" value={earningsFilter.toDate} onChange={e => handleEarningsFilterChange('toDate', e.target.value)} />
            </label>
            <label className="field">Payout Status
              <select value={earningsFilter.hasPayout} onChange={e => handleEarningsFilterChange('hasPayout', e.target.value)}>
                <option value="">All</option>
                <option value="true">Paid Out</option>
                <option value="false">Pending</option>
              </select>
            </label>
            <button className="button button-primary" type="button" onClick={() => setShowPayoutModal(true)} disabled={!earnings.some(e => !e.payoutId)}>
              Request Payout ({earnings.filter(e => !e.payoutId).length})
            </button>
          </div>

          {loading && <div className="financial-empty">Loading…</div>}
          {!loading && earnings.length === 0 && <div className="financial-empty">No earnings found.</div>}

          <table className="instructor-table">
            <thead>
              <tr>
                <th><input type="checkbox" checked={payoutEarningIds.length === earnings.filter(e => !e.payoutId).length && earnings.filter(e => !e.payoutId).length > 0} onChange={selectAllEarnings} /></th>
                <th>Course</th>
                <th>Gross</th>
                <th>Your Share</th>
                <th>Platform Fee</th>
                <th>Currency</th>
                <th>Earned At</th>
                <th>Payout Status</th>
              </tr>
            </thead>
            <tbody>
              {earnings.map(e => (
                <tr key={e.id}>
                  <td>
                    {!e.payoutId && (
                      <input type="checkbox" checked={payoutEarningIds.includes(e.id)} onChange={() => toggleEarningSelection(e.id)} />
                    )}
                  </td>
                  <td>{e.courseId}</td>
                  <td>{formatCurrency(e.grossAmount, e.currency)}</td>
                  <td>{formatCurrency(e.instructorShare, e.currency)}</td>
                  <td>{formatCurrency(e.platformFee, e.currency)}</td>
                  <td>{e.currency}</td>
                  <td>{formatDate(e.earnedAtUtc)}</td>
                  <td><span className={`instructor-table status-badge ${e.payoutId ? 'status-processed' : 'status-pending'}`}>{e.payoutId ? 'Paid Out' : 'Pending'}</span></td>
                </tr>
              ))}
            </tbody>
          </table>

          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" disabled={earningsFilter.page <= 1} onClick={() => setEarningsFilter(p => ({ ...p, page: p.page - 1 }))}>Previous</button>
            <button className="button button-outline" type="button" disabled={earnings.length < 20} onClick={() => setEarningsFilter(p => ({ ...p, page: p.page + 1 }))}>Next</button>
          </div>
        </>
      )}

      {tab === 'payouts' && (
        <>
          <div className="instructor-filters" style={{ marginBottom: '1rem' }}>
            <label className="field">Status
              <select value={payoutFilter.status || ''} onChange={e => handlePayoutFilterChange('status', e.target.value)}>
                <option value="">All</option>
                <option value="Pending">Pending</option>
                <option value="Processing">Processing</option>
                <option value="Completed">Completed</option>
                <option value="Failed">Failed</option>
                <option value="Cancelled">Cancelled</option>
              </select>
            </label>
            <label className="field">From
              <input type="date" value={payoutFilter.fromDate || ''} onChange={e => handlePayoutFilterChange('fromDate', e.target.value)} />
            </label>
            <label className="field">To
              <input type="date" value={payoutFilter.toDate || ''} onChange={e => handlePayoutFilterChange('toDate', e.target.value)} />
            </label>
          </div>

          {loading && <div className="financial-empty">Loading…</div>}
          {!loading && payouts.length === 0 && <div className="financial-empty">No payouts found.</div>}

          <table className="instructor-table">
            <thead><tr><th>ID</th><th>Amount</th><th>Currency</th><th>Status</th><th>Requested</th><th>Processed</th><th>Reference</th><th>Earnings</th></tr></thead>
            <tbody>
              {payouts.map(p => (
                <tr key={p.id}>
                  <td><code>{p.id.slice(0, 8)}…</code></td>
                  <td>{formatCurrency(p.amount, p.currency)}</td>
                  <td>{p.currency}</td>
                  <td><span className={`instructor-table status-badge ${statusClass(p.status)}`}>{p.status}</span></td>
                  <td>{formatDate(p.requestedAtUtc)}</td>
                  <td>{p.processedAtUtc ? formatDate(p.processedAtUtc) : '—'}</td>
                  <td>{p.paymentReference || '—'}</td>
                  <td>{p.earnings?.length || 0} earnings</td>
                </tr>
              ))}
            </tbody>
          </table>

          <div className="instructor-toolbar">
            <button className="button button-outline" type="button" disabled={payoutFilter.page <= 1} onClick={() => setPayoutFilter(p => ({ ...p, page: p.page - 1 }))}>Previous</button>
            <button className="button button-outline" type="button" disabled={payouts.length < 20} onClick={() => setPayoutFilter(p => ({ ...p, page: p.page + 1 }))}>Next</button>
          </div>
        </>
      )}

      {showPayoutModal && (
        <div className="modal-overlay" onClick={() => setShowPayoutModal(false)}>
          <div className="modal" onClick={e => e.stopPropagation()}>
            <h3>Request Payout</h3>
            <p>Select earnings to include in this payout request. Total: {formatCurrency(earnings.filter(e => payoutEarningIds.includes(e.id)).reduce((sum, e) => sum + e.instructorShare, 0))}</p>
            <div className="instructor-actions" style={{ marginTop: '1.5rem', justifyContent: 'flex-end' }}>
              <button className="button button-outline" type="button" onClick={() => setShowPayoutModal(false)}>Cancel</button>
              <button className="button button-primary" type="button" onClick={handleRequestPayout} disabled={payoutEarningIds.length === 0}>Request Payout</button>
            </div>
          </div>
        </div>
      )}
    </main>
  );
}