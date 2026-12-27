import { useCallback, useEffect, useState } from 'react';
import { CreditCard, Users } from 'lucide-react';
import {
  adminArchivePlan,
  adminCancel,
  adminCreatePlan,
  adminExpire,
  adminPause,
  adminPlans,
  adminReports,
  adminResume,
  adminSubscriptions,
  adminUpdatePlan,
  adminUserSubscriptions,
  exportSubscriptions
} from './membershipApi';
import type {
  AdminReport,
  AdminSubscription,
  MembershipPlan,
  PlanInput,
  PlanStatus,
  SubscriptionHistoryItem,
  SubscriptionStatus
} from './membershipApi';
import '../dashboard/dashboard.css';
import '../admin/AdminUsersPage.css';

type AdminPlan = MembershipPlan & { isActive: boolean; status: PlanStatus; featuresJson: string; learningResourcesJson: string };

const STATUSES: SubscriptionStatus[] = ['PendingPayment', 'Trialing', 'Active', 'PastDue', 'Paused', 'Cancelled', 'Expired'];
const PLAN_STATUSES: PlanStatus[] = ['Draft', 'Active', 'Archived'];

function emptyPlan(): PlanInput {
  return {
    name: '', slug: '', tagline: '', description: '',
    monthlyPrice: 0, yearlyPrice: 0, currency: 'USD',
    featuresJson: '[]', learningResourcesJson: '[]',
    trialDays: 0, accessLimit: null, certificateEligible: true,
    isFeatured: false, ctaLabel: 'Choose plan', sortOrder: 0, status: 'Active', includedCourseIds: []
  };
}

function toInput(plan: AdminPlan): PlanInput {
  return {
    name: plan.name, slug: plan.slug, tagline: plan.tagline, description: plan.description,
    monthlyPrice: plan.monthlyPrice, yearlyPrice: plan.yearlyPrice, currency: plan.currency,
    featuresJson: plan.featuresJson, learningResourcesJson: plan.learningResourcesJson,
    trialDays: plan.trialDays, accessLimit: plan.accessLimit, certificateEligible: plan.certificateEligible,
    isFeatured: plan.isFeatured, ctaLabel: plan.ctaLabel, sortOrder: plan.sortOrder,
    status: plan.status, includedCourseIds: plan.includedCourseIds
  };
}

