import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, Check } from 'lucide-react';
import { payOrder } from '../payments/paymentApi';
import {
  cancel,
  downgrade,
  getHistory,
  getInvoices,
  getMyMembership,
  getPlans,
  pause,
  reactivate,
  renew,
  resume,
  subscribe,
  upgrade
} from './membershipApi';
import type {
  Invoice,
  MembershipAccess,
  MembershipPlan,
  SubscriptionHistoryItem
} from './membershipApi';
import './memberships.css';

const STATUS_TONE: Record<string, string> = {
  Active: 'ok',
  Trialing: 'ok',
  PastDue: 'warn',
  Paused: 'warn',
  PendingPayment: 'warn',
  Cancelled: 'muted',
  Expired: 'muted'
};

function money(amount: number, currency: string) {
  return `${amount.toFixed(2)} ${currency}`;
}

function formatDate(value: string | null) {
  if (!value) return '—';
  return new Date(value).toLocaleDateString();
}

export function MembershipPage() {
  const [access, setAccess] = useState<MembershipAccess | null>(null);
  const [plans, setPlans] = useState<MembershipPlan[]>([]);
  const [history, setHistory] = useState<SubscriptionHistoryItem[]>([]);
  const [invoices, setInvoices] = useState<Invoice[]>([]);
  const [annual, setAnnual] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [pendingOrder, setPendingOrder] = useState<{ orderId: string; orderNumber: string; amount: number; currency: string } | null>(null);
  const [targetPlanId, setTargetPlanId] = useState<string>('');
  const [cancelImmediate, setCancelImmediate] = useState(false);

  const load = useCallback(async () => {
    setError(null);
    try {
      const [accessResult, planResult, historyResult, invoiceResult] = await Promise.all([
        getMyMembership(),
        getPlans(),
        getHistory(),
        getInvoices()
      ]);
      setAccess(accessResult);
      setPlans(planResult);
      setHistory(historyResult);
      setInvoices(invoiceResult);
      if (planResult.length > 0) setTargetPlanId((current) => current || planResult[0].id);
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Memberships could not be loaded.');
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  async function payPendingOrder() {
    if (!pendingOrder) return;
    setBusy(true);
    setError(null);
    try {
      const result = await payOrder(pendingOrder.orderId, 'HesabPay', `${pendingOrder.orderId}-${Date.now()}`);
      if (result.checkoutUrl) {
        window.location.assign(result.checkoutUrl);
        return;
      }
      setNotice(`Order ${pendingOrder.orderNumber} is awaiting payment confirmation.`);
      setPendingOrder(null);
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Payment could not be initiated.');
    } finally {
      setBusy(false);
    }
  }

  async function handleSubscribe(plan: MembershipPlan) {
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      const result = await subscribe(plan.id, annual ? 'Annual' : 'Monthly');
      setPendingOrder({ orderId: result.orderId, orderNumber: result.orderNumber, amount: result.amount, currency: result.currency });
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Subscription could not be created.');
    } finally {
      setBusy(false);
    }
  }

  async function handleUpgrade() {
    if (!targetPlanId) return;
    setBusy(true);
    setError(null);
    try {
      const result = await upgrade(targetPlanId);
      if (result.orderId) {
        setPendingOrder({ orderId: result.orderId, orderNumber: result.orderNumber ?? '', amount: result.amount ?? 0, currency: result.currency ?? '' });
      } else {
        setNotice('Your plan has been upgraded.');
      }
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Upgrade failed.');
    } finally {
      setBusy(false);
    }
  }

  async function handleDowngrade() {
    if (!targetPlanId) return;
    setBusy(true);
    setError(null);
    try {
      await downgrade(targetPlanId);
      setNotice('Downgrade scheduled for the end of the current period.');
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Downgrade failed.');
    } finally {
      setBusy(false);
    }
  }

  async function handleCancel() {
    setBusy(true);
    setError(null);
    try {
      await cancel(cancelImmediate);
      setNotice(cancelImmediate ? 'Subscription cancelled.' : 'Subscription will end at the end of the current period.');
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Cancellation failed.');
    } finally {
      setBusy(false);
    }
  }

  async function handlePause() {
    setBusy(true);
    setError(null);
    try {
      await pause();
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Pause failed.');
    } finally {
      setBusy(false);
    }
  }

  async function handleResume() {
    setBusy(true);
    setError(null);
    try {
      await resume();
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Resume failed.');
    } finally {
      setBusy(false);
    }
  }

  async function handleRenew() {
    setBusy(true);
    setError(null);
    try {
      const result = await renew();
      if (result.orderId) {
        setPendingOrder({ orderId: result.orderId, orderNumber: result.orderNumber ?? '', amount: result.amount ?? 0, currency: result.currency ?? '' });
      }
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Renewal failed.');
    } finally {
      setBusy(false);
    }
  }

  async function handleReactivate() {
    setBusy(true);
    setError(null);
    try {
      const result = await reactivate();
      setPendingOrder({ orderId: result.orderId, orderNumber: result.orderNumber, amount: result.amount, currency: result.currency });
      await load();
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : 'Reactivation failed.');
    } finally {
      setBusy(false);
    }
  }

  const isActive = access?.status === 'Active' || access?.status === 'Trialing';
  const isPaused = access?.status === 'Paused';
  const isLapsed = access?.status === 'Cancelled' || access?.status === 'Expired';

  return (
    <main className="memberships-page">
      <div className="eyebrow">Membership</div>
      <h1>Your membership</h1>
      <p className="admin-lead">Manage your plan, billing, and access. Entitlements are enforced on the server.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {notice && <p className="membership-notice" role="status">{notice}</p>}

      {pendingOrder && (
        <div className="gradebook-panel membership-pending">
          <h3>Payment required</h3>
          <p>Order {pendingOrder.orderNumber} · {money(pendingOrder.amount, pendingOrder.currency)}</p>
          <div className="gradebook-actions">
            <button className="button button-primary" type="button" disabled={busy} onClick={payPendingOrder}>
              {busy ? 'Redirecting…' : 'Pay now'}
            </button>
          </div>
        </div>
      )}

      <section className="gradebook-panel">
        <h2>Current membership</h2>
        {!access?.hasMembership && <p className="certificate-note">You do not have an active membership yet. Choose a plan below to get started.</p>}
        {access?.hasMembership && (
          <>
            <div className="membership-current">
              <div>
                <span className="membership-label">Plan</span>
                <strong>{access.planName}</strong>
                <span className={`membership-badge tone-${STATUS_TONE[access.status ?? ''] ?? 'muted'}`}>{access.status}</span>
              </div>
              <div>
                <span className="membership-label">Billing</span>
                <strong>{access.interval}</strong>
              </div>
              <div>
                <span className="membership-label">Current period ends</span>
                <strong>{formatDate(access.currentPeriodEndUtc)}</strong>
              </div>
              <div>
                <span className="membership-label">Access</span>
                <strong>{access.isEntitled ? 'Active' : 'Inactive'}</strong>
              </div>
            </div>
            {access.trialEndsAtUtc && <p className="certificate-note">Trial ends {formatDate(access.trialEndsAtUtc)}.</p>}
            {access.gracePeriodEndsAtUtc && <p className="membership-warn">Payment failed. Access continues until {formatDate(access.gracePeriodEndsAtUtc)}.</p>}
            {access.cancelAtPeriodEnd && <p className="membership-warn">Your subscription is set to end on {formatDate(access.currentPeriodEndUtc)}.</p>}
            {access.pendingPlanName && <p className="certificate-note">Change to {access.pendingPlanName} scheduled for {formatDate(access.pendingChangeAtUtc)}.</p>}
            <div className="membership-meta">
              <span>Auto-renew: {access.autoRenew ? 'On' : 'Off'}</span>
              <span>Certificate eligibility: {access.certificateEligible ? 'Eligible' : 'Not eligible'}</span>
              <span>Course access: {access.accessLimit === null ? 'All courses' : `${access.accessLimit} course limit`}</span>
            </div>
            {access.features.length > 0 && (
              <ul className="membership-features">
                {access.features.map((feature) => <li key={feature}><span aria-hidden="true"><Check size={14} /></span> {feature}</li>)}
              </ul>
            )}
            <div className="gradebook-actions membership-actions">
              {(isActive || access.status === 'PastDue') && !access.cancelAtPeriodEnd && (
                <>
                  <button className="button" type="button" disabled={busy} onClick={handleRenew}>Renew now</button>
                  {access.canPause && !isPaused && <button className="button" type="button" disabled={busy} onClick={handlePause}>Pause</button>}
                  <button className="button button-danger" type="button" disabled={busy} onClick={handleCancel}>Cancel</button>
                </>
              )}
              {isPaused && <button className="button button-primary" type="button" disabled={busy} onClick={handleResume}>Resume</button>}
              {isLapsed && <button className="button button-primary" type="button" disabled={busy} onClick={handleReactivate}>Reactivate</button>}
            </div>
            {isActive && (
              <label className="checkbox-field membership-cancel-toggle">
                <input type="checkbox" checked={cancelImmediate} onChange={(e) => setCancelImmediate(e.target.checked)} />
                Cancel immediately (otherwise access continues until the period ends)
              </label>
            )}
          </>
        )}
      </section>

      <section className="gradebook-panel">
        <h2>Change plan</h2>
        <p className="certificate-note">Upgrades are prorated and charged immediately. Downgrades take effect at the end of the current period.</p>
        <div className="membership-change">
          <label className="field">Target plan
            <select value={targetPlanId} onChange={(e) => setTargetPlanId(e.target.value)}>
              {plans.filter((plan) => plan.id !== access?.planSlug).map((plan) => (
                <option key={plan.id} value={plan.id}>{plan.name}</option>
              ))}
            </select>
          </label>
          <div className="gradebook-actions">
            <button className="button button-primary" type="button" disabled={busy || !targetPlanId} onClick={handleUpgrade}>Upgrade</button>
            <button className="button" type="button" disabled={busy || !targetPlanId} onClick={handleDowngrade}>Downgrade</button>
          </div>
        </div>
      </section>

      <section className="gradebook-panel">
        <div className="membership-section-head">
          <h2>Compare plans</h2>
          <div className="pub-billing-toggle" role="group" aria-label="Billing period">
            <button className={!annual ? 'is-active' : ''} onClick={() => setAnnual(false)} type="button">Monthly</button>
            <button className={annual ? 'is-active' : ''} onClick={() => setAnnual(true)} type="button">Yearly</button>
          </div>
        </div>
        <div className="membership-plan-grid">
          {plans.map((plan) => {
            const price = annual && plan.yearlyPrice ? plan.yearlyPrice : plan.monthlyPrice;
            return (
              <article key={plan.id} className={`membership-plan-card ${plan.isFeatured ? 'is-featured' : ''}`}>
                <h3>{plan.name}</h3>
                <p className="membership-price">{money(price, plan.currency)}{annual && plan.yearlyPrice ? '/yr' : '/mo'}</p>
                <p className="membership-tagline">{plan.tagline}</p>
                <ul className="membership-features">
                  {plan.features.map((feature) => <li key={feature}><span aria-hidden="true"><Check size={14} /></span> {feature}</li>)}
                </ul>
                <p className="membership-small">Trial: {plan.trialDays > 0 ? `${plan.trialDays} days` : 'None'} · Access: {plan.accessLimit === null ? 'Unlimited' : plan.accessLimit}</p>
                <button className="button button-primary" type="button" disabled={busy} onClick={() => handleSubscribe(plan)}>
                  {plan.monthlyPrice === 0 ? 'Start free' : 'Subscribe'}
                </button>
              </article>
            );
          })}
        </div>
      </section>

      <section className="gradebook-panel">
        <h2>Subscription history</h2>
        {history.length === 0 ? <p className="certificate-note">No subscription history yet.</p> : (
          <table className="gradebook-table">
            <thead><tr><th>Plan</th><th>Status</th><th>Billing</th><th>Price</th><th>Period end</th><th>Started</th></tr></thead>
            <tbody>
              {history.map((item) => (
                <tr key={item.id}>
                  <td>{item.planName}</td>
                  <td><span className={`membership-badge tone-${STATUS_TONE[item.status] ?? 'muted'}`}>{item.status}</span></td>
                  <td>{item.interval}</td>
                  <td>{money(item.price, item.currency)}</td>
                  <td>{formatDate(item.currentPeriodEndUtc)}</td>
                  <td>{formatDate(item.createdAtUtc)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>

      <section className="gradebook-panel">
        <h2>Billing information</h2>
        {invoices.length === 0 ? <p className="certificate-note">No invoices yet.</p> : (
          <table className="gradebook-table">
            <thead><tr><th>Invoice</th><th>Amount</th><th>Status</th><th>Period</th><th>Issued</th><th>Paid</th></tr></thead>
            <tbody>
              {invoices.map((invoice) => (
                <tr key={invoice.id}>
                  <td>{invoice.invoiceNumber}</td>
                  <td>{money(invoice.amount, invoice.currency)}</td>
                  <td>{invoice.status}</td>
                  <td>{formatDate(invoice.billingPeriodStartUtc)} – {formatDate(invoice.billingPeriodEndUtc)}</td>
                  <td>{formatDate(invoice.issuedAtUtc)}</td>
                  <td>{formatDate(invoice.paidAtUtc)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        {access?.currentPeriodEndUtc && (
          <p className="certificate-note">
            Renewal information: {access.autoRenew ? 'renews automatically' : 'does not renew automatically'} on {formatDate(access.currentPeriodEndUtc)}.
          </p>
        )}
      </section>

      <Link className="text-link" to="/payments">View payment history <ArrowRight size={14} aria-hidden="true" /></Link>
    </main>
  );
}