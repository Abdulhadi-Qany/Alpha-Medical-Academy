import { useCallback, useEffect, useState } from 'react';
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
import './memberships.css';

type AdminPlan = MembershipPlan & { isActive: boolean; status: PlanStatus; featuresJson: string; learningResourcesJson: string };

const STATUSES: SubscriptionStatus[] = ['PendingPayment', 'Trialing', 'Active', 'PastDue', 'Paused', 'Cancelled', 'Expired'];
const PLAN_STATUSES: PlanStatus[] = ['Draft', 'Active', 'Archived'];

function emptyPlan(): PlanInput {
  return {
    name: '',
    slug: '',
    tagline: '',
    description: '',
    monthlyPrice: 0,
    yearlyPrice: 0,
    currency: 'USD',
    featuresJson: '[]',
    learningResourcesJson: '[]',
    trialDays: 0,
    accessLimit: null,
    certificateEligible: true,
    isFeatured: false,
    ctaLabel: 'Choose plan',
    sortOrder: 0,
    status: 'Active',
    includedCourseIds: []
  };
}

function toInput(plan: AdminPlan): PlanInput {
  return {
    name: plan.name,
    slug: plan.slug,
    tagline: plan.tagline,
    description: plan.description,
    monthlyPrice: plan.monthlyPrice,
    yearlyPrice: plan.yearlyPrice,
    currency: plan.currency,
    featuresJson: plan.featuresJson,
    learningResourcesJson: plan.learningResourcesJson,
    trialDays: plan.trialDays,
    accessLimit: plan.accessLimit,
    certificateEligible: plan.certificateEligible,
    isFeatured: plan.isFeatured,
    ctaLabel: plan.ctaLabel,
    sortOrder: plan.sortOrder,
    status: plan.status,
    includedCourseIds: plan.includedCourseIds
  };
}

