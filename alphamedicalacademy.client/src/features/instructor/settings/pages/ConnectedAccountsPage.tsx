import { useEffect, useState } from 'react';
import { Loader2, AlertCircle, CheckCircle, Link, Unlink, Shield, AlertTriangle, Mail, Check, X } from 'lucide-react';
import { getConnectedAccounts, disconnectAccount, type ConnectedAccount } from '../services/settingsApi';
import { PageHeader } from '../../../../components/ui';
import './ConnectedAccountsPage.css';

interface OAuthProvider {
  id: string;
  name: string;
  icon: React.ReactNode;
  color: string;
  description: string;
  scopes: string[];
}

const oauthProviders: OAuthProvider[] = [
  {
    id: 'google',
    name: 'Google',
    icon: (
      <svg width={24} height={24} viewBox="0 0 24 24">
        <path fill="#4285F4" d="M22.56 12.25c0-.78-.07-1.53-.2-2.25H12v4.26h5.92c-.26 1.37-1.04 2.53-2.21 3.31v2.77h3.57c2.08-1.92 3.28-4.74 3.28-8.09z"/>
        <path fill="#34A853" d="M12 23c2.97 0 5.46-.98 7.28-2.66l-3.57-2.77c-.98.66-2.23 1.06-3.71 1.06-2.86 0-5.29-1.93-6.16-4.53H2.18v2.84C3.99 20.53 7.7 23 12 23z"/>
        <path fill="#FBBC05" d="M5.84 14.09c-.22-.66-.35-1.36-.35-2.09s.13-1.43.35-2.09V7.07H2.18C1.43 8.55 1 10.22 1 12s.43 3.45 1.18 4.93l2.85-2.22.81-.62z"/>
        <path fill="#EA4335" d="M12 5.38c1.62 0 3.06.56 4.21 1.64l3.15-3.15C17.45 2.09 14.97 1 12 1 7.7 1 3.99 3.47 2.18 7.07l3.66 2.84c.87-2.6 3.3-4.53 6.16-4.53z"/>
      </svg>
    ),
    color: '#4285F4',
    description: 'Sign in with your Google account',
    scopes: ['email', 'profile'],
  },
  {
    id: 'microsoft',
    name: 'Microsoft',
    icon: (
      <svg width={24} height={24} viewBox="0 0 24 24">
        <path fill="#F25022" d="M0 0h12v12H0z"/>
        <path fill="#7FBA00" d="M12 0h12v12H12z"/>
        <path fill="#00A4EF" d="M0 12h12v12H0z"/>
        <path fill="#FFB900" d="M12 12h12v12H12z"/>
      </svg>
    ),
    color: '#0078D4',
    description: 'Sign in with your Microsoft account',
    scopes: ['email', 'profile', 'openid'],
  },
  {
    id: 'github',
    name: 'GitHub',
    icon: (
      <svg width={24} height={24} viewBox="0 0 24 24" fill="currentColor">
        <path d="M12 0C5.374 0 0 5.373 0 12c0 5.302 3.438 9.8 8.207 11.387.599.111.793-.261.793-.577v-2.234c-3.338.726-4.033-1.416-4.033-1.416-.546-1.387-1.333-1.756-1.333-1.756-1.089-.745.083-.729.083-.729 1.205.084 1.839 1.237 1.839 1.237 1.07 1.834 2.807 1.304 3.492.997.107-.775.418-1.305.762-1.604-2.665-.305-5.467-1.334-5.467-5.931 0-1.311.469-2.381 1.236-3.221-.124-.303-.536-1.524.117-3.176 0 0 1.008-.322 3.301 1.23A11.509 11.509 0 0112 5.803c1.02.005 2.047.138 3.006.404 2.291-1.552 3.297-1.23 3.297-1.23.653 1.653.242 2.874.118 3.176.77.84 1.235 1.911 1.235 3.221 0 4.609-2.807 5.624-5.921.43.372.823 1.102.823 2.222v3.293c0 .319.192.694.801.576C20.566 21.797 24 17.3 24 12c0-6.627-5.373-12-12-12z"/>
      </svg>
    ),
    color: '#24292E',
    description: 'Sign in with your GitHub account',
    scopes: ['read:user', 'user:email'],
  },
  {
    id: 'facebook',
    name: 'Facebook',
    icon: (
      <svg width={24} height={24} viewBox="0 0 24 24" fill="#1877F2">
        <path d="M24 12.073c0-6.627-5.373-12-12-12S0 5.446 0 12.073c0 5.992 3.875 10.984 9.067 11.832v-8.295H7.12V12h2.946v3.193h3.85V24h4.012v-9.807c0-3.597 2.19-5.573 5.394-5.573 1.532 0 2.848.223 3.224.326v3.48h-2.2c-1.723 0-2.052.935-2.052 2.3v2.25h3.98l-.522 3.193h-3.46V24h6.128c5.144-4.692 9.067-10.404 9.067-17.105C24 5.446 18.554 0 12 0S0 5.446 0 12.073z"/>
      </svg>
    ),
    color: '#1877F2',
    description: 'Sign in with your Facebook account',
    scopes: ['email', 'public_profile'],
  },
];