export function AdminMembershipsPage() {
  const [plans, setPlans] = useState<AdminPlan[]>([]);
  const [subscriptions, setSubscriptions] = useState<AdminSubscription[]>([]);
  const [total, setTotal] = useState(0);
  const [reports, setReports] = useState<AdminReport | null>(null);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [status, setStatus] = useState<SubscriptionStatus | ''>('');
  const [planFilter, setPlanFilter] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState<PlanInput | null>(null);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [userId, setUserId] = useState('');
  const [userSubscriptions, setUserSubscriptions] = useState<SubscriptionHistoryItem[] | null>(null);

  useEffect(() => {
    const h = setTimeout(() => { setDebouncedSearch(search.trim()); setPage(1); }, 400);
    return () => clearTimeout(h);
  }, [search]);

  const loadSubscriptions = useCallback(async () => {
    const result = await adminSubscriptions({ search: debouncedSearch || undefined, status: status || undefined, planId: planFilter || undefined, page, pageSize: 20 });
    setSubscriptions(result.items);
    setTotal(result.total);
  }, [debouncedSearch, status, planFilter, page]);

  const load = useCallback(async () => {
    setError(null);
    try {
      const [planResult, reportResult] = await Promise.all([adminPlans(), adminReports()]);
      setPlans(planResult);
      setReports(reportResult);
      await loadSubscriptions();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Memberships could not be loaded.');
    }
  }, [loadSubscriptions]);

  useEffect(() => { void load(); }, [load]);

  async function savePlan() {
    if (!editing) return;
    setBusy(true); setError(null);
    try {
      if (editingId) await adminUpdatePlan(editingId, editing);
      else await adminCreatePlan(editing);
      setEditing(null); setEditingId(null);
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Plan could not be saved.');
    } finally { setBusy(false); }
  }

  async function archive(plan: AdminPlan) {
    setBusy(true); setError(null);
    try { await adminArchivePlan(plan.id); await load(); }
    catch (requestError) { setError(requestError instanceof Error ? requestError.message : 'Plan could not be archived.'); }
    finally { setBusy(false); }
  }

  async function action(id: string, kind: 'cancel' | 'pause' | 'resume' | 'expire') {
    setBusy(true); setError(null);
    try {
      if (kind === 'cancel') await adminCancel(id, false);
      if (kind === 'pause') await adminPause(id);
      if (kind === 'resume') await adminResume(id);
      if (kind === 'expire') await adminExpire(id);
      await load();
    } catch (requestError) { setError(requestError instanceof Error ? requestError.message : 'Action failed.'); }
    finally { setBusy(false); }
  }

  async function lookup() {
    if (!userId) return;
    setError(null);
    try { setUserSubscriptions(await adminUserSubscriptions(userId)); }
    catch (requestError) { setError(requestError instanceof Error ? requestError.message : 'Lookup failed.'); }
  }

  async function exportCsv() {
    setError(null);
    try { await exportSubscriptions(); }
    catch (requestError) { setError(requestError instanceof Error ? requestError.message : 'Export failed.'); }
  }

  const activePlans = plans.filter((p) => p.status === 'Active').length;
  const activeSubs = reports?.byStatus?.find((s) => s.status === 'Active')?.count ?? 0;
  const totalPages = Math.max(1, Math.ceil(total / 20));

  return (
    <section className="dashboard-page admin-memberships-page">
      <header className="admin-page-header">
        <div>
          <div className="eyebrow">Super Administrator</div>
          <h1>Membership Management</h1>
          <p>Manage membership plans, student subscriptions, renewals, and membership access across Alpha Medical Academy.</p>
        </div>
        <div className="dashboard-hero-actions">
          <button className="button button-outline" type="button" onClick={() => { setEditing(emptyPlan()); setEditingId(null); }}>Create Membership Plan</button>
          <button className="button button-outline" type="button" onClick={exportCsv}>Export Membership Data</button>
          <button className="button button-outline" type="button" onClick={() => void load()}>Refresh</button>
        </div>
      </header>

      {error && <div className="admin-error" role="alert"><strong>{error}</strong></div>}

      <section className="dashboard-kpi-grid" aria-label="Membership metrics">
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><CreditCard size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{plans.length}</span>
          <span className="dashboard-kpi-label">Total Membership Plans</span>
          <span className="dashboard-kpi-supporting">{activePlans} active, {plans.length - activePlans} inactive</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><Users size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{reports?.totalSubscriptions ?? 0}</span>
          <span className="dashboard-kpi-label">Active Memberships</span>
          <span className="dashboard-kpi-supporting">{activeSubs} active</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><CreditCard size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{reports?.monthlyRecurringRevenue?.toFixed(2) ?? '0.00'}</span>
          <span className="dashboard-kpi-label">Monthly Recurring Revenue</span>
          <span className="dashboard-kpi-supporting">Estimated</span>
        </div>
        <div className="dashboard-kpi-card">
          <span className="dashboard-kpi-icon"><CreditCard size={18} aria-hidden="true" /></span>
          <span className="dashboard-kpi-value">{reports?.outstandingInvoices ?? 0}</span>
          <span className="dashboard-kpi-label">Outstanding Invoices</span>
          <span className="dashboard-kpi-supporting">Open invoices</span>
        </div>
      </section>

      <section className="dashboard-section" aria-labelledby="plans-title">
        <div className="dashboard-section-head">
          <h2 id="plans-title">Membership Plans</h2>
          {plans.length > 0 && <span className="dashboard-section-count">{plans.length}</span>}
        </div>

        {editing && (
          <div className="admin-plan-form" style={{ marginBottom: 16 }}>
            <div className="admin-user-toolbar" style={{ flexWrap: 'wrap' }}>
              <input className="admin-search-input" placeholder="Name" value={editing.name} onChange={(e) => setEditing({ ...editing, name: e.target.value })} />
              <input className="admin-search-input" placeholder="Slug" value={editing.slug} onChange={(e) => setEditing({ ...editing, slug: e.target.value })} />
              <input className="admin-search-input" placeholder="Tagline" value={editing.tagline} onChange={(e) => setEditing({ ...editing, tagline: e.target.value })} />
              <input className="admin-search-input" placeholder="Currency" value={editing.currency} onChange={(e) => setEditing({ ...editing, currency: e.target.value })} />
              <input className="admin-search-input" type="number" placeholder="Monthly price" value={editing.monthlyPrice} onChange={(e) => setEditing({ ...editing, monthlyPrice: Number(e.target.value) })} />
              <input className="admin-search-input" type="number" placeholder="Yearly price" value={editing.yearlyPrice ?? 0} onChange={(e) => setEditing({ ...editing, yearlyPrice: Number(e.target.value) })} />
              <input className="admin-search-input" type="number" placeholder="Trial days" value={editing.trialDays} onChange={(e) => setEditing({ ...editing, trialDays: Number(e.target.value) })} />
              <input className="admin-search-input" type="number" placeholder="Access limit" value={editing.accessLimit ?? ''} onChange={(e) => setEditing({ ...editing, accessLimit: e.target.value === '' ? null : Number(e.target.value) })} />
              <select className="admin-filter-select" value={editing.status} onChange={(e) => setEditing({ ...editing, status: e.target.value as PlanStatus })}>
                {PLAN_STATUSES.map((value) => <option key={value} value={value}>{value}</option>)}
              </select>
              <input className="admin-search-input" type="number" placeholder="Sort order" value={editing.sortOrder} onChange={(e) => setEditing({ ...editing, sortOrder: Number(e.target.value) })} />
              <input className="admin-search-input" placeholder="CTA label" value={editing.ctaLabel} onChange={(e) => setEditing({ ...editing, ctaLabel: e.target.value })} />
            </div>
            <textarea className="admin-search-input" style={{ width: '100%', minHeight: 60 }} placeholder="Description" value={editing.description} onChange={(e) => setEditing({ ...editing, description: e.target.value })} />
            <textarea className="admin-search-input" style={{ width: '100%', minHeight: 60 }} placeholder="Features (JSON array)" value={editing.featuresJson} onChange={(e) => setEditing({ ...editing, featuresJson: e.target.value })} />
            <textarea className="admin-search-input" style={{ width: '100%', minHeight: 60 }} placeholder="Learning resources (JSON array)" value={editing.learningResourcesJson} onChange={(e) => setEditing({ ...editing, learningResourcesJson: e.target.value })} />
            <div className="admin-user-toolbar">
              <label><input type="checkbox" checked={editing.certificateEligible} onChange={(e) => setEditing({ ...editing, certificateEligible: e.target.checked })} /> Certificate eligible</label>
              <label><input type="checkbox" checked={editing.isFeatured} onChange={(e) => setEditing({ ...editing, isFeatured: e.target.checked })} /> Featured</label>
              <button className="button button-primary" type="button" disabled={busy} onClick={savePlan}>Save</button>
              <button className="button button-outline" type="button" onClick={() => { setEditing(null); setEditingId(null); }}>Cancel</button>
            </div>
          </div>
        )}

        {plans.length === 0 ? (
          <div className="dashboard-empty-inline"><h3>No plans configured.</h3><p>Create a membership plan to get started.</p></div>
        ) : (
          <div className="admin-table-wrap">
            <table className="admin-table">
              <thead><tr><th>Name</th><th>Slug</th><th>Monthly</th><th>Yearly</th><th>Trial</th><th>Access</th><th>Status</th><th>Actions</th></tr></thead>
              <tbody>
                {plans.map((plan) => (
                  <tr key={plan.id}>
                    <td><strong>{plan.name}</strong></td>
                    <td>{plan.slug}</td>
                    <td>{plan.monthlyPrice.toFixed(2)}</td>
                    <td>{plan.yearlyPrice?.toFixed(2) ?? '—'}</td>
                    <td>{plan.trialDays}d</td>
                    <td>{plan.accessLimit ?? '∞'}</td>
                    <td><span className="admin-status-badge">{plan.status}</span></td>
                    <td>
                      <div className="admin-row-actions">
                        <button className="text-link" type="button" onClick={() => { setEditing(toInput(plan)); setEditingId(plan.id); }}>Edit</button>
                        {plan.status !== 'Archived' && <button className="text-link" type="button" disabled={busy} onClick={() => archive(plan)}>Archive</button>}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section className="dashboard-section" aria-labelledby="subs-title">
        <div className="dashboard-section-head">
          <h2 id="subs-title">Subscriptions</h2>
          {total > 0 && <span className="dashboard-section-count">{total}</span>}
        </div>

        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Search student name or email" value={search} onChange={(e) => setSearch(e.target.value)} />
          <select className="admin-filter-select" value={status} onChange={(e) => { setStatus(e.target.value as SubscriptionStatus | ''); setPage(1); }}>
            <option value="">All statuses</option>
            {STATUSES.map((value) => <option key={value} value={value}>{value}</option>)}
          </select>
          <select className="admin-filter-select" value={planFilter} onChange={(e) => { setPlanFilter(e.target.value); setPage(1); }}>
            <option value="">All plans</option>
            {plans.map((plan) => <option key={plan.id} value={plan.id}>{plan.name}</option>)}
          </select>
          <button className="button button-outline" type="button" onClick={() => void load()}>Refresh</button>
        </div>

        {subscriptions.length === 0 ? (
          <div className="dashboard-empty-inline"><h3>No subscriptions match the filters.</h3><p>Try changing your filters.</p></div>
        ) : (
          <>
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Student</th><th>Plan</th><th>Status</th><th>Billing</th><th>Price</th><th>Period end</th><th>Actions</th></tr></thead>
                <tbody>
                  {subscriptions.map((subscription) => (
                    <tr key={subscription.id}>
                      <td>{subscription.studentName}<br /><small>{subscription.studentEmail}</small></td>
                      <td>{subscription.planName}</td>
                      <td><span className="admin-status-badge">{subscription.status}{subscription.cancelAtPeriodEnd ? ' (ending)' : ''}</span></td>
                      <td>{subscription.interval}</td>
                      <td>{subscription.price.toFixed(2)} {subscription.currency}</td>
                      <td>{new Date(subscription.currentPeriodEndUtc).toLocaleDateString()}</td>
                      <td>
                        <div className="admin-row-actions">
                          {(subscription.status === 'Active' || subscription.status === 'Trialing') && <button className="text-link" type="button" disabled={busy} onClick={() => action(subscription.id, 'pause')}>Pause</button>}
                          {subscription.status === 'Paused' && <button className="text-link" type="button" disabled={busy} onClick={() => action(subscription.id, 'resume')}>Resume</button>}
                          {subscription.status !== 'Cancelled' && subscription.status !== 'Expired' && <button className="text-link" type="button" disabled={busy} onClick={() => action(subscription.id, 'cancel')}>Cancel</button>}
                          {subscription.status !== 'Expired' && <button className="text-link" type="button" disabled={busy} onClick={() => action(subscription.id, 'expire')}>Expire</button>}
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {total > 20 && (
              <nav className="admin-user-pagination" aria-label="Subscriptions">
                <button className="button button-outline" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} type="button">Previous</button>
                <span>Page {page} of {totalPages}</span>
                <button className="button button-outline" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)} type="button">Next</button>
              </nav>
            )}
          </>
        )}
      </section>

      <section className="dashboard-section" aria-labelledby="lookup-title">
        <div className="dashboard-section-head"><h2 id="lookup-title">User Lookup</h2></div>
        <div className="admin-user-toolbar">
          <input className="admin-search-input" placeholder="Student user id (GUID)" value={userId} onChange={(e) => setUserId(e.target.value)} />
          <button className="button button-primary" type="button" onClick={lookup}>Look up</button>
        </div>
        {userSubscriptions && (
          userSubscriptions.length === 0 ? (
            <div className="dashboard-empty-inline"><h3>No subscriptions for this user.</h3></div>
          ) : (
            <div className="admin-table-wrap">
              <table className="admin-table">
                <thead><tr><th>Plan</th><th>Status</th><th>Billing</th><th>Price</th><th>Period end</th></tr></thead>
                <tbody>
                  {userSubscriptions.map((item) => (
                    <tr key={item.id}>
                      <td>{item.planName}</td>
                      <td>{item.status}</td>
                      <td>{item.interval}</td>
                      <td>{item.price.toFixed(2)} {item.currency}</td>
                      <td>{new Date(item.currentPeriodEndUtc).toLocaleDateString()}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )
        )}
      </section>

      {reports && reports.byStatus.length > 0 && (
        <section className="dashboard-section" aria-labelledby="status-title">
          <div className="dashboard-section-head"><h2 id="status-title">Status Breakdown</h2></div>
          <div className="admin-table-wrap">
            <table className="admin-table">
              <thead><tr><th>Status</th><th>Count</th></tr></thead>
              <tbody>
                {reports.byStatus.map((item) => (
                  <tr key={item.status}><td>{item.status}</td><td>{item.count}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </section>
  );
}