export function AdminMembershipsPage() {
  const [plans, setPlans] = useState<AdminPlan[]>([]);
  const [subscriptions, setSubscriptions] = useState<AdminSubscription[]>([]);
  const [total, setTotal] = useState(0);
  const [reports, setReports] = useState<AdminReport | null>(null);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState<SubscriptionStatus | ''>('');
  const [planFilter, setPlanFilter] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [editing, setEditing] = useState<PlanInput | null>(null);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [userId, setUserId] = useState('');
  const [userSubscriptions, setUserSubscriptions] = useState<SubscriptionHistoryItem[] | null>(null);

  const loadSubscriptions = useCallback(async () => {
    const result = await adminSubscriptions({ search: search || undefined, status: status || undefined, planId: planFilter || undefined, page, pageSize: 20 });
    setSubscriptions(result.items);
    setTotal(result.total);
  }, [search, status, planFilter, page]);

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

  useEffect(() => {
    void load();
  }, [load]);

  async function savePlan() {
    if (!editing) return;
    setBusy(true);
    setError(null);
    try {
      if (editingId) await adminUpdatePlan(editingId, editing);
      else await adminCreatePlan(editing);
      setEditing(null);
      setEditingId(null);
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Plan could not be saved.');
    } finally {
      setBusy(false);
    }
  }

  async function archive(plan: AdminPlan) {
    setBusy(true);
    setError(null);
    try {
      await adminArchivePlan(plan.id);
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Plan could not be archived.');
    } finally {
      setBusy(false);
    }
  }

  async function action(id: string, kind: 'cancel' | 'pause' | 'resume' | 'expire') {
    setBusy(true);
    setError(null);
    try {
      if (kind === 'cancel') await adminCancel(id, false);
      if (kind === 'pause') await adminPause(id);
      if (kind === 'resume') await adminResume(id);
      if (kind === 'expire') await adminExpire(id);
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Action failed.');
    } finally {
      setBusy(false);
    }
  }

  async function lookup() {
    if (!userId) return;
    setError(null);
    try {
      setUserSubscriptions(await adminUserSubscriptions(userId));
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Lookup failed.');
    }
  }

  async function exportCsv() {
    setError(null);
    try {
      await exportSubscriptions();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Export failed.');
    }
  }

  const totalPages = Math.max(1, Math.ceil(total / 20));

  return (
    <main className="admin-memberships-page">
      <div className="eyebrow">Administration</div>
      <h1>Memberships</h1>
      <p className="admin-lead">Manage plans, monitor subscriptions, look up users, and review reports.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      {reports && (
        <section className="admin-membership-reports">
          <div className="admin-report-card"><span>Total subscriptions</span><strong>{reports.totalSubscriptions}</strong></div>
          <div className="admin-report-card"><span>Monthly recurring revenue</span><strong>{reports.monthlyRecurringRevenue.toFixed(2)}</strong></div>
          <div className="admin-report-card"><span>Outstanding invoices</span><strong>{reports.outstandingInvoices}</strong></div>
          <div className="admin-report-card"><span>Active / trialing</span><strong>{(reports.byPlan ?? []).reduce((sum, item) => sum + item.count, 0)}</strong></div>
        </section>
      )}

      <section className="gradebook-panel">
        <div className="membership-section-head">
          <h2>Plans</h2>
          <div className="gradebook-actions">
            <button className="button button-primary" type="button" onClick={() => { setEditing(emptyPlan()); setEditingId(null); }}>New plan</button>
            <button className="button" type="button" onClick={exportCsv}>Export CSV</button>
          </div>
        </div>

        {editing && (
          <div className="admin-plan-form">
            <label className="field">Name<input value={editing.name} onChange={(e) => setEditing({ ...editing, name: e.target.value })} /></label>
            <label className="field">Slug<input value={editing.slug} onChange={(e) => setEditing({ ...editing, slug: e.target.value })} /></label>
            <label className="field">Tagline<input value={editing.tagline} onChange={(e) => setEditing({ ...editing, tagline: e.target.value })} /></label>
            <label className="field">Description<textarea value={editing.description} onChange={(e) => setEditing({ ...editing, description: e.target.value })} /></label>
            <label className="field">Monthly price<input type="number" value={editing.monthlyPrice} onChange={(e) => setEditing({ ...editing, monthlyPrice: Number(e.target.value) })} /></label>
            <label className="field">Yearly price<input type="number" value={editing.yearlyPrice ?? 0} onChange={(e) => setEditing({ ...editing, yearlyPrice: Number(e.target.value) })} /></label>
            <label className="field">Currency<input value={editing.currency} onChange={(e) => setEditing({ ...editing, currency: e.target.value })} /></label>
            <label className="field">Trial days<input type="number" value={editing.trialDays} onChange={(e) => setEditing({ ...editing, trialDays: Number(e.target.value) })} /></label>
            <label className="field">Access limit<input type="number" value={editing.accessLimit ?? ''} onChange={(e) => setEditing({ ...editing, accessLimit: e.target.value === '' ? null : Number(e.target.value) })} /></label>
            <label className="field">Status
              <select value={editing.status} onChange={(e) => setEditing({ ...editing, status: e.target.value as PlanStatus })}>
                {PLAN_STATUSES.map((value) => <option key={value} value={value}>{value}</option>)}
              </select>
            </label>
            <label className="field">Sort order<input type="number" value={editing.sortOrder} onChange={(e) => setEditing({ ...editing, sortOrder: Number(e.target.value) })} /></label>
            <label className="field">CTA label<input value={editing.ctaLabel} onChange={(e) => setEditing({ ...editing, ctaLabel: e.target.value })} /></label>
            <label className="field">Features (JSON array)<textarea value={editing.featuresJson} onChange={(e) => setEditing({ ...editing, featuresJson: e.target.value })} /></label>
            <label className="field">Learning resources (JSON array)<textarea value={editing.learningResourcesJson} onChange={(e) => setEditing({ ...editing, learningResourcesJson: e.target.value })} /></label>
            <label className="checkbox-field"><input type="checkbox" checked={editing.certificateEligible} onChange={(e) => setEditing({ ...editing, certificateEligible: e.target.checked })} /> Certificate eligible</label>
            <label className="checkbox-field"><input type="checkbox" checked={editing.isFeatured} onChange={(e) => setEditing({ ...editing, isFeatured: e.target.checked })} /> Featured</label>
            <div className="gradebook-actions">
              <button className="button button-primary" type="button" disabled={busy} onClick={savePlan}>Save</button>
              <button className="button" type="button" onClick={() => { setEditing(null); setEditingId(null); }}>Cancel</button>
            </div>
          </div>
        )}

        {plans.length === 0 ? <p className="certificate-note">No plans configured.</p> : (
          <table className="gradebook-table">
            <thead><tr><th>Name</th><th>Slug</th><th>Monthly</th><th>Yearly</th><th>Trial</th><th>Access</th><th>Status</th><th>Actions</th></tr></thead>
            <tbody>
              {plans.map((plan) => (
                <tr key={plan.id}>
                  <td>{plan.name}</td>
                  <td>{plan.slug}</td>
                  <td>{plan.monthlyPrice.toFixed(2)}</td>
                  <td>{plan.yearlyPrice?.toFixed(2) ?? '—'}</td>
                  <td>{plan.trialDays}d</td>
                  <td>{plan.accessLimit ?? '∞'}</td>
                  <td>{plan.status}</td>
                  <td>
                    <div className="gradebook-actions">
                      <button className="button" type="button" onClick={() => { setEditing(toInput(plan)); setEditingId(plan.id); }}>Edit</button>
                      {plan.status !== 'Archived' && <button className="button button-danger" type="button" disabled={busy} onClick={() => archive(plan)}>Archive</button>}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>

      <section className="gradebook-panel">
        <h2>Subscriptions</h2>
        <div className="admin-membership-toolbar">
          <label className="field">Search<input value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} placeholder="Name or email" /></label>
          <label className="field">Status
            <select value={status} onChange={(e) => { setStatus(e.target.value as SubscriptionStatus | ''); setPage(1); }}>
              <option value="">All</option>
              {STATUSES.map((value) => <option key={value} value={value}>{value}</option>)}
            </select>
          </label>
          <label className="field">Plan
            <select value={planFilter} onChange={(e) => { setPlanFilter(e.target.value); setPage(1); }}>
              <option value="">All</option>
              {plans.map((plan) => <option key={plan.id} value={plan.id}>{plan.name}</option>)}
            </select>
          </label>
          <button className="button" type="button" onClick={() => void load()}>Refresh</button>
        </div>

        {subscriptions.length === 0 ? <p className="certificate-note">No subscriptions match the filters.</p> : (
          <table className="gradebook-table">
            <thead><tr><th>Student</th><th>Plan</th><th>Status</th><th>Billing</th><th>Price</th><th>Period end</th><th>Actions</th></tr></thead>
            <tbody>
              {subscriptions.map((subscription) => (
                <tr key={subscription.id}>
                  <td>{subscription.studentName}<br /><span className="membership-small">{subscription.studentEmail}</span></td>
                  <td>{subscription.planName}</td>
                  <td>{subscription.status}{subscription.cancelAtPeriodEnd ? ' (ending)' : ''}</td>
                  <td>{subscription.interval}</td>
                  <td>{subscription.price.toFixed(2)} {subscription.currency}</td>
                  <td>{new Date(subscription.currentPeriodEndUtc).toLocaleDateString()}</td>
                  <td>
                    <div className="gradebook-actions">
                      {(subscription.status === 'Active' || subscription.status === 'Trialing') && <button className="button" type="button" disabled={busy} onClick={() => action(subscription.id, 'pause')}>Pause</button>}
                      {subscription.status === 'Paused' && <button className="button" type="button" disabled={busy} onClick={() => action(subscription.id, 'resume')}>Resume</button>}
                      {subscription.status !== 'Cancelled' && subscription.status !== 'Expired' && <button className="button button-danger" type="button" disabled={busy} onClick={() => action(subscription.id, 'cancel')}>Cancel</button>}
                      {subscription.status !== 'Expired' && <button className="button" type="button" disabled={busy} onClick={() => action(subscription.id, 'expire')}>Expire</button>}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}

        <div className="gradebook-actions">
          <button className="button" type="button" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Previous</button>
          <span>Page {page} of {totalPages}</span>
          <button className="button" type="button" disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)}>Next</button>
        </div>
      </section>

      <section className="gradebook-panel">
        <h2>User lookup</h2>
        <div className="admin-user-lookup">
          <label className="field">User id
            <input value={userId} onChange={(e) => setUserId(e.target.value)} placeholder="Student user id (GUID)" />
          </label>
          <button className="button button-primary" type="button" onClick={lookup}>Look up</button>
        </div>
        {userSubscriptions && (
          userSubscriptions.length === 0
            ? <p className="certificate-note">No subscriptions for this user.</p>
            : (
              <table className="gradebook-table">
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
            )
        )}
      </section>

      {reports && reports.byStatus.length > 0 && (
        <section className="gradebook-panel">
          <h2>Status breakdown</h2>
          <table className="gradebook-table">
            <thead><tr><th>Status</th><th>Count</th></tr></thead>
            <tbody>
              {reports.byStatus.map((item) => (
                <tr key={item.status}><td>{item.status}</td><td>{item.count}</td></tr>
              ))}
            </tbody>
          </table>
        </section>
      )}
    </main>
  );
}