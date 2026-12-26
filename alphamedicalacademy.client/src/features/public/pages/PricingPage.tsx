import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { getMembershipPlans } from '../api';
import { PlanCard, StateSection } from '../components';
import { errorMessage } from '../utils';
import { useSeo } from '../useSeo';
import type { MembershipPlan } from '../types';

function usePlans() {
  const [plans, setPlans] = useState<MembershipPlan[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    getMembershipPlans()
      .then((result) => {
        if (!active) return;
        setPlans(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Plans could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  return {
    plans,
    state,
    error,
    retry: () => {
      setState('loading');
      setReloadKey((key) => key + 1);
    },
  };
}

export function PricingPage() {
  const { plans, state, error, retry } = usePlans();
  const [annual, setAnnual] = useState(false);

  useSeo({
    title: 'Pricing — Alpha Medical Academy',
    description: 'Simple, transparent pricing for healthcare learning. Compare free, professional, and institution membership plans.',
    canonicalPath: '/pricing',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero pub-page-hero-center">
        <div className="eyebrow">Pricing</div>
        <h1>Invest in your knowledge.</h1>
        <p className="pub-page-lead">Start free, or unlock the full library with a plan that fits the way you learn.</p>
        <div className="pub-billing-toggle" role="group" aria-label="Billing period">
          <button className={!annual ? 'is-active' : ''} onClick={() => setAnnual(false)} type="button">Monthly</button>
          <button className={annual ? 'is-active' : ''} onClick={() => setAnnual(true)} type="button">
            Yearly <span className="pub-billing-save">save</span>
          </button>
        </div>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && <StateSection state="error" message={error ?? undefined} onRetry={retry} />}
        {state === 'ready' && plans.length === 0 && (
          <StateSection state="empty">
            <p>Pricing plans will appear here once they are configured.</p>
          </StateSection>
        )}
        {state === 'ready' && plans.length > 0 && (
          <div className="pub-plan-grid">
            {plans.map((plan) => (
              <PlanCard key={plan.slug} plan={annual && plan.yearlyPrice ? { ...plan, monthlyPrice: plan.yearlyPrice / 12 } : plan} />
            ))}
          </div>
        )}
        <p className="pub-pricing-note">
          Need a custom arrangement for your organisation? <Link className="text-link" to="/contact">Talk to our team <ArrowRight size={14} aria-hidden="true" /></Link>
        </p>
      </div>
    </div>
  );
}

export function MembershipPage() {
  const { plans, state, error, retry } = usePlans();

  useSeo({
    title: 'Membership — Alpha Medical Academy',
    description: 'Become a member of Alpha Medical Academy for unlimited course access, certificates, and priority support.',
    canonicalPath: '/membership',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero pub-page-hero-center">
        <div className="eyebrow">Membership</div>
        <h1>Learn without limits.</h1>
        <p className="pub-page-lead">Membership gives you the whole academy: every course, every certificate, and support when you need it.</p>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && <StateSection state="error" message={error ?? undefined} onRetry={retry} />}
        {state === 'ready' && plans.length === 0 && (
          <StateSection state="empty">
            <p>Membership plans will appear here once they are configured.</p>
          </StateSection>
        )}
        {state === 'ready' && plans.length > 0 && (
          <div className="pub-plan-grid">
            {plans.map((plan) => (
              <PlanCard key={plan.slug} plan={plan} />
            ))}
          </div>
        )}
        <div className="pub-membership-perks">
          <article>
            <h2>Unlimited learning</h2>
            <p>Every published course is included, with new material added throughout your membership.</p>
          </article>
          <article>
            <h2>Verifiable certificates</h2>
            <p>Earn completion certificates for each course and share them with a unique verification link.</p>
          </article>
          <article>
            <h2>Support that cares</h2>
            <p>Reach the academic team for help with content, progress, and certification questions.</p>
          </article>
        </div>
      </div>
    </div>
  );
}