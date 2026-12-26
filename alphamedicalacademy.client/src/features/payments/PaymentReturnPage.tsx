import { Link, useSearchParams } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';

export function PaymentReturnPage() {
  const [searchParams] = useSearchParams();
  const order = searchParams.get('order') ?? '';
  const status = searchParams.get('status');
  const succeeded = status === 'success';

  return (
    <main className="checkout-page">
      <div className="eyebrow">Checkout</div>
      <h1>{succeeded ? 'Payment received' : 'Payment not completed'}</h1>
      {order && <p className="admin-lead">Order {order}</p>}
      <p className="certificate-note">
        {succeeded
          ? 'Your payment is being verified. Course access is granted automatically once the payment is confirmed.'
          : 'The payment was not completed. You can retry from your payments page.'}
      </p>
      <Link className="text-link" to="/payments">View my payments <ArrowRight size={14} aria-hidden="true" /></Link>
    </main>
  );
}