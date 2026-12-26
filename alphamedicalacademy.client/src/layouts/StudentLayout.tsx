import { useEffect, useRef, useState } from 'react';
import { ChevronDown, DoorOpen, HeartPulse, Menu, Monitor, PanelLeftClose, PanelLeftOpen, Search, Settings, Shield } from 'lucide-react';
import { Link, NavLink, Outlet, useLocation, useNavigate, Navigate } from 'react-router-dom';
import { useAuth } from '../features/auth/authContext';
import { NotificationLink } from '../features/notifications/NotificationLink';
import { ThemeToggle } from '../theme/ThemeToggle';
import { useFilteredNavigation } from './StudentNavigation';
import { SUPPORTED_LOCALES, LOCALE_INFO, setLanguage } from '../i18n';

export function StudentLayout() {
  const { user, signOut, isLoading, serviceError } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [mobileSidebarOpen, setMobileSidebarOpen] = useState(false);
  const [profileMenuOpen, setProfileMenuOpen] = useState(false);
  const [langMenuOpen, setLangMenuOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const [searchTerm, setSearchTerm] = useState('');
  const [searchResults, setSearchResults] = useState<{ id: string; title: string; path: string; category: string }[]>([]);
  const sections = useFilteredNavigation();
  const sidebarRef = useRef<HTMLDivElement>(null);
  const topBarRef = useRef<HTMLDivElement>(null);
  const profileMenuRef = useRef<HTMLDivElement>(null);
  const langMenuRef = useRef<HTMLDivElement>(null);
  const searchRef = useRef<HTMLDivElement>(null);
  const mobileDrawerRef = useRef<HTMLDivElement>(null);
  const lastFocusedRef = useRef<HTMLElement | null>(null);

  const breadcrumbs = buildBreadcrumbs(location.pathname);

  useEffect(() => {
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        if (mobileSidebarOpen) { setMobileSidebarOpen(false); lastFocusedRef.current?.focus(); }
        if (profileMenuOpen) setProfileMenuOpen(false);
        if (langMenuOpen) setLangMenuOpen(false);
        if (searchOpen) setSearchOpen(false);
      }
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [mobileSidebarOpen, profileMenuOpen, langMenuOpen, searchOpen]);

  useEffect(() => {
    function handlePointer(event: MouseEvent) {
      const target = event.target as Node;
      if (profileMenuRef.current && !profileMenuRef.current.contains(target)) setProfileMenuOpen(false);
      if (langMenuRef.current && !langMenuRef.current.contains(target)) setLangMenuOpen(false);
      if (searchRef.current && !searchRef.current.contains(target)) setSearchOpen(false);
    }
    document.addEventListener('mousedown', handlePointer);
    return () => document.removeEventListener('mousedown', handlePointer);
  }, []);

  useEffect(() => {
    if (mobileSidebarOpen) {
      const drawer = mobileDrawerRef.current;
      if (drawer) {
        const focusable = drawer.querySelectorAll<HTMLElement>('a[href], button, input, select, textarea, [tabindex]:not([tabindex="-1"])');
        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        first?.focus();
        const trapFocus = (e: KeyboardEvent) => {
          if (e.key !== 'Tab') return;
          if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last?.focus(); }
          else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first?.focus(); }
        };
        drawer.addEventListener('keydown', trapFocus);
        return () => drawer.removeEventListener('keydown', trapFocus);
      }
    }
  }, [mobileSidebarOpen]);

  async function changeLanguage(lng: string) {
    await setLanguage(lng as 'en' | 'fa' | 'ps');
    setLangMenuOpen(false);
  }

  async function handleSearch() {
    if (!searchTerm.trim()) { setSearchResults([]); return; }
    try {
      const res = await fetch(`/api/v1/search?q=${encodeURIComponent(searchTerm.trim())}&limit=8`);
      if (res.ok) {
        const data = await res.json();
        setSearchResults(data.items || []);
      } else { setSearchResults([]); }
    } catch { setSearchResults([]); }
  }

  useEffect(() => {
    const debounce = setTimeout(handleSearch, 300);
    return () => clearTimeout(debounce);
  }, [searchTerm]);

  if (isLoading) {
    return (
      <div className="portal-shell portal-shell-loading" role="status">
        <div className="portal-loader" aria-label="Loading student portal" />
      </div>
    );
  }

  if (serviceError || !user) {
    return <Navigate to="/login" replace state={{ from: location }} />;
  }

  return (
    <div className="portal-shell" dir={LOCALE_INFO[getCurrentLanguage()].dir}>
      <aside
        ref={sidebarRef}
        className={`portal-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileSidebarOpen ? 'mobile-open' : ''}`}
        aria-label="Student portal navigation"
        data-portal="student"
      >
        <div className="portal-sidebar-header">
          <Link className="portal-brand" to="/student" aria-label="Alpha Medical Academy - Student Portal">
            <span className="portal-brand-icon" aria-hidden="true"><HeartPulse size={22} /></span>
            <span className="portal-brand-text">Alpha Medical Academy</span>
          </Link>
          <button
            className="sidebar-toggle"
            onClick={() => setSidebarCollapsed((v) => !v)}
            aria-expanded={!sidebarCollapsed}
            aria-label={sidebarCollapsed ? 'Expand sidebar' : 'Collapse sidebar'}
            type="button"
          >
            <span aria-hidden="true">{sidebarCollapsed ? <PanelLeftOpen size={18} /> : <PanelLeftClose size={18} />}</span>
          </button>
        </div>
        <nav className="portal-nav" role="navigation" aria-label="Main navigation">
          {sections.map((section) => (
            <div key={section.title} className="nav-section">
              <span className="nav-section-title">{section.title}</span>
              <ul className="nav-list" role="list">
                {section.items.map((item) => (
                  <li key={item.to} className="nav-item">
                    <NavLink
                      to={item.to}
                      className={({ isActive }) => `nav-link ${isActive ? 'active' : ''} ${item.comingSoon ? 'coming-soon' : ''}`}
                      end
                      onClick={(e) => { if (item.disabled || item.comingSoon) e.preventDefault(); }}
                    >
                      {item.icon && <span className="nav-icon" aria-hidden="true">{item.icon}</span>}
                      <span className="nav-label">{item.label}</span>
                      {item.comingSoon && <span className="coming-soon-badge">Soon</span>}
                    </NavLink>
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </nav>
        <div className="portal-sidebar-footer">
          <ThemeToggle />
        </div>
      </aside>

      {mobileSidebarOpen && (
        <div
          className="mobile-drawer-overlay"
          onClick={() => { setMobileSidebarOpen(false); lastFocusedRef.current?.focus(); }}
          aria-hidden="true"
        />
      )}

      <div className="portal-main">
        <header ref={topBarRef} className="portal-topbar" role="banner">
          <div className="topbar-left">
            <button
              className="mobile-menu-button"
              onClick={() => { setMobileSidebarOpen(true); lastFocusedRef.current = document.activeElement as HTMLElement; }}
              aria-label="Open navigation menu"
              aria-expanded={mobileSidebarOpen}
              aria-controls="mobile-drawer"
              type="button"
            >
              <span aria-hidden="true"><Menu size={20} /></span>
            </button>
            <nav className="breadcrumbs" aria-label="Breadcrumb" aria-live="polite">
              <ol>
                {breadcrumbs.map((crumb, idx) => (
                  <li key={crumb.path}>
                    {idx > 0 && <span className="breadcrumb-separator" aria-hidden="true">/</span>}
                    {crumb.path && idx < breadcrumbs.length - 1 ? (
                      <Link to={crumb.path} className="breadcrumb-link">{crumb.label}</Link>
                    ) : (
                      <span className="breadcrumb-current" aria-current="page">{crumb.label}</span>
                    )}
                  </li>
                ))}
              </ol>
            </nav>
          </div>

          <div className="topbar-center">
            <div className="global-search" ref={searchRef}>
              <label htmlFor="global-search" className="visually-hidden">Search courses, content, and help</label>
              <span className="global-search-icon" aria-hidden="true"><Search size={16} /></span>
              <input
                id="global-search"
                type="search"
                placeholder="Search courses, content, help…"
                value={searchTerm}
                onChange={(e) => { setSearchTerm(e.target.value); setSearchOpen(true); }}
                onFocus={() => setSearchOpen(true)}
                onBlur={() => setTimeout(() => setSearchOpen(false), 200)}
                autoComplete="off"
                aria-autocomplete="list"
                aria-controls="search-results"
                aria-expanded={searchOpen && searchResults.length > 0}
              />
              {searchOpen && searchResults.length > 0 && (
                <ul id="search-results" className="search-results" role="listbox">
                  {searchResults.map((result) => (
                    <li key={result.id} role="option">
                      <Link to={result.path} onClick={() => setSearchOpen(false)}>
                        <span className="search-result-title">{result.title}</span>
                        <span className="search-result-category">{result.category}</span>
                      </Link>
                    </li>
                  ))}
                  <li className="search-result-all">
                    <Link to={`/search?q=${encodeURIComponent(searchTerm)}`} onClick={() => setSearchOpen(false)}>
                      View all results for "{searchTerm}"
                    </Link>
                  </li>
                </ul>
              )}
            </div>
          </div>

          <div className="topbar-right">
            <NotificationLink />
            <div className="language-selector" ref={langMenuRef}>
              <button
                aria-expanded={langMenuOpen}
                aria-label="Select language"
                className={`lang-trigger ${langMenuOpen ? 'open' : ''}`}
                onClick={() => setLangMenuOpen((v) => !v)}
                type="button"
              >
                <span className="lang-flag" aria-hidden="true">{LOCALE_INFO[getCurrentLanguage()].nativeName}</span>
                <span className="lang-chevron" aria-hidden="true"><ChevronDown size={16} /></span>
              </button>
              {langMenuOpen && (
                <div className="lang-dropdown" role="menu">
                  {SUPPORTED_LOCALES.map((lng) => (
                    <button
                      key={lng}
                      className={`lang-option ${getCurrentLanguage() === lng ? 'active' : ''}`}
                      onClick={() => changeLanguage(lng)}
                      role="menuitem"
                      type="button"
                    >
                      <span className="lang-native">{LOCALE_INFO[lng].nativeName}</span>
                      <span className="lang-english">{LOCALE_INFO[lng].name}</span>
                    </button>
                  ))}
                </div>
              )}
            </div>
            <div className="profile-menu" ref={profileMenuRef}>
              <button
                aria-expanded={profileMenuOpen}
                aria-haspopup="true"
                className="profile-trigger"
                onClick={() => { setProfileMenuOpen((v) => !v); lastFocusedRef.current = document.activeElement as HTMLElement; }}
                type="button"
              >
                <img
                  src={user.profileImageUrl || ''}
                  alt=""
                  className="profile-avatar"
                  onError={(e) => { e.currentTarget.src = ''; e.currentTarget.style.display = 'none'; }}
                />
                <span className="profile-name">{user.firstName} {user.lastName}</span>
                <span className="profile-chevron" aria-hidden="true"><ChevronDown size={16} /></span>
              </button>
              {profileMenuOpen && (
                <div className="profile-dropdown" role="menu">
                  <div className="profile-dropdown-header">
                    <img src={user.profileImageUrl || ''} alt="" className="profile-dropdown-avatar" />
                    <div>
                      <strong>{user.firstName} {user.lastName}</strong>
                      <small>{user.email}</small>
                    </div>
                  </div>
                  <div className="profile-dropdown-divider" />
                  <Link to="/student/account" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                    <span className="profile-dropdown-icon" aria-hidden="true"><Settings size={16} /></span> Settings
                  </Link>
                  <Link to="/student/security" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                    <span className="profile-dropdown-icon" aria-hidden="true"><Shield size={16} /></span> Security
                  </Link>
                  <Link to="/student/sessions" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                    <span className="profile-dropdown-icon" aria-hidden="true"><Monitor size={16} /></span> Sessions
                  </Link>
                  <div className="profile-dropdown-divider" />
                  <button
                    className="profile-dropdown-item profile-dropdown-danger"
                    role="menuitem"
                    onClick={async () => { await signOut(); navigate('/login', { replace: true }); }}
                    type="button"
                  >
                    <span className="profile-dropdown-icon" aria-hidden="true"><DoorOpen size={16} /></span> Sign out
                  </button>
                </div>
              )}
            </div>
          </div>
        </header>

        <main className="portal-content" role="main" id="main-content" tabIndex={-1}>
          <Outlet />
        </main>
      </div>
    </div>
  );
}

function buildBreadcrumbs(pathname: string): { label: string; path: string | null }[] {
  const segments = pathname.split('/').filter(Boolean);
  const crumbs = [{ label: 'Dashboard', path: '/student' }];
  let currentPath = '/student';
  for (const segment of segments.slice(1)) {
    currentPath += `/${segment}`;
    const label = segment
      .replace(/-/g, ' ')
      .replace(/\b\w/g, (c) => c.toUpperCase())
      .replace(/:.*/g, '');
    crumbs.push({ label, path: currentPath });
  }
  return crumbs;
}

function getCurrentLanguage(): 'en' | 'fa' | 'ps' {
  return (document.documentElement.lang as 'en' | 'fa' | 'ps') || 'en';
}