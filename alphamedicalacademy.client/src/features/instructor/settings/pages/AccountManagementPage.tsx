import { useEffect, useState } from 'react';
import { Loader2, AlertCircle, CheckCircle, Shield, Calendar, AlertTriangle, Trash2, RotateCcw, DollarSign, BookOpen, Users, GraduationCap, ShieldCheck } from 'lucide-react';
import { getAccountStatus, requestAccountDeactivation, requestAccountDeletion, getLifecycleRequests, type AccountStatus, type AccountLifecycleRequest } from '../services/settingsApi';
import { PageHeader } from '../../../../components/ui';
import './AccountManagementPage.css';

const lifecycleStatusColors: Record<string, string> = {
  Draft: 'status-draft',
  Submitted: 'status-submitted',
  'Under Review': 'status-under-review',
  Approved: 'status-approved',
  Rejected: 'status-rejected',
  Completed: 'status-completed',
  Cancelled: 'status-cancelled',
};

export function AccountManagementPage() {
  const [account, setAccount] = useState<AccountStatus | null>(null);
  const [lifecycleRequests, setLifecycleRequests] = useState<AccountLifecycleRequest[]>([]);
  const [loading, setLoading] = useState(true);
  const [actionLoading, setActionLoading] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [deactivationReason, setDeactivationReason] = useState('');
  const [deletionReason, setDeletionReason] = useState('');
  const [confirmDeletion, setConfirmDeletion] = useState(false);

  useEffect(() => {
    let active = true;
    Promise.all([
      getAccountStatus(),
      getLifecycleRequests(),
    ])
      .then(([accountData, lifecycleData]) => {
        if (active) {
          setAccount(accountData);
          setLifecycleRequests(lifecycleData);
        }
      })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load account status'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleDeactivation() {
    if (!deactivationReason.trim()) {
      setError('Please provide a reason for deactivation');
      return;
    }
    setActionLoading('deactivation');
    setError(null);
    setSuccess(null);
    try {
      const result = await requestAccountDeactivation(deactivationReason);
      setLifecycleRequests(prev => [result, ...prev]);
      setSuccess('Account deactivation requested. It will be reviewed by administrators.');
      setDeactivationReason('');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to request deactivation');
    } finally {
      setActionLoading(null);
    }
  }

  async function handleDeletion() {
    if (!confirmDeletion) {
      setError('Please confirm you understand this action is irreversible');
      return;
    }
    if (!deletionReason.trim()) {
      setError('Please provide a reason for deletion');
      return;
    }
    setActionLoading('deletion');
    setError(null);
    setSuccess(null);
    try {
      const result = await requestAccountDeletion(deletionReason);
      setLifecycleRequests(prev => [result, ...prev]);
      setSuccess('Account deletion requested. This will be reviewed by administrators.');
      setDeletionReason('');
      setConfirmDeletion(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to request deletion');
    } finally {
      setActionLoading(null);
    }
  }

  function getLifecycleStateLabel(state: number): string {
    switch (state) {
      case 0: return 'Pending';
      case 1: return 'Active';
      case 2: return 'Suspended';
      case 3: return 'Deactivated';
      case 4: return 'Deleted';
      default: return 'Unknown';
    }
  }

  function getLifecycleStateColor(state: number): string {
    switch (state) {
      case 0: return 'status-warning';
      case 1: return 'status-success';
      case 2: return 'status-warning';
      case 3: return 'status-error';
      case 4: return 'status-error';
      default: return '';
    }
  }

  function formatDate(dateString: string | undefined): string {
    if (!dateString) return 'Never';
    return new Date(dateString).toLocaleDateString(undefined, { dateStyle: 'medium', timeStyle: 'short' });
  }

  if (loading) {
    return (
      <div className="settings-page account-management-page">
        <PageHeader title="Account Status" subtitle="View account information, deactivation, and deletion requests" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading account status…</p></div>
      </div>
    );
  }

  if (!account) {
    return (
      <div className="settings-page account-management-page">
        <PageHeader title="Account Status" />
        <div className="alert alert-error" role="alert"><AlertCircle size={16} /> Failed to load account status</div>
      </div>
    );
  }

  return (
    <div className="settings-page account-management-page">
      <PageHeader
        title="Account Status"
        subtitle="View account information, deactivation, and deletion requests"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Account Status' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <section className="form-section">
        <div className="section-header">
          <h2>Account Overview</h2>
        </div>
        <div className="account-overview">
          <div className="account-avatar-section">
            <div className="account-avatar account-avatar-large">
              {(account.firstName?.[0] ?? account.lastName?.[0] ?? 'I').toUpperCase()}
            </div>
            <span className={`lifecycle-badge ${getLifecycleStateColor(account.lifecycleState)}`}>
              {getLifecycleStateLabel(account.lifecycleState)}
            </span>
          </div>
          <div className="account-info">
            <h3>{account.firstName} {account.lastName}</h3>
            <p className="account-email">{account.email}</p>
            <div className="account-meta">
              <span className="meta-item"><Calendar size={14} /> Member since {formatDate(account.createdAtUtc)}</span>
              <span className="meta-item"><Shield size={14} /> {account.emailConfirmed ? 'Email Verified' : 'Email Not Verified'}</span>
              {account.isVerified && <span className="meta-item verified"><ShieldCheck size={14} /> Verified Instructor</span>}
            </div>
          </div>
          <div className="account-status-indicators">
            <div className="status-indicator">
              <span className={`status-dot ${account.isDeactivated ? 'inactive' : 'active'}`} />
              <span>{account.isDeactivated ? 'Deactivated' : 'Active'}</span>
            </div>
            {account.deletionRequestedAtUtc && (
              <div className="status-indicator warning">
                <AlertTriangle size={14} />
                <span>Deletion Requested</span>
              </div>
            )}
          </div>
        </div>
      </section>

      <section className="form-section">
        <h2>Account Statistics</h2>
        <div className="stats-grid">
          <StatCard icon={<BookOpen size={24} />} label="Owned Courses" value={account.ownedCourses} />
          <StatCard icon={<Users size={24} />} label="Active Enrollments" value={account.activeEnrollments} />
          <StatCard icon={<DollarSign size={24} />} label="Pending Payouts" value={account.pendingPayouts} />
          <StatCard icon={<GraduationCap size={24} />} label="Upcoming Live Classes" value={account.upcomingLiveClasses} />
        </div>
      </section>

      <section className="form-section account-action-section deactivation">
        <div className="action-header">
          <div className="action-icon warning"><AlertTriangle size={24} /></div>
          <div>
            <h2>Temporary Deactivation</h2>
            <p>Deactivate your account temporarily. You can reactivate later by signing in.</p>
          </div>
        </div>
        <p className="section-description">Your profile, courses, and data will be hidden but preserved. You will not receive notifications.</p>
        <div className="action-details">
          <h4>What happens:</h4>
          <ul>
            <li>Your profile becomes invisible to students</li>
            <li>Your courses remain published but show as "Instructor Unavailable"</li>
            <li>You cannot sign in until reactivated</li>
            <li>Data is preserved and can be restored</li>
          </ul>
        </div>
        <textarea
          placeholder="Reason for deactivation (optional)"
          value={deactivationReason}
          onChange={(e) => setDeactivationReason(e.target.value)}
          rows={3}
          className="action-textarea"
        />
        <button
          className="button button-outline button-warning"
          onClick={handleDeactivation}
          disabled={actionLoading === 'deactivation'}
        >
          {actionLoading === 'deactivation' ? <> <Loader2 size={16} className="spin" /> Requesting… </> : <> <RotateCcw size={16} /> Request Deactivation </>}
        </button>
      </section>

      <section className="form-section account-action-section deletion">
        <div className="action-header">
          <div className="action-icon danger"><Trash2 size={24} /></div>
          <div>
            <h2>Permanent Account Deletion</h2>
            <p>Permanently delete your account and all associated data. This action cannot be undone.</p>
          </div>
        </div>
        <div className="deletion-warning">
          <AlertTriangle size={20} />
          <div>
            <strong>Warning:</strong> This will permanently delete:
            <ul>
              <li>Your instructor profile and all credentials</li>
              <li>All courses you own (students will lose access)</li>
              <li>All student data, grades, and communications</li>
              <li>Financial records and payout history</li>
              <li>Certificates issued to your students</li>
            </ul>
            <p>This action requires administrator approval and cannot be reversed.</p>
          </div>
        </div>
        <textarea
          placeholder="Reason for deletion (required)"
          value={deletionReason}
          onChange={(e) => setDeletionReason(e.target.value)}
          rows={3}
          className="action-textarea"
          required
        />
        <label className="confirm-checkbox">
          <input
            type="checkbox"
            checked={confirmDeletion}
            onChange={(e) => setConfirmDeletion(e.target.checked)}
          />
          <span>I understand this action is irreversible and requires administrator approval</span>
        </label>
        <button
          className="button button-danger"
          onClick={handleDeletion}
          disabled={actionLoading === 'deletion' || !confirmDeletion || !deletionReason.trim()}
        >
          {actionLoading === 'deletion' ? <> <Loader2 size={16} className="spin" /> Requesting… </> : <> <Trash2 size={16} /> Request Account Deletion </>}
        </button>
      </section>

      <section className="form-section">
        <h2>Account Lifecycle Requests</h2>
        <p className="section-description">Track the status of your deactivation and deletion requests</p>
        {lifecycleRequests.length === 0 ? (
          <div className="empty-state">
            <FileText size={48} />
            <h3>No requests</h3>
            <p>Your account lifecycle requests will appear here.</p>
          </div>
        ) : (
          <div className="lifecycle-history">
            {lifecycleRequests.map((req) => (
              <div key={req.id} className="lifecycle-item">
                <div className="lifecycle-info">
                  <div className="lifecycle-type">{req.requestType}</div>
                  <div className={`lifecycle-status ${lifecycleStatusColors[req.status] || ''}`}>
                    <span className="status-dot" />
                    {req.status}
                  </div>
                  <div className="lifecycle-details">
                    <span>Reason: {req.reason || 'Not specified'}</span>
                    <span>Requested: {formatDate(req.createdAtUtc)}</span>
                    {req.reviewedAtUtc && <span>Reviewed: {formatDate(req.reviewedAtUtc)}</span>}
                    {req.processedAtUtc && <span>Processed: {formatDate(req.processedAtUtc)}</span>}
                  </div>
                </div>
                {req.reviewNotes && (
                  <div className="review-notes">
                    <strong>Admin Notes:</strong> {req.reviewNotes}
                  </div>
                )}
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}

function StatCard({ icon, label, value }: { icon: React.ReactNode; label: string; value: number }) {
  return (
    <div className="stat-card">
      <div className="stat-icon">{icon}</div>
      <div className="stat-value">{value}</div>
      <div className="stat-label">{label}</div>
    </div>
  );
}

function FileText({ size = 16 }: { size?: number }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
      <polyline points="14 2 14 8 20 8" />
      <line x1="16" y1="13" x2="8" y2="13" />
      <line x1="16" y1="17" x2="8" y2="17" />
      <polyline points="10 9 9 9 8 9" />
    </svg>
  );
}