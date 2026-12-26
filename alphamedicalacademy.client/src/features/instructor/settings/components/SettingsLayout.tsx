import { useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate, Navigate } from 'react-router-dom';
import {
  ChevronLeft, ChevronRight, LayoutDashboard, Menu, Search, Settings,
  User, Palette, Globe, Shield, Monitor, Link as LinkIcon,
  Bell, Mail, Wrench, CalendarDays, LifeBuoy, GraduationCap,
  Database, AlertTriangle
} from 'lucide-react';
import { useAuth } from '../../../../features/auth/authContext';
import { ThemeToggle } from '../../../../theme/ThemeToggle';
import { SUPPORTED_LOCALES, LOCALE_INFO, setLanguage, getCurrentLanguage } from '../../../../i18n';
import { apiRequest } from '../../../../services/api';
import { NotificationLink } from '../../../../features/notifications/NotificationLink';
import './SettingsLayout.css';

type SearchResult = { id: string; title: string; path: string; category: string };

const settingsNavGroups = [
  {
    title: 'Overview',
    items: [
      { to: '/instructor/settings', label: 'Settings Overview', icon: LayoutDashboard, description: 'Your settings dashboard with quick access to all categories' },
    ],
  },
  {
    title: 'Account',
    items: [
      { to: '/instructor/settings/personal-information', label: 'Personal Information', icon: User, description: 'Manage your name, email, phone, and profile photo' },
      { to: '/instructor/settings/preferences', label: 'Account Preferences', icon: Settings, description: 'Default dashboard, table sizes, display preferences' },
      { to: '/instructor/settings/appearance', label: 'Appearance & Accessibility', icon: Palette, description: 'Theme, density, motion, contrast, and focus settings' },
      { to: '/instructor/settings/language', label: 'Language & Localization', icon: Globe, description: 'Interface language, date/time formats, RTL support' },
    ],
  },
  {
    title: 'Notifications',
    items: [
      { to: '/instructor/settings/notifications', label: 'Notification Preferences', icon: Bell, description: 'Choose what notifications you receive and how' },
      { to: '/instructor/settings/communications', label: 'Email & Communications', icon: Mail, description: 'Marketing emails, product updates, community news' },
    ],
  },
  {
    title: 'Security',
    items: [
      { to: '/instructor/settings/security', label: 'Security & Login', icon: Shield, description: 'Password, two-factor authentication, login history' },
      { to: '/instructor/settings/sessions', label: 'Active Sessions', icon: Monitor, description: 'View and manage your active device sessions' },
      { to: '/instructor/settings/connected-accounts', label: 'Connected Accounts', icon: LinkIcon, description: 'Manage Google, Microsoft, and other OAuth connections' },
    ],
  },
  {
    title: 'Privacy & Data',
    items: [
      { to: '/instructor/settings/privacy', label: 'Privacy Settings', icon: Database, description: 'Profile visibility, data export, account lifecycle' },
      { to: '/instructor/settings/account', label: 'Account Status', icon: AlertTriangle, description: 'Account info, deactivation, and deletion requests' },
    ],
  },
  {
    title: 'Teaching & Productivity',
    items: [
      { to: '/instructor/settings/teaching', label: 'Teaching Preferences', icon: GraduationCap, description: 'Teaching language, availability, course defaults' },
      { to: '/instructor/settings/workspace', label: 'Workspace & Productivity', icon: Wrench, description: 'Dashboard widgets, saved views, shortcuts, navigation' },
      { to: '/instructor/settings/calendar', label: 'Calendar & Scheduling', icon: CalendarDays, description: 'Timezone, calendar view, reminders, availability' },
    ],
  },
  {
    title: 'Support',
    items: [
      { to: '/instructor/settings/help', label: 'Help & Support', icon: LifeBuoy, description: 'Documentation, FAQ, contact support, report issues' },
    ],
  },
];

function buildBreadcrumbs(pathname: string) {
  const segments = pathname.split('/').filter(Boolean);
  const crumbs: { label: string; path: string | null }[] = [
    { label: 'Instructor', path: '/instructor/dashboard' },
  ];
  let path = '';
  segments.slice(1).forEach((segment) => {
    path += `/${segment}`;
    const label = segment.replace(/-/g, ' ').replace(/\b\w/g, (c) => c.toUpperCase());
    crumbs.push({ label, path: `/instructor${path}` });
  });
  return crumbs;
}

export function SettingsLayout() {
  const { user, signOut, isLoading, serviceError } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [collapsed, setCollapsed] = useState(() => localStorage.getItem('instructor-settings-sidebar-collapsed') === 'true');
  const [mobileOpen, setMobileOpen] = useState(false);
  const [profileOpen, setProfileOpen] = useState(false);
  const [languageOpen, setLanguageOpen] = useState(false);
  const [search, setSearch] = useState('');
  const [searchOpen, setSearchOpen] = useState(false);
  const [searchLoading, setSearchLoading] = useState(false);
  const [searchError, setSearchError] = useState<string | null>(null);
  const [searchResults, setSearchResults] = useState<SearchResult[]>([]);
  const profileRef = useRef<HTMLDivElement>(null);
  const languageRef = useRef<HTMLDivElement>(null);
  const searchRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    localStorage.setItem('instructor-settings-sidebar-collapsed', String(collapsed));
  }, [collapsed]);

  useEffect(() => {
    const closeMenus = (event: MouseEvent) => {
      const target = event.target as Node;
      if (profileRef.current && !profileRef.current.contains(target)) setProfileOpen(false);
      if (languageRef.current && !languageRef.current.contains(target)) setLanguageOpen(false);
      if (searchRef.current && !searchRef.current.contains(target)) setSearchOpen(false);
    };
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setProfileOpen(false);
        setLanguageOpen(false);
        setSearchOpen(false);
        setMobileOpen(false);
      }
    };
    document.addEventListener('mousedown', closeMenus);
    document.addEventListener('keydown', closeOnEscape);
    return () => {
      document.removeEventListener('mousedown', closeMenus);
      document.removeEventListener('keydown', closeOnEscape);
    };
  }, []);

  useEffect(() => {
    const term = search.trim();
    if (!term) {
      setSearchResults([]);
      setSearchError(null);
      setSearchLoading(false);
      return;
    }
    setSearchLoading(true);
    setSearchError(null);
    const timeout = window.setTimeout(async () => {
      try {
        const result = await apiRequest<{ items?: SearchResult[] }>(`/search?q=${encodeURIComponent(term)}&limit=8`);
        setSearchResults(result.items ?? []);
      } catch (error) {
        setSearchResults([]);
        setSearchError(error instanceof Error ? error.message : 'Search is unavailable.');
      } finally {
        setSearchLoading(false);
      }
    }, 300);
    return () => window.clearTimeout(timeout);
  }, [search]);

  if (isLoading) {
    return <div className="portal-shell portal-shell-loading" role="status"><div className="portal-loader" aria-label="Loading instructor settings" /></div>;
  }
  if (serviceError || !user) return <Navigate to="/login" replace state={{ from: location }} />;

  const locale = LOCALE_INFO[getCurrentLanguage()] ?? LOCALE_INFO.en;
  const breadcrumbs = buildBreadcrumbs(location.pathname);

  return (
    <div className={`portal-shell ${collapsed ? 'portal-sidebar-collapsed' : ''}`} dir={locale.dir}>
      <aside
        className={`portal-sidebar ${collapsed ? 'collapsed' : ''} ${mobileOpen ? 'mobile-open' : ''}`}
        aria-label="Instructor settings navigation"
        data-portal="instructor"
      >
        <div className="portal-sidebar-header">
          <Link className="portal-brand" to="/instructor/settings" aria-label="Alpha Medical Academy - Instructor Settings">
            <span className="portal-brand-mark" aria-hidden="true">
              <svg viewBox="0 0 28 28" width="26" height="26" fill="none">
                <rect x="1" y="1" width="26" height="26" rx="7" fill="var(--color-primary)" />
                <path d="M14 6v16M6 14h16" stroke="#fff" strokeWidth="2.4" strokeLinecap="round" />
              </svg>
            </span>
            <span className="portal-brand-text">Settings</span>
          </Link>
          <button className="sidebar-toggle" type="button" onClick={() => setCollapsed((value) => !value)} aria-label={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}>
            {collapsed ? <ChevronRight size={16} /> : <ChevronLeft size={16} />}
          </button>
        </div>

        <nav className="portal-nav" aria-label="Instructor settings navigation">
          {settingsNavGroups.map((group) => (
            <div className="nav-section" key={group.title}>
              <span className="nav-section-title">{group.title}</span>
              <ul className="nav-list">
                {group.items.map((item) => {
                  const Icon = item.icon;
                  return (
                    <li className="nav-item" key={`${group.title}-${item.label}`}>
                      <NavLink
                        to={item.to}
                        className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}
                        title={collapsed ? item.label : undefined}
                        onClick={() => setMobileOpen(false)}
                      >
                        <Icon className="nav-icon" size={18} aria-hidden="true" />
                        <span className="nav-label">{item.label}</span>
                      </NavLink>
                    </li>
                  );
                })}
              </ul>
            </div>
          ))}
        </nav>
        <div className="portal-sidebar-footer"><ThemeToggle /></div>
      </aside>

      {mobileOpen && <button className="mobile-drawer-overlay" type="button" aria-label="Close navigation" onClick={() => setMobileOpen(false)} />}

      <div className="portal-main">
        <header className="portal-topbar">
          <div className="topbar-left">
            <button className="mobile-menu-button" type="button" aria-label="Open navigation menu" onClick={() => setMobileOpen(true)}>
              <Menu size={20} />
            </button>
            <nav className="breadcrumbs" aria-label="Breadcrumb">
              <ol>
                {breadcrumbs.map((crumb, index) => (
                  <li key={`${crumb.path}-${crumb.label}`}>
                    {index > 0 && <span className="breadcrumb-separator" aria-hidden="true">/</span>}
                    {index < breadcrumbs.length - 1 && crumb.path
                      ? <Link className="breadcrumb-link" to={crumb.path}>{crumb.label}</Link>
                      : <span className="breadcrumb-current" aria-current="page">{crumb.label}</span>}
                  </li>
                ))}
              </ol>
            </nav>
          </div>

          <div className="topbar-center">
            <div className="global-search" ref={searchRef}>
              <Search size={16} aria-hidden="true" />
              <label className="visually-hidden" htmlFor="instructor-settings-search">Search settings</label>
              <input
                id="instructor-settings-search"
                type="search"
                value={search}
                placeholder="Search settings..."
                onChange={(event) => { setSearch(event.target.value); setSearchOpen(true); }}
                onFocus={() => setSearchOpen(true)}
              />
              {searchOpen && search.trim() && (
                <div className="search-results" role="region" aria-label="Search results">
                  {searchLoading && <div className="search-result-loading" role="status">Searching...</div>}
                  {!searchLoading && searchError && <div className="search-result-error" role="alert">{searchError}</div>}
                  {!searchLoading && !searchError && searchResults.length === 0 && <div className="search-result-empty">No results found.</div>}
                  {!searchLoading && !searchError && searchResults.map((result) => (
                    <Link key={result.id} to={result.path || '/instructor/settings'} onClick={() => setSearchOpen(false)}>
                      <span className="search-result-title">{result.title}</span>
                      <span className="search-result-category">{result.category}</span>
                    </Link>
                  ))}
                </div>
              )}
            </div>
          </div>

          <div className="topbar-right">
            <NotificationLink />
            <div className="language-menu" ref={languageRef}>
              <button className="language-trigger" type="button" onClick={() => setLanguageOpen((value) => !value)} aria-expanded={languageOpen}>
                {getCurrentLanguage().toUpperCase()}
              </button>
              {languageOpen && (
                <div className="language-dropdown">
                  {SUPPORTED_LOCALES.map((language) => (
                    <button key={language} type="button" onClick={() => { void setLanguage(language); setLanguageOpen(false); }}>
                      {LOCALE_INFO[language].nativeName}
                    </button>
                  ))}
                </div>
              )}
            </div>
            <div className="profile-menu" ref={profileRef}>
              <button className="profile-trigger" type="button" aria-haspopup="menu" aria-expanded={profileOpen} onClick={() => setProfileOpen((value) => !value)}>
                {user.profileImageUrl
                  ? <img className="profile-avatar" src={user.profileImageUrl} alt="" />
                  : <span className="profile-avatar profile-avatar-fallback">{(user.firstName?.[0] ?? 'I').toUpperCase()}</span>}
                <span className="profile-name">{user.firstName} {user.lastName}</span>
              </button>
              {profileOpen && (
                <div className="profile-dropdown" role="menu">
                  <div className="profile-dropdown-header"><strong>{user.firstName} {user.lastName}</strong><small>{user.email}</small></div>
                  <Link className="profile-dropdown-item" role="menuitem" to="/instructor/profile" onClick={() => setProfileOpen(false)}>My Profile</Link>
                  <Link className="profile-dropdown-item" role="menuitem" to="/instructor/settings/security" onClick={() => setProfileOpen(false)}>Security</Link>
                  <button className="profile-dropdown-item profile-dropdown-danger" role="menuitem" type="button" onClick={async () => { await signOut(); navigate('/login', { replace: true }); }}>Sign out</button>
                </div>
              )}
            </div>
          </div>
        </header>
        <main className="portal-content" id="main-content"><Outlet /></main>
      </div>
    </div>
  );
}