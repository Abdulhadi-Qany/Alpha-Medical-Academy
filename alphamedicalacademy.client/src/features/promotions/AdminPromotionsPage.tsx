import { useCallback, useEffect, useState } from 'react';
import { ArrowRight } from 'lucide-react';
import './promotions.css';
import {
  adminApplications,
  adminCampaigns,
  adminCoupons,
  adminInstitutions,
  adminScholarships,
  allocateMember,
  archiveCoupon,
  closeScholarship,
  createCampaign,
  createCoupon,
  createInstitution,
  createScholarship,
  reviewApplication,
  setCampaignStatus,
  updateCoupon
} from './promotionsApi';
import type {
  AdminScholarshipApplication,
  Campaign,
  Coupon,
  CouponScope,
  CouponType,
  Institution,
  Scholarship
} from './promotionsApi';

type Tab = 'coupons' | 'campaigns' | 'scholarships' | 'applications' | 'institutions';

export function AdminPromotionsPage() {
  const [tab, setTab] = useState<Tab>('coupons');
  const [coupons, setCoupons] = useState<Coupon[]>([]);
  const [campaigns, setCampaigns] = useState<Campaign[]>([]);
  const [scholarships, setScholarships] = useState<Scholarship[]>([]);
  const [applications, setApplications] = useState<AdminScholarshipApplication[]>([]);
  const [institutions, setInstitutions] = useState<Institution[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [couponList, campaignList, scholarshipList, applicationList, institutionList] = await Promise.all([
        adminCoupons(),
        adminCampaigns(),
        adminScholarships(),
        adminApplications(),
        adminInstitutions()
      ]);
      setCoupons(couponList);
      setCampaigns(campaignList);
      setScholarships(scholarshipList);
      setApplications(applicationList);
      setInstitutions(institutionList);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Promotions could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void load(); }, [load]);

  function note(message: string) {
    setSuccess(message);
    setError(null);
    void load();
  }

  function fail(err: unknown, fallback: string) {
    setError(err instanceof Error ? err.message : fallback);
    setSuccess(null);
  }

  async function run(action: () => Promise<void>, fallback: string) {
    setBusy(true);
    try {
      await action();
    } catch (err) {
      fail(err, fallback);
    } finally {
      setBusy(false);
    }
  }

  async function handleCreateCoupon(form: HTMLFormElement) {
    const data = new FormData(form);
    await run(async () => {
      await createCoupon({
        code: String(data.get('code') ?? '').trim(),
        description: String(data.get('description') ?? '') || null,
        type: String(data.get('type')) as CouponType,
        value: Number(data.get('value')),
        scope: String(data.get('scope')) as CouponScope,
        minPurchaseAmount: Number(data.get('minPurchaseAmount') ?? 0),
        perUserLimit: Number(data.get('perUserLimit') ?? 1),
        isActive: data.get('isActive') === 'on'
      });
      form.reset();
      note('Coupon created.');
    }, 'The coupon could not be created.');
  }

  async function handleCreateCampaign(form: HTMLFormElement) {
    const data = new FormData(form);
    await run(async () => {
      await createCampaign({
        name: String(data.get('name') ?? '').trim(),
        description: String(data.get('description') ?? '') || null,
        startsAtUtc: new Date(String(data.get('startsAtUtc'))).toISOString(),
        endsAtUtc: new Date(String(data.get('endsAtUtc'))).toISOString(),
        discountType: String(data.get('discountType')) as CouponType,
        discountValue: Number(data.get('discountValue')),
        status: 'Active'
      });
      form.reset();
      note('Campaign created.');
    }, 'The campaign could not be created.');
  }

  async function handleCreateScholarship(form: HTMLFormElement) {
    const data = new FormData(form);
    await run(async () => {
      await createScholarship({
        name: String(data.get('name') ?? '').trim(),
        description: String(data.get('description') ?? '') || null,
        type: String(data.get('type')) === 'Full' ? 'Full' : 'Partial',
        coveragePercent: Number(data.get('coveragePercent')),
        durationMonths: Number(data.get('durationMonths') ?? 12),
        startsAtUtc: new Date(String(data.get('startsAtUtc'))).toISOString(),
        endsAtUtc: new Date(String(data.get('endsAtUtc'))).toISOString(),
        applicationOpen: data.get('applicationOpen') === 'on',
        status: 'Active'
      });
      form.reset();
      note('Scholarship created.');
    }, 'The scholarship could not be created.');
  }

  async function handleCreateInstitution(form: HTMLFormElement) {
    const data = new FormData(form);
    await run(async () => {
      const seats = Number(data.get('allocatedSeats'));
      await createInstitution(
        String(data.get('name') ?? '').trim(),
        String(data.get('type')) as Institution['type'],
        String(data.get('contactEmail') ?? '') || undefined,
        Number.isFinite(seats) && seats > 0 ? seats : null
      );
      form.reset();
      note('Institution created.');
    }, 'The institution could not be created.');
  }

  const tabs: { key: Tab; label: string }[] = [
    { key: 'coupons', label: 'Coupons' },
    { key: 'campaigns', label: 'Campaigns' },
    { key: 'scholarships', label: 'Scholarships' },
    { key: 'applications', label: `Applications (${applications.length})` },
    { key: 'institutions', label: 'Institutions' }
  ];

  return (
    <main className="checkout-page">
      <div className="eyebrow">Finance</div>
      <h1>Promotions &amp; scholarships</h1>
      <p className="admin-lead">Create discount codes, seasonal campaigns, tuition awards, and institutional partnerships.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="promo-tabs">
        {tabs.map((item) => (
          <button
            key={item.key}
            type="button"
            className={tab === item.key ? 'is-active' : ''}
            onClick={() => setTab(item.key)}
          >
            {item.label}
          </button>
        ))}
      </div>

      {loading && <p className="promo-empty">Loading…</p>}

      {tab === 'coupons' && (
        <>
          <form className="promo-form" onSubmit={(e) => { e.preventDefault(); void handleCreateCoupon(e.currentTarget); }}>
            <label className="field">Code
              <input name="code" required placeholder="WELCOME10" />
            </label>
            <label className="field">Type
              <select name="type" defaultValue="Percentage">
                <option value="Percentage">Percentage</option>
                <option value="FixedAmount">Fixed amount</option>
              </select>
            </label>
            <label className="field">Value
              <input name="value" type="number" step="0.01" min="0" required defaultValue="10" />
            </label>
            <label className="field">Scope
              <select name="scope" defaultValue="All">
                <option value="All">All products</option>
                <option value="Course">Specific courses</option>
                <option value="Category">Category</option>
                <option value="Membership">Membership plan</option>
              </select>
            </label>
            <label className="field">Min purchase
              <input name="minPurchaseAmount" type="number" step="0.01" min="0" defaultValue="0" />
            </label>
            <label className="field">Per-user limit
              <input name="perUserLimit" type="number" min="1" defaultValue="1" />
            </label>
            <label className="field promo-form-wide">Description
              <input name="description" placeholder="Optional internal note" />
            </label>
            <label className="checkbox-field promo-form-wide">
              <input name="isActive" type="checkbox" defaultChecked />
              Active immediately
            </label>
            <div className="promo-form-wide">
              <button className="button button-primary" type="submit" disabled={busy}>Create coupon</button>
            </div>
          </form>

          {coupons.length === 0 ? <p className="promo-empty">No coupons yet.</p> : (
            <table className="promo-table">
              <thead><tr><th>Code</th><th>Type</th><th>Value</th><th>Scope</th><th>Min</th><th>Status</th><th /></tr></thead>
              <tbody>
                {coupons.map((coupon) => (
                  <tr key={coupon.id}>
                    <td><strong>{coupon.code}</strong></td>
                    <td>{coupon.type}</td>
                    <td>{coupon.value} {coupon.currency}</td>
                    <td>{coupon.scope}</td>
                    <td>{coupon.minPurchaseAmount}</td>
                    <td><span className={`promo-badge ${coupon.isActive ? 'badge-active' : 'badge-draft'}`}>{coupon.isActive ? 'Active' : 'Inactive'}</span></td>
                    <td>
                      <div className="promo-actions">
                        {coupon.isActive && (
                          <button
                            className="button button-quiet"
                            type="button"
                            disabled={busy}
                            onClick={() => void run(async () => { await archiveCoupon(coupon.id); note('Coupon archived.'); }, 'The coupon could not be archived.')}
                          >
                            Archive
                          </button>
                        )}
                        <button
                          className="button button-quiet"
                          type="button"
                          disabled={busy}
                          onClick={() => {
                            const value = window.prompt(`New value for ${coupon.code}`, String(coupon.value));
                            if (value === null) return;
                            void run(async () => {
                              await updateCoupon(coupon.id, {
                                code: coupon.code,
                                description: coupon.description,
                                type: coupon.type,
                                value: Number(value),
                                currency: coupon.currency,
                                scope: coupon.scope,
                                minPurchaseAmount: coupon.minPurchaseAmount,
                                maxDiscountAmount: coupon.maxDiscountAmount,
                                startsAtUtc: coupon.startsAtUtc,
                                expiresAtUtc: coupon.expiresAtUtc,
                                usageLimit: coupon.usageLimit,
                                perUserLimit: coupon.perUserLimit,
                                firstPurchaseOnly: coupon.firstPurchaseOnly,
                                membershipPlanId: coupon.membershipPlanId,
                                isActive: coupon.isActive,
                                courseIds: coupon.courseIds,
                                categoryIds: coupon.categoryIds
                              });
                              note('Coupon updated.');
                            }, 'The coupon could not be updated.');
                          }}
                        >
                          Edit
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

      {tab === 'campaigns' && (
        <>
          <form className="promo-form" onSubmit={(e) => { e.preventDefault(); void handleCreateCampaign(e.currentTarget); }}>
            <label className="field promo-form-wide">Name
              <input name="name" required placeholder="Winter Clinical Skills" />
            </label>
            <label className="field">Discount type
              <select name="discountType" defaultValue="Percentage">
                <option value="Percentage">Percentage</option>
                <option value="FixedAmount">Fixed amount</option>
              </select>
            </label>
            <label className="field">Value
              <input name="discountValue" type="number" step="0.01" min="0" required defaultValue="20" />
            </label>
            <label className="field">Starts
              <input name="startsAtUtc" type="datetime-local" required />
            </label>
            <label className="field">Ends
              <input name="endsAtUtc" type="datetime-local" required />
            </label>
            <label className="field promo-form-wide">Description
              <input name="description" />
            </label>
            <div className="promo-form-wide">
              <button className="button button-primary" type="submit" disabled={busy}>Create campaign</button>
            </div>
          </form>

          {campaigns.length === 0 ? <p className="promo-empty">No campaigns yet.</p> : (
            <table className="promo-table">
              <thead><tr><th>Name</th><th>Discount</th><th>Window</th><th>Status</th><th /></tr></thead>
              <tbody>
                {campaigns.map((campaign) => (
                  <tr key={campaign.id}>
                    <td><strong>{campaign.name}</strong></td>
                    <td>{campaign.discountType === 'Percentage' ? `${campaign.discountValue}%` : `${campaign.discountValue} ${campaign.currency}`}</td>
                    <td>{new Date(campaign.startsAtUtc).toLocaleDateString()} <ArrowRight size={13} aria-hidden="true" /> {new Date(campaign.endsAtUtc).toLocaleDateString()}</td>
                    <td><span className={`promo-badge badge-${campaign.status.toLowerCase()}`}>{campaign.status}</span></td>
                    <td>
                      <select
                        value={campaign.status}
                        disabled={busy}
                        onChange={(e) => void run(async () => {
                          await setCampaignStatus(campaign.id, e.target.value as Campaign['status']);
                          note('Campaign status updated.');
                        }, 'The campaign status could not be changed.')}
                      >
                        <option value="Draft">Draft</option>
                        <option value="Scheduled">Scheduled</option>
                        <option value="Active">Active</option>
                        <option value="Completed">Completed</option>
                        <option value="Cancelled">Cancelled</option>
                      </select>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

      {tab === 'scholarships' && (
        <>
          <form className="promo-form" onSubmit={(e) => { e.preventDefault(); void handleCreateScholarship(e.currentTarget); }}>
            <label className="field promo-form-wide">Name
              <input name="name" required placeholder="Merit Scholarship" />
            </label>
            <label className="field">Type
              <select name="type" defaultValue="Partial">
                <option value="Partial">Partial</option>
                <option value="Full">Full</option>
              </select>
            </label>
            <label className="field">Coverage %
              <input name="coveragePercent" type="number" step="1" min="0" max="100" required defaultValue="50" />
            </label>
            <label className="field">Duration (months)
              <input name="durationMonths" type="number" min="1" defaultValue="12" />
            </label>
            <label className="field">Starts
              <input name="startsAtUtc" type="datetime-local" required />
            </label>
            <label className="field">Ends
              <input name="endsAtUtc" type="datetime-local" required />
            </label>
            <label className="field promo-form-wide">Description
              <input name="description" />
            </label>
            <label className="checkbox-field promo-form-wide">
              <input name="applicationOpen" type="checkbox" defaultChecked />
              Accept applications
            </label>
            <div className="promo-form-wide">
              <button className="button button-primary" type="submit" disabled={busy}>Create scholarship</button>
            </div>
          </form>

          {scholarships.length === 0 ? <p className="promo-empty">No scholarships yet.</p> : (
            <table className="promo-table">
              <thead><tr><th>Name</th><th>Type</th><th>Coverage</th><th>Closes</th><th>Status</th><th /></tr></thead>
              <tbody>
                {scholarships.map((scholarship) => (
                  <tr key={scholarship.id}>
                    <td><strong>{scholarship.name}</strong></td>
                    <td>{scholarship.type}</td>
                    <td>{scholarship.coveragePercent}%</td>
                    <td>{new Date(scholarship.endsAtUtc).toLocaleDateString()}</td>
                    <td><span className={`promo-badge badge-${(scholarship.status ?? 'Draft').toLowerCase()}`}>{scholarship.status ?? 'Draft'}</span></td>
                    <td>
                      {(scholarship.status ?? 'Draft') !== 'Closed' && (
                        <button
                          className="button button-quiet"
                          type="button"
                          disabled={busy}
                          onClick={() => void run(async () => { await closeScholarship(scholarship.id); note('Scholarship closed.'); }, 'The scholarship could not be closed.')}
                        >
                          Close
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

      {tab === 'applications' && (
        <>
          <div className="promotions-toolbar">
            <button className="button button-outline" type="button" onClick={() => void load()}>Refresh</button>
          </div>
          {applications.length === 0 ? <p className="promo-empty">No applications yet.</p> : (
            <table className="promo-table">
              <thead><tr><th>Student</th><th>Scholarship</th><th>Status</th><th>Statement</th><th /></tr></thead>
              <tbody>
                {applications.map((application) => (
                  <tr key={application.id}>
                    <td><strong>{application.studentName}</strong><br />{application.studentEmail}</td>
                    <td>{application.scholarshipName}</td>
                    <td><span className={`promo-badge badge-${application.status.toLowerCase()}`}>{application.status}</span></td>
                    <td>{application.statement || '—'}</td>
                    <td>
                      {(application.status === 'Submitted' || application.status === 'UnderReview') && (
                        <div className="promo-actions">
                          <button
                            className="button button-primary"
                            type="button"
                            disabled={busy}
                            onClick={() => void run(async () => { await reviewApplication(application.id, true, 'Approved', null); note('Application approved.'); }, 'The application could not be approved.')}
                          >
                            Approve
                          </button>
                          <button
                            className="button button-quiet"
                            type="button"
                            disabled={busy}
                            onClick={() => {
                              const notes = window.prompt('Reason for rejection', 'Does not meet criteria');
                              if (notes === null) return;
                              void run(async () => { await reviewApplication(application.id, false, notes); note('Application rejected.'); }, 'The application could not be rejected.');
                            }}
                          >
                            Reject
                          </button>
                        </div>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

      {tab === 'institutions' && (
        <>
          <form className="promo-form" onSubmit={(e) => { e.preventDefault(); void handleCreateInstitution(e.currentTarget); }}>
            <label className="field promo-form-wide">Name
              <input name="name" required placeholder="City Teaching Hospital" />
            </label>
            <label className="field">Type
              <select name="type" defaultValue="Hospital">
                <option value="Hospital">Hospital</option>
                <option value="MedicalInstitution">Medical institution</option>
                <option value="University">University</option>
                <option value="TrainingOrganization">Training organisation</option>
                <option value="Other">Other</option>
              </select>
            </label>
            <label className="field">Seats
              <input name="allocatedSeats" type="number" min="1" placeholder="Unlimited" />
            </label>
            <label className="field">Contact email
              <input name="contactEmail" type="email" />
            </label>
            <div className="promo-form-wide">
              <button className="button button-primary" type="submit" disabled={busy}>Create institution</button>
            </div>
          </form>

          {institutions.length === 0 ? <p className="promo-empty">No institutions yet.</p> : (
            <table className="promo-table">
              <thead><tr><th>Name</th><th>Type</th><th>Seats</th><th>Status</th><th /></tr></thead>
              <tbody>
                {institutions.map((institution) => (
                  <tr key={institution.id}>
                    <td><strong>{institution.name}</strong></td>
                    <td>{institution.type}</td>
                    <td>{institution.allocatedSeats ?? 'Unlimited'}</td>
                    <td><span className={`promo-badge badge-${institution.status.toLowerCase()}`}>{institution.status}</span></td>
                    <td>
                      <button
                        className="button button-quiet"
                        type="button"
                        disabled={busy}
                        onClick={() => {
                          const studentId = window.prompt(`Student user id to allocate a seat for ${institution.name}`);
                          if (!studentId) return;
                          void run(async () => { await allocateMember(institution.id, studentId.trim()); note('Seat allocated and member enrolled.'); }, 'The seat could not be allocated.');
                        }}
                      >
                        Allocate seat
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </>
      )}

    </main>
  );
}