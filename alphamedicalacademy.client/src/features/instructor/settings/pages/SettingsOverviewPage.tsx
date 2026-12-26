import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  User, Shield, Mail, Bell, Palette, Globe, Monitor, Link as LinkIcon,
  Database, AlertTriangle, GraduationCap, Wrench, CalendarDays, LifeBuoy,
  CheckCircle, AlertCircle, Clock, Settings, BookOpen, BarChart3
} from 'lucide-react';
import { getInstructorProfile } from '../../instructorApi';
import type { InstructorProfile } from '../../instructorApi';
import type { AccountStatus } from '../types';
import { getAccountStatus } from '../services/settingsApi';
import { PageHeader } from '../../../../components/ui';
import './SettingsOverview.css';

const settingsCategories = [
  {
    id: 'personal-information',
    title: 'Personal Information',
    description: 'Manage your name, email, phone, and profile photo',
    icon: User,
    path: '/instructor/settings/personal-information',
    status: 'Configured',
    statusVariant: 'success' as const,
  },
  {
    id: 'preferences',
    title: 'Account Preferences',
    description: 'Default dashboard, table sizes, display preferences',
    icon: Settings,
    path: '/instructor/settings/preferences',
    status: 'Default',
    statusVariant: 'default' as const,
  },
  {
    id: 'appearance',
    title: 'Appearance & Accessibility',
    description: 'Theme, density, motion, contrast, and focus settings',
    icon: Palette,
    path: '/instructor/settings/appearance',
    status: 'System Default',
    statusVariant: 'default' as const,
  },
  {
    id: 'language',
    title: 'Language & Localization',
    description: 'Interface language, date/time formats, RTL support',
    icon: Globe,
    path: '/instructor/settings/language',
    status: 'English (LTR)',
    statusVariant: 'info' as const,
  },
  {
    id: 'notifications',
    title: 'Notification Preferences',
    description: 'Choose what notifications you receive and how',
    icon: Bell,
    path: '/instructor/settings/notifications',
    status: 'All Enabled',
    statusVariant: 'success' as const,
  },
  {
    id: 'communications',
    title: 'Email & Communications',
    description: 'Marketing emails, product updates, community news',
    icon: Mail,
    path: '/instructor/settings/communications',
    status: 'Partially Enabled',
    statusVariant: 'warning' as const,
  },
  {
    id: 'security',
    title: 'Security & Login',
    description: 'Password, two-factor authentication, login history',
    icon: Shield,
    path: '/instructor/settings/security',
    status: 'Secure',
    statusVariant: 'success' as const,
  },
  {
    id: 'sessions',
    title: 'Active Sessions',
    description: 'View and manage your active device sessions',
    icon: Monitor,
    path: '/instructor/settings/sessions',
    status: '1 Active',
    statusVariant: 'info' as const,
  },
  {
    id: 'connected-accounts',
    title: 'Connected Accounts',
    description: 'Manage Google, Microsoft, and other OAuth connections',
    icon: LinkIcon,
    path: '/instructor/settings/connected-accounts',
    status: 'Email Only',
    statusVariant: 'default' as const,
  },
  {
    id: 'privacy',
    title: 'Privacy Settings',
    description: 'Profile visibility, data export, account lifecycle',
    icon: Database,
    path: '/instructor/settings/privacy',
    status: 'Private',
    statusVariant: 'default' as const,
  },
  {
    id: 'account',
    title: 'Account Status',
    description: 'Account info, deactivation, and deletion requests',
    icon: AlertTriangle,
    path: '/instructor/settings/account',
    status: 'Active',
    statusVariant: 'success' as const,
  },
  {
    id: 'teaching',
    title: 'Teaching Preferences',
    description: 'Teaching language, availability, course defaults',
    icon: GraduationCap,
    path: '/instructor/settings/teaching',
    status: 'Not Configured',
    statusVariant: 'warning' as const,
  },
  {
    id: 'workspace',
    title: 'Workspace & Productivity',
    description: 'Dashboard widgets, saved views, shortcuts, navigation',
    icon: Wrench,
    path: '/instructor/settings/workspace',
    status: 'Default',
    statusVariant: 'default' as const,
  },
  {
    id: 'calendar',
    title: 'Calendar & Scheduling',
    description: 'Timezone, calendar view, reminders, availability',
    icon: CalendarDays,
    path: '/instructor/settings/calendar',
    status: 'UTC / Monthly',
    statusVariant: 'info' as const,
  },
  {
    id: 'help',
    title: 'Help & Support',
    description: 'Documentation, FAQ, contact support, report issues',
    icon: LifeBuoy,
    path: '/instructor/settings/help',
    status: 'Available',
    statusVariant: 'info' as const,
  },
];

type StatusVariant = 'success' | 'warning' | 'info' | 'default';

function StatusBadge({ variant }: { variant: StatusVariant }) {
  const base = 'status-badge';
  const variants: Record<StatusVariant, string> = {
    success: 'status-badge-success',
    warning: 'status-badge-warning',
    info: 'status-badge-info',
    default: 'status-badge-default',
  };
  const icons: Record<StatusVariant, React.ReactNode> = {
    success: <CheckCircle size={12} />,
    warning: <AlertCircle size={12} />,
    info: <Clock size={12} />,
    default: <BookOpen size={12} />,
  };
  return (
    <span className={`${base} ${variants[variant]}`}>
      {icons[variant]} {variant.charAt(0).toUpperCase() + variant.slice(1)}
    </span>
  );
}

export function SettingsOverviewPage() {
  const [profile, setProfile] = useState<InstructorProfile | null>(null);
  const [accountStatus, setAccountStatus] = useState<AccountStatus | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    Promise.all([
      getInstructorProfile(),
      getAccountStatus(),
    ])
      .then(([profileData, statusData]) => {
        if (!active) return;
        setProfile(profileData);
        setAccountStatus(statusData);
      })
      .catch((err) => {
        if (active) setError(err instanceof Error ? err.message : 'Failed to load settings overview');
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => { active = false; };
  }, []);

  if (loading) {
    return (
      <div className="settings-overview">
        <div className="settings-loading" role="status">
          <div className="spinner" />
          <p>Loading settings overview…</p>
        </div>
      </div>
    );
  }

  if (error) {
    return (
      <div className="settings-overview">
        <div className="settings-error" role="alert">
          <AlertCircle size={24} />
          <p>{error}</p>
          <button className="button button-primary" onClick={() => window.location.reload()}>Retry</button>
        </div>
      </div>
    );
  }

  const lastSettingsUpdate = 'Recently';

  const profileCompletion = profile ? Math.round(
    [profile.name, profile.headline, profile.bio, profile.avatarUrl, profile.professionalTitle, profile.department]
      .filter(Boolean).length / 6 * 100
  ) : 0;

  return (
    <div className="settings-overview">
      <PageHeader
        title="Settings"
        subtitle="Manage your account, preferences, security, and teaching workspace"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings' },
        ]}
        actions={
          <div className="settings-header-meta">
            <div className="meta-item">
              <span className="meta-label">Last Updated</span>
              <span className="meta-value">{lastSettingsUpdate}</span>
            </div>
            <div className="meta-item">
              <span className="meta-label">Profile Completion</span>
              <span className="meta-value">{profileCompletion}%</span>
            </div>
          </div>
        }
      />

      {/* Account Summary Card */}
      <section className="settings-section account-summary" aria-labelledby="account-summary-heading">
        <h2 id="account-summary-heading" className="settings-section-title">Account Summary</h2>
        <div className="account-summary-card">
          <div className="account-avatar-section">
            {profile?.avatarUrl ? (
              <img src={profile.avatarUrl} alt="" className="account-avatar" />
            ) : (
              <div className="account-avatar account-avatar-fallback">
                {(profile?.name ?? accountStatus?.firstName ?? 'I').split(' ').map(p => p[0]).join('').slice(0, 2).toUpperCase()}
              </div>
            )}
            <div className="account-status-indicators">
              {accountStatus?.emailConfirmed && (
                <span className="status-indicator success" title="Email verified">
                  <CheckCircle size={14} />
                </span>
              )}
              {accountStatus?.isVerified && (
                <span className="status-indicator verified" title="Verified instructor">
                  <Shield size={14} />
                </span>
              )}
            </div>
          </div>
          <div className="account-info">
            <h3 className="account-name">{profile?.name ?? `${accountStatus?.firstName} ${accountStatus?.lastName}`}</h3>
            <p className="account-email">{accountStatus?.email}</p>
            <div className="account-badges">
              <span className={`badge ${accountStatus?.lifecycleState === 1 ? 'badge-success' : 'badge-warning'}`}>
                {accountStatus?.lifecycleState === 1 ? 'Active' : 'Pending Verification'}
              </span>
              {profile?.isPublished && <span className="badge badge-info">Published</span>}
              {profile?.publicationState && profile.publicationState !== 'Private' && (
                <span className="badge badge-default">{profile.publicationState}</span>
              )}
            </div>
          </div>
          <div className="account-actions">
            <Link to="/instructor/settings/personal-information" className="button button-outline">
              Edit Profile
            </Link>
            <Link to="/instructor/settings/security" className="button button-outline">
              Security
            </Link>
            <Link to="/instructor/profile" className="button button-primary">
              <BarChart3 size={16} /> Public Profile
            </Link>
          </div>
        </div>
      </section>

      {/* Recommendations */}
      <section className="settings-section recommendations" aria-labelledby="recommendations-heading">
        <h2 id="recommendations-heading" className="settings-section-title">Recommendations</h2>
        <div className="recommendations-grid">
          {!accountStatus?.emailConfirmed && (
            <RecommendationCard
              icon={<Mail />}
              title="Verify Your Email Address"
              description="Complete email verification to unlock all platform features and improve account security."
              action={{ label: 'Verify Email', to: '/instructor/settings/personal-information', primary: true }}
            />
          )}
          {profileCompletion < 80 && (
            <RecommendationCard
              icon={<User />}
              title="Complete Your Instructor Profile"
              description={`Your profile is ${profileCompletion}% complete. Add a bio, credentials, and photo to build trust with students.`}
              action={{ label: 'Complete Profile', to: '/instructor/profile', primary: true }}
            />
          )}
          {!accountStatus?.isVerified && (
            <RecommendationCard
              icon={<Shield />}
              title="Become a Verified Instructor"
              description="Submit verification documents to display the verified badge on your public profile and courses."
              action={{ label: 'Start Verification', to: '/instructor/profile/verification', primary: true }}
            />
          )}
          {profile?.publicationState !== 'Published' && (
            <RecommendationCard
              icon={<Globe />}
              title="Publish Your Public Profile"
              description="Make your profile visible to students and enable course enrollment inquiries."
              action={{ label: 'Publish Profile', to: '/instructor/profile/privacy', primary: true }}
            />
          )}
          {profileCompletion >= 80 && accountStatus?.emailConfirmed && (
            <RecommendationCard
              icon={<CheckCircle />}
              title="All Set!"
              description="Your account is well configured. Review other settings to optimize your teaching experience."
              action={{ label: 'Explore Settings', to: '/instructor/settings', primary: false }}
            />
          )}
        </div>
      </section>

      {/* Settings Categories */}
      <section className="settings-section categories" aria-labelledby="categories-heading">
        <h2 id="categories-heading" className="settings-section-title">Settings Categories</h2>
        <div className="categories-grid">
          {settingsCategories.map((category) => (
            <CategoryCard key={category.id} category={category} />
          ))}
        </div>
      </section>
    </div>
  );
}

function RecommendationCard({ icon, title, description, action }: {
  icon: React.ReactNode;
  title: string;
  description: string;
  action: { label: string; to: string; primary: boolean };
}) {
  return (
    <article className="recommendation-card">
      <div className="recommendation-icon">{icon}</div>
      <div className="recommendation-content">
        <h3>{title}</h3>
        <p>{description}</p>
      </div>
      <Link to={action.to} className={`button ${action.primary ? 'button-primary' : 'button-outline'}`}>
        {action.label}
      </Link>
    </article>
  );
}

function CategoryCard({ category }: { category: typeof settingsCategories[0] }) {
  const Icon = category.icon;
  return (
    <Link to={category.path} className="category-card">
      <div className="category-icon">
        <Icon size={24} />
      </div>
      <div className="category-content">
        <h3>{category.title}</h3>
        <p>{category.description}</p>
      </div>
      <div className="category-status">
        <StatusBadge variant={category.statusVariant} />
      </div>
    </Link>
  );
}