export function ConnectedAccountsPage() {
  const [accounts, setAccounts] = useState<ConnectedAccount[]>([]);
  const [loading, setLoading] = useState(true);
  const [disconnecting, setDisconnecting] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getConnectedAccounts()
      .then((data) => { if (active) setAccounts(data); })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load connected accounts'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleDisconnect(providerId: string) {
    const provider = oauthProviders.find(p => p.id === providerId);
    if (!confirm(`Disconnect ${provider?.name}? You'll need to sign in with email/password or another provider.`)) return;

    setDisconnecting(providerId);
    setError(null);
    setSuccess(null);
    try {
      await disconnectAccount(providerId);
      setAccounts(prev => prev.map(a => a.provider === providerId ? { ...a, isConnected: false, connectedAt: undefined } : a));
      setSuccess(`${provider?.name} disconnected successfully`);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to disconnect account');
    } finally {
      setDisconnecting(null);
    }
  }

  function handleConnect(_providerId: string) {
    // In production, this would redirect to the OAuth flow
    // window.location.href = `/api/auth/connect/${providerId}`;
  }

  const connectedCount = accounts.filter(a => a.isConnected).length;
  const hasPassword = true; // Would check from backend

  if (loading) {
    return (
      <div className="settings-page connected-accounts-page">
        <PageHeader title="Connected Accounts" subtitle="Manage Google, Microsoft, and other OAuth connections" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading connections…</p></div>
      </div>
    );
  }

  return (
    <div className="settings-page connected-accounts-page">
      <PageHeader
        title="Connected Accounts"
        subtitle="Manage Google, Microsoft, and other OAuth connections"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Connected Accounts' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <section className="form-section">
        <div className="section-header">
          <h2>Authentication Methods</h2>
          <div className="auth-summary">
            <span className="summary-item">
              <Shield size={14} /> {connectedCount} OAuth provider{connectedCount !== 1 ? 's' : ''} connected
            </span>
            <span className="summary-item">
              <Mail size={14} /> Email & Password {hasPassword ? <Check size={14} aria-label="Set" /> : <X size={14} aria-label="Not set" />}
            </span>
          </div>
        </div>
        <p className="section-description">Connect additional sign-in methods for easier access. You can disconnect at any time.</p>

        <div className="providers-grid">
          {oauthProviders.map((provider) => {
            const account = accounts.find(a => a.provider.toLowerCase() === provider.id);
            const isConnected = account?.isConnected ?? false;
            return (
              <article key={provider.id} className={`provider-card ${isConnected ? 'connected' : ''}`}>
                <div className="provider-header">
                  <div className="provider-icon" style={{ background: provider.color }}>
                    {provider.icon}
                  </div>
                  <div className="provider-info">
                    <h3>{provider.name}</h3>
                    <p>{provider.description}</p>
                  </div>
                </div>
                <div className="provider-status">
                  {isConnected ? (
                    <div className="connected-status">
                      <span className="status-badge connected">
                        <CheckCircle size={12} /> Connected
                      </span>
                      {account?.connectedAt && (
                        <span className="connected-since">Since {new Date(account.connectedAt).toLocaleDateString()}</span>
                      )}
                    </div>
                  ) : (
                    <span className="status-badge disconnected">
                      <Link size={12} /> Not Connected
                    </span>
                  )}
                </div>
                <div className="provider-actions">
                  {isConnected ? (
                    <button
                      className="button button-danger button-sm"
                      onClick={() => handleDisconnect(provider.id)}
                      disabled={disconnecting === provider.id}
                    >
                      {disconnecting === provider.id ? <> <Loader2 size={14} className="spin" /> Disconnecting… </> : <> <Unlink size={14} /> Disconnect </>}
                    </button>
                  ) : (
                    <button
                      className="button button-primary button-sm"
                      onClick={() => handleConnect(provider.id)}
                    >
                      <Link size={14} /> Connect
                    </button>
                  )}
                </div>
                {isConnected && account?.scopes && account.scopes.length > 0 && (
                  <div className="provider-scopes">
                    <span className="scopes-label">Permissions:</span>
                    {account.scopes.map((scope: string) => (
                      <span key={scope} className="scope-tag">{scope}</span>
                    ))}
                  </div>
                )}
              </article>
            );
          })}
        </div>
      </section>

      <section className="form-section">
        <h2>Security Note</h2>
        <div className="security-note">
          <AlertTriangle size={20} />
          <div>
            <h3>Keep Your Account Secure</h3>
            <ul>
              <li><strong>At least one sign-in method required:</strong> You cannot disconnect your only authentication method without setting up another one first.</li>
              <li><strong>Password fallback:</strong> Keep a strong email/password combination as a backup in case OAuth providers are unavailable.</li>
              <li><strong>Review permissions:</strong> Connected apps can access your profile info and email. Review scopes before connecting.</li>
              <li><strong>Revoke unused connections:</strong> Disconnect providers you no longer use to minimize data sharing.</li>
            </ul>
          </div>
        </div>
      </section>
    </div>
  );
}