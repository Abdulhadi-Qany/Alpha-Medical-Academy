import { useEffect, useRef, useState } from 'react';
import {
  ChevronDown, DoorOpen, HeartPulse, HelpCircle, Mail, Menu, Monitor, PanelLeftClose, PanelLeftOpen, Search,
  Settings, Shield, SlidersHorizontal, UserRound,
} from 'lucide-react';
import { Link, NavLink, Outlet, useLocation, useNavigate, Navigate } from 'react-router-dom';
import { apiRequest } from '../services/api';
import { useAuth } from '../features/auth/authContext';
import { getHomePathForRoles } from '../features/auth/roleHome';
import { NotificationLink } from '../features/notifications/NotificationLink';
import { ThemeToggle } from '../theme/ThemeToggle';
import { useFilteredNavigation } from './StudentNavigation';
import { SUPPORTED_LOCALES, LOCALE_INFO } from '../i18n';
import { useTranslation } from '../i18n/LanguageContext';

interface StudentSearchResult {
  id: string;
  title: string;
  category: string;
  slug: string;
  imageUrl: string | null;
  link: string;
}

interface SearchResponse {
  items?: StudentSearchResult[];
}

const PATH_LABEL_KEYS: Record<string, string> = {
  '/student': 'studentNav.items.dashboard',
  '/student/enrollments': 'studentNav.items.myCourses',
  '/student/enrollments/history': 'studentNav.breadcrumbs.history',
  '/courses': 'studentNav.items.browseCourses',
  '/learning-pathways': 'studentNav.items.learningPathways',
  '/student/calendar': 'studentNav.items.learningCalendar',
  '/student/wishlist': 'studentNav.items.myWishlist',
  '/student/assignments': 'studentNav.items.assignments',
  '/student/quizzes': 'studentNav.items.quizzes',
  '/student/exams': 'studentNav.items.exams',
  '/student/progress': 'studentNav.items.gradesResults',
  '/student/certificates': 'studentNav.items.certificates',
  '/student/notifications': 'studentNav.items.notifications',
  '/student/announcements': 'studentNav.items.announcements',
  '/community': 'studentNav.items.discussions',
  '/messages': 'studentNav.items.messages',
  '/student/account': 'studentNav.items.profile',
  '/student/security': 'studentNav.menu.accountSettings',
  '/student/sessions': 'studentNav.breadcrumbs.sessions',
  '/faq': 'studentNav.items.helpSupport',
  '/live-classes': 'studentNav.breadcrumbs.live-classes',
  '/student/achievements': 'studentNav.breadcrumbs.achievements',
  '/student/refunds': 'studentNav.breadcrumbs.refunds',
  '/student/membership': 'studentNav.breadcrumbs.membership',
  '/student/ai': 'studentNav.breadcrumbs.ai',
};

const SEGMENT_LABEL_KEYS: Record<string, string> = {
  courses: 'studentNav.items.myCourses',
  history: 'studentNav.breadcrumbs.history',
  discussions: 'studentNav.items.discussions',
  results: 'studentNav.breadcrumbs.progress',
  'live-classes': 'studentNav.breadcrumbs.live-classes',
};

const SEARCH_CATEGORY_KEYS: Record<string, string> = {
  course: 'studentNav.search.categories.course',
  lesson: 'studentNav.search.categories.lesson',
  announcement: 'studentNav.search.categories.announcement',
  resource: 'studentNav.search.categories.resource',
  instructor: 'studentNav.search.categories.instructor',
};

function safeSearchLink(link: string | undefined): string {
  if (!link || !link.startsWith('/') || link.startsWith('//')) return '/student';
  return link;
}

function safeResultTitle(title: string | undefined): string {
  return title?.trim() || '';
}

function categoryLabel(category: string, t: (key: string) => string): string {
  const key = SEARCH_CATEGORY_KEYS[category.toLowerCase()];
  return key ? t(key) : category;
}

function formatSearchError(t: (key: string) => string): string {
  return t('studentNav.search.error');
}

function buildBreadcrumbs(pathname: string, t: (key: string) => string): { label: string; path: string | null }[] {
  if (pathname === '/student' || pathname === '/') {
    return [{ label: t('studentNav.items.dashboard'), path: null }];
  }
  const segments = pathname.split('/').filter(Boolean);
  const crumbs: { label: string; path: string | null }[] = [{ label: t('studentNav.items.dashboard'), path: '/student' }];
  let currentPath = '';
  segments.forEach((segment, index) => {
    if (index === 0 && segment === 'student') {
      currentPath = '/student';
      return;
    }
    currentPath += `/${segment}`;
    const mappedKey = PATH_LABEL_KEYS[currentPath];
    let labelKey = mappedKey;
    if (!labelKey) {
      const isId = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(segment);
      labelKey = isId ? 'studentNav.search.categories.course' : SEGMENT_LABEL_KEYS[segment];
    }
    const label = labelKey
      ? t(labelKey)
      : segment.replace(/-/g, ' ').replace(/\b\w/g, (character) => character.toUpperCase());
    crumbs.push({ label, path: index === segments.length - 1 ? null : currentPath });
  });
  return crumbs;
}

