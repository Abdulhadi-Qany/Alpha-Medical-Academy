import { useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import '../promotions/promotions.css';
import {
  createOrder,
  payOrder
} from './paymentApi';
import { validateDiscount } from '../promotions/promotionsApi';
import type { OrderSummary, PaymentMethod, PayResult } from './paymentApi';

const METHODS: PaymentMethod[] = ['Manual', 'Card', 'BankTransfer', 'Wallet'];

// The payment method chosen by the customer maps to a server gateway provider name.
const PROVIDER_BY_METHOD: Record<PaymentMethod, string> = {
  Manual: 'Manual',
  Card: 'Stripe',
  BankTransfer: 'Manual',
  Wallet: 'HesabPay',
  Cash: 'Manual'
};

export function CheckoutPage() {
  const [searchParams] = useSearchParams();
  const courseId = searchParams.get('courseId') ?? '';
  const [method, setMethod] = useState<PaymentMethod>('Manual');
  const [terms, setTerms] = useState(false);
  const [couponCode, setCouponCode] = useState('');
  const [discount, setDiscount] = useState<{ discount: number; total: number; couponCode: string | null; campaignName: string | null } | null>(null);
  const [couponError, setCouponError] = useState<string | null>(null);
  const [order, setOrder] = useState<OrderSummary | null>(null);
  const [pay, setPay] = useState<PayResult | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleCheckCoupon() {
    if (!courseId) return;
    const code = couponCode.trim();
    if (!code) { setDiscount(null); setCouponError(null); return; }
    setCouponError(null);
    try {
      const preview = await validateDiscount([{ itemType: 'Course', courseId }], code);
      setDiscount({ discount: preview.discount, total: preview.total, couponCode: preview.couponCode, campaignName: preview.campaignName });
    } catch (err) {
      setDiscount(null);
      setCouponError(err instanceof Error ? err.message : 'That coupon could not be applied.');
    }
  }

  async function handleCreate() {
    if (!courseId) { setError('A course id is required (add ?courseId=… to the URL).'); return; }
    setBusy(true);
    setError(null);
    setPay(null);
    try {
      setOrder(await createOrder([{ itemType: 'Course', courseId }], method, terms, couponCode.trim() || null));
    } catch (err) {
      setError(err instanceof Error ? err.message : 'The order could not be created.');
    } finally {
      setBusy(false);
    }
  }

  async function handlePay() {
    if (!order) return;
    setBusy(true);
    setError(null);
    try {
      const idempotencyKey = `${order.id}-${Date.now()}`;
      const result = await payOrder(order.id, PROVIDER_BY_METHOD[method], idempotencyKey);
      // Hosted-checkout providers (e.g. HesabPay) redirect the customer to a provider-hosted page.
      if (result.checkoutUrl) {
        window.location.assign(result.checkoutUrl);
        return;
      }
      setPay(result);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Payment could not be initiated.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="checkout-page">
      <div className="eyebrow">Checkout</div>
      <h1>Secure checkout</h1>
      <p className="admin-lead">Prices are verified on the server. Course access is granted only after a verified payment.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      {!order && (
        <div className="gradebook-panel">
          <label className="field">Payment method
            <select value={method} onChange={(e) => setMethod(e.target.value as PaymentMethod)}>
              {METHODS.map((m) => <option key={m} value={m}>{m}</option>)}
            </select>
          </label>
          <label className="checkbox-field">
            <input type="checkbox" checked={terms} onChange={(e) => setTerms(e.target.checked)} />
            I accept the terms and conditions
          </label>
          <label className="field">Coupon code (optional)
            <div className="promo-actions">
              <input
                value={couponCode}
                onChange={(e) => setCouponCode(e.target.value.toUpperCase())}
                placeholder="WELCOME10"
              />
              <button className="button button-outline" type="button" onClick={() => void handleCheckCoupon()}>
                Apply
              </button>
            </div>
          </label>
          {couponError && <p className="catalog-error" role="alert">{couponError}</p>}
          {discount && (
            <p className="promo-feedback is-success" role="status">
              {discount.campaignName ? `Campaign ${discount.campaignName}` : `Coupon ${discount.couponCode}`} applied — {discount.discount.toFixed(2)} off, new total {discount.total.toFixed(2)}.
            </p>
          )}
          <div className="gradebook-actions">
            <button className="button button-primary" type="button" disabled={busy || !terms} onClick={handleCreate}>
              {busy ? 'Creating…' : 'Create order'}
            </button>
          </div>
        </div>
      )}

      {order && (
        <div className="gradebook-panel">
          <h3>Order {order.orderNumber}</h3>
          <table className="gradebook-table">
            <thead><tr><th>Item</th><th>Qty</th><th>Unit</th><th>Discount</th><th>Line total</th></tr></thead>
            <tbody>
              {order.items.map((item, index) => (
                <tr key={index}>
                  <td>{item.description}</td>
                  <td>{item.quantity}</td>
                  <td>{item.unitPrice.toFixed(2)}</td>
                  <td>{item.discountAmount.toFixed(2)}</td>
                  <td>{item.lineTotal.toFixed(2)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <div className="order-totals">
            <div><span>Subtotal</span><strong>{order.subtotalAmount.toFixed(2)} {order.currency}</strong></div>
            <div><span>Discount</span><strong>-{order.discountAmount.toFixed(2)}</strong></div>
            <div><span>Tax</span><strong>{order.taxAmount.toFixed(2)}</strong></div>
            <div className="order-total-final"><span>Final amount</span><strong>{order.totalAmount.toFixed(2)} {order.currency}</strong></div>
          </div>

          {!pay ? (
            <div className="gradebook-actions">
              <button className="button button-primary" type="button" disabled={busy} onClick={handlePay}>
                {busy ? 'Processing…' : `Pay ${order.totalAmount.toFixed(2)} ${order.currency}`}
              </button>
            </div>
          ) : (
            <div className="payment-result">
              <h3>Payment {pay.status}</h3>
              <p>Provider: {pay.provider} · Reference: {pay.providerReference ?? '—'}</p>
              {pay.instructions && <p className="payment-instructions">{pay.instructions}</p>}
              {pay.status === 'Pending' && <p className="certificate-note">Your payment is awaiting verification. Course access is granted once it is confirmed.</p>}
              {pay.status === 'Succeeded' && <p className="certificate-valid">Payment verified — your course access is now active.</p>}
              <Link className="text-link" to="/payments">View my payments <ArrowRight size={14} aria-hidden="true" /></Link>
            </div>
          )}
        </div>
      )}
    </main>
  );
}