function initialsFor(firstName?: string, lastName?: string): string {
  const initials = `${firstName?.charAt(0) ?? ''}${lastName?.charAt(0) ?? ''}`.trim();
  return initials ? initials.toUpperCase() : 'S';
}

export function StudentLayout() {
  const { user, signOut, isLoading, serviceError } = useAuth();
  const { t, language, dir, setLanguage } = useTranslation();
  const location = useLocation();
  const navigate = useNavigate();
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [mobileSidebarOpen, setMobileSidebarOpen] = useState(false);
  const [profileMenuOpen, setProfileMenuOpen] = useState(false);
  const [langMenuOpen, setLangMenuOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const [searchTerm, setSearchTerm] = useState('');
  const [searchResults, setSearchResults] = useState<StudentSearchResult[] | null>(null);
  const [searchLoading, setSearchLoading] = useState(false);
  const [searchError, setSearchError] = useState<string | null>(null);
  const sections = useFilteredNavigation();
  const sidebarRef = useRef<HTMLElement>(null);
  const topBarRef = useRef<HTMLElement>(null);
  const profileMenuRef = useRef<HTMLDivElement>(null);
  const langMenuRef = useRef<HTMLDivElement>(null);
  const searchRef = useRef<HTMLDivElement>(null);
  const mobileDrawerRef = useRef<HTMLElement>(null);
  const lastFocusedRef = useRef<HTMLElement | null>(null);

  const breadcrumbs = buildBreadcrumbs(location.pathname, t);
  const currentLocale = SUPPORTED_LOCALES.includes(language) ? language : 'en';
  const searchQuery = searchTerm.trim();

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
        const trapFocus = (event: KeyboardEvent) => {
          if (event.key !== 'Tab') return;
          if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
          else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
        };
        drawer.addEventListener('keydown', trapFocus);
        return () => drawer.removeEventListener('keydown', trapFocus);
      }
    }
  }, [mobileSidebarOpen]);

  useEffect(() => {
    if (searchQuery.length < 2) {
      setSearchResults(null);
      setSearchLoading(false);
      setSearchError(null);
      return;
    }
    let active = true;
    setSearchLoading(true);
    setSearchError(null);
    const timer = window.setTimeout(() => {
      apiRequest<SearchResponse>(`/search?q=${encodeURIComponent(searchQuery)}&limit=8`)
        .then((result) => {
          if (!active) return;
          setSearchResults(Array.isArray(result.items) ? result.items : []);
          setSearchLoading(false);
        })
        .catch(() => {
          if (!active) return;
          setSearchResults([]);
          setSearchError(formatSearchError(t));
          setSearchLoading(false);
        });
    }, 300);
    return () => {
      active = false;
      window.clearTimeout(timer);
    };
  }, [searchQuery, t]);

  async function changeLanguage(lng: string) {
    await setLanguage(lng as 'en' | 'fa' | 'ps');
    setLangMenuOpen(false);
  }

  async function handleSignOut() {
    setProfileMenuOpen(false);
    setMobileSidebarOpen(false);
    await signOut();
    navigate('/login', { replace: true });
  }

  function focusFirstSearchResult() {
    const first = searchRef.current?.querySelector<HTMLAnchorElement>('.search-results a[role="option"]');
    first?.focus();
  }

  if (isLoading) {
    return (
      <div className="portal-shell portal-shell-loading" role="status">
        <div className="portal-loader" aria-label={t('studentNav.a11y.studentNavigation')} />
      </div>
    );
  }

  if (serviceError || !user) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }

  if (!user.roles.includes('Student')) {
    return <Navigate to={getHomePathForRoles(user.roles)} replace />;
  }

  const initials = initialsFor(user.firstName, user.lastName);
  const fullName = `${user.firstName} ${user.lastName}`.trim();
  const profileLabel = t('studentNav.a11y.viewProfile');

  return (
    <div className="portal-shell" dir={dir}>
      <aside
        ref={(element) => { sidebarRef.current = element; mobileDrawerRef.current = element; }}
        className={`portal-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileSidebarOpen ? 'mobile-open' : ''}`}
        id="mobile-drawer"
        aria-label={t('studentNav.a11y.studentNavigation')}
        data-portal="student"
      >
        <div className="portal-sidebar-header">
          <Link className="portal-brand" to="/student" aria-label={t('studentNav.a11y.brandAria')}>
            <span className="portal-brand-icon" aria-hidden="true"><HeartPulse size={22} /></span>
            <span className="portal-brand-text">
              <span className="portal-brand-name">Alpha Medical Academy</span>
              <small>{t('studentNav.workspace')}</small>
            </span>
          </Link>
          <button
            className="sidebar-toggle"
            onClick={() => setSidebarCollapsed((value) => !value)}
            aria-expanded={!sidebarCollapsed}
            aria-label={sidebarCollapsed ? t('studentNav.a11y.expandSidebar') : t('studentNav.a11y.collapseSidebar')}
            title={sidebarCollapsed ? t('studentNav.a11y.expandSidebar') : t('studentNav.a11y.collapseSidebar')}
            type="button"
          >
            <span aria-hidden="true">{sidebarCollapsed ? <PanelLeftOpen size={18} /> : <PanelLeftClose size={18} />}</span>
          </button>
        </div>
        <nav className="portal-nav" role="navigation" aria-label={t('studentNav.a11y.studentNavigation')}>
          {sections.map((section) => (
            <div key={section.titleKey} className="nav-section">
              <span className="nav-section-title">{t(section.titleKey)}</span>
              <ul className="nav-list" role="list">
                {section.items.map((item) => {
                  const label = t(item.labelKey);
                  return (
                    <li key={item.to} className="nav-item">
                      <NavLink
                        to={item.to}
                        className={({ isActive }) => `nav-link${isActive ? ' active' : ''}`}
                        end={item.end}
                        title={sidebarCollapsed ? label : undefined}
                        aria-label={label}
                      >
                        {item.icon && <span className="nav-icon" aria-hidden="true">{item.icon}</span>}
                        <span className="nav-label">{label}</span>
                      </NavLink>
                    </li>
                  );
                })}
              </ul>
            </div>
          ))}
        </nav>
        <div className="portal-sidebar-footer">
          <div className="sidebar-student-card">
            <Link className="sidebar-student-link" to="/student/account" aria-label={profileLabel} title={profileLabel}>
              {user.profileImageUrl
                ? <img className="sidebar-avatar" src={user.profileImageUrl} alt="" />
                : <span className="sidebar-avatar sidebar-avatar-empty" aria-hidden="true">{initials}</span>}
              <span className="sidebar-student-info">
                <strong>{fullName}</strong>
                <small>{t('studentNav.roles.student')}</small>
              </span>
            </Link>
            <button
              className="sidebar-signout"
              onClick={() => void handleSignOut()}
              aria-label={t('studentNav.a11y.signOut')}
              title={t('studentNav.a11y.signOut')}
              type="button"
            >
              <DoorOpen size={16} aria-hidden="true" />
            </button>
          </div>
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
              aria-label={t('studentNav.a11y.openNavigation')}
              aria-expanded={mobileSidebarOpen}
              aria-controls="mobile-drawer"
              type="button"
            >
              <span aria-hidden="true"><Menu size={20} /></span>
            </button>
            <nav className="breadcrumbs" aria-label="Breadcrumb" aria-live="polite">
              <ol>
                {breadcrumbs.map((crumb, idx) => (
                  <li key={`${crumb.label}-${idx}`}>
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
            <div className="global-search" ref={searchRef} role="search">
              <label htmlFor="global-search" className="visually-hidden">{t('studentNav.search.label')}</label>
              <span className="global-search-icon" aria-hidden="true"><Search size={16} /></span>
              <input
                id="global-search"
                type="search"
                placeholder={t('studentNav.search.placeholder')}
                value={searchTerm}
                onChange={(event) => { setSearchTerm(event.target.value); setSearchOpen(true); }}
                onFocus={() => setSearchOpen(true)}
                onBlur={() => setTimeout(() => setSearchOpen(false), 200)}
                onKeyDown={(event) => {
                  if (event.key === 'ArrowDown') { event.preventDefault(); focusFirstSearchResult(); }
                }}
                autoComplete="off"
                aria-autocomplete="list"
                aria-controls="search-results"
                aria-expanded={searchOpen && searchQuery.length >= 2}
              />
              {searchOpen && searchQuery.length >= 2 && (
                <ul id="search-results" className="search-results" role="listbox" aria-label={t('studentNav.search.label')}>
                  {searchLoading && <li className="search-result-state" role="status">{t('studentNav.search.searching')}</li>}
                  {!searchLoading && searchError && <li className="search-result-state" role="alert">{searchError}</li>}
                  {!searchLoading && !searchError && searchResults && searchResults.length === 0 && (
                    <li className="search-result-state">{t('studentNav.search.noResults')}</li>
                  )}
                  {!searchLoading && !searchError && searchResults?.map((result) => (
                    <li key={result.id} role="option" aria-selected="false">
                      <Link to={safeSearchLink(result.link)} onClick={() => setSearchOpen(false)}>
                        <span className="search-result-title">{safeResultTitle(result.title)}</span>
                        <span className="search-result-category">{categoryLabel(result.category, t)}</span>
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </div>

          <div className="topbar-right">
            <NotificationLink />
            <Link className="topbar-icon-button" to="/messages" aria-label={t('studentNav.a11y.messages')} title={t('studentNav.items.messages')}>
              <Mail size={18} aria-hidden="true" />
            </Link>
            <Link className="topbar-icon-button" to="/faq" aria-label={t('studentNav.a11y.help')} title={t('studentNav.items.helpSupport')}>
              <HelpCircle size={18} aria-hidden="true" />
            </Link>
            <div className="topbar-theme">
              <ThemeToggle
                ariaLabel={t('studentNav.a11y.theme')}
                label={t('common.theme')}
                labels={{ light: t('common.light'), dark: t('common.dark'), system: t('common.system') }}
              />
            </div>
            <div className="language-selector" ref={langMenuRef}>
              <button
                aria-expanded={langMenuOpen}
                aria-haspopup="true"
                aria-label={t('studentNav.a11y.selectLanguage')}
                className={`lang-trigger ${langMenuOpen ? 'open' : ''}`}
                onClick={() => setLangMenuOpen((value) => !value)}
                type="button"
              >
                <span className="lang-flag" aria-hidden="true">{LOCALE_INFO[currentLocale].nativeName}</span>
                <span className="lang-chevron" aria-hidden="true"><ChevronDown size={16} /></span>
              </button>
              {langMenuOpen && (
                <div className="lang-dropdown" role="menu">
                  {SUPPORTED_LOCALES.map((lng) => (
                    <button
                      key={lng}
                      className={`lang-option ${currentLocale === lng ? 'active' : ''}`}
                      onClick={() => void changeLanguage(lng)}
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
                aria-label={t('studentNav.a11y.profileMenu')}
                className="profile-trigger"
                onClick={() => { setProfileMenuOpen((value) => !value); lastFocusedRef.current = document.activeElement as HTMLElement; }}
                type="button"
              >
                {user.profileImageUrl
                  ? <img src={user.profileImageUrl} alt="" className="profile-avatar" />
                  : <span className="profile-avatar profile-avatar-empty" aria-hidden="true">{initials}</span>}
                <span className="profile-name">{fullName}</span>
                <span className="profile-chevron" aria-hidden="true"><ChevronDown size={16} /></span>
              </button>
              {profileMenuOpen && (
                <div className="profile-dropdown" role="menu">
                  <div className="profile-dropdown-header">
                    {user.profileImageUrl
                      ? <img src={user.profileImageUrl} alt="" className="profile-dropdown-avatar" />
                      : <span className="profile-dropdown-avatar profile-avatar-empty" aria-hidden="true">{initials}</span>}
                    <div>
                      <strong>{fullName}</strong>
                      <small>{user.email}</small>
                    </div>
                  </div>
                  <div className="profile-dropdown-divider" />
                  <Link to="/student/account" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                    <span className="profile-dropdown-icon" aria-hidden="true"><UserRound size={16} /></span>
                    {t('studentNav.menu.viewProfile')}
                  </Link>
                  <Link to="/student/account#profile-general-heading" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                    <span className="profile-dropdown-icon" aria-hidden="true"><Settings size={16} /></span>
                    {t('studentNav.menu.accountSettings')}
                  </Link>
                  <Link to="/student/account#profile-preferences-heading" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                    <span className="profile-dropdown-icon" aria-hidden="true"><SlidersHorizontal size={16} /></span>
                    {t('studentNav.menu.preferences')}
                  </Link>
                  <Link to="/student/security" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                    <span className="profile-dropdown-icon" aria-hidden="true"><Shield size={16} /></span>
                    {t('studentNav.menu.security')}
                  </Link>
                  <Link to="/student/sessions" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                    <span className="profile-dropdown-icon" aria-hidden="true"><Monitor size={16} /></span>
                    {t('studentNav.menu.sessions')}
                  </Link>
                  <div className="profile-dropdown-divider" />
                  <button
                    className="profile-dropdown-item profile-dropdown-danger"
                    role="menuitem"
                    onClick={() => void handleSignOut()}
                    type="button"
                  >
                    <span className="profile-dropdown-icon" aria-hidden="true"><DoorOpen size={16} /></span>
                    {t('studentNav.menu.signOut')}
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
