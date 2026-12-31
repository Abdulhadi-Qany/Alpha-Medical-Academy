import { useEffect, useRef, useState, type ReactNode } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { Award, BarChart3, BookOpen, Building2, ChevronDown, ClipboardList, CreditCard, DoorOpen, FileText, FolderOpen, Gift, GraduationCap, HeartPulse, HelpCircle, LayoutDashboard, Lock, Mail, Menu, MessageSquare, Newspaper, PanelLeftClose, PanelLeftOpen, Receipt, RotateCcw, Settings, Shield, Star, Tag, Target, TrendingUp, User, UserCheck, Users, Wallet, Wrench } from 'lucide-react';
import { useAuth } from '../features/auth/authContext';
import { NotificationLink } from '../features/notifications/NotificationLink';
import { ThemeToggle } from '../theme/ThemeToggle';
import { ErrorBoundary } from './ErrorBoundary';
import { ProtectedRoute } from '../components/ProtectedRoute';
import { SUPPORTED_LOCALES, LOCALE_INFO, setLanguage, getCurrentLanguage } from '../i18n';

export interface WorkspaceNavItem {
  to: string;
  label: string;
  icon?: ReactNode;
  end?: boolean;
}

export interface WorkspaceNavSection {
  title: string;
  items: WorkspaceNavItem[];
}

const ADMIN_SECTIONS: WorkspaceNavSection[] = [
  {
    title: 'Overview',
    items: [
      { to: '/admin/dashboard', label: 'Dashboard', icon: <LayoutDashboard size={18} />, end: true },
    ],
  },
  {
    title: 'People',
    items: [
      { to: '/admin/users', label: 'Users', icon: <Users size={18} /> },
      { to: '/admin/roles', label: 'Roles', icon: <Shield size={18} /> },
      { to: '/admin/instructors', label: 'Instructors', icon: <GraduationCap size={18} /> },
      { to: '/admin/enrollments', label: 'Enrollments', icon: <GraduationCap size={18} /> },
    ],
  },
  {
    title: 'Academics',
    items: [
      { to: '/admin/departments/manage', label: 'Departments', icon: <Building2 size={18} /> },
      { to: '/admin/categories/manage', label: 'Categories', icon: <FolderOpen size={18} /> },
      { to: '/admin/subcategories/manage', label: 'Subcategories', icon: <FolderOpen size={18} /> },
      { to: '/admin/course-types/manage', label: 'Course Types', icon: <Target size={18} /> },
      { to: '/admin/academic-programs/manage', label: 'Programs', icon: <Target size={18} /> },
      { to: '/admin/tags/manage', label: 'Tags', icon: <Tag size={18} /> },
      { to: '/admin/content', label: 'Content', icon: <FileText size={18} /> },
      { to: '/admin/content-pages', label: 'Content Pages', icon: <Newspaper size={18} /> },
      { to: '/admin/edit-lock-requests', label: 'Edit Lock Requests', icon: <Lock size={18} /> },
    ],
  },
  {
    title: 'Assessments',
    items: [
      { to: '/admin/quizzes', label: 'Quizzes', icon: <ClipboardList size={18} /> },
      { to: '/admin/question-bank', label: 'Question Bank', icon: <HelpCircle size={18} /> },
      { to: '/admin/exams', label: 'Exams', icon: <ClipboardList size={18} /> },
      { to: '/admin/certificates', label: 'Certificates', icon: <Award size={18} /> },
      { to: '/admin/certificate-templates', label: 'Templates', icon: <FileText size={18} /> },
    ],
  },
  {
    title: 'Finance',
    items: [
      { to: '/admin/financial/dashboard', label: 'Financial Overview', icon: <TrendingUp size={18} /> },
      { to: '/admin/financial/invoices', label: 'Invoices', icon: <Receipt size={18} /> },
      { to: '/admin/financial/refunds', label: 'Refunds', icon: <RotateCcw size={18} /> },
      { to: '/admin/financial/reports', label: 'Reports', icon: <BarChart3 size={18} /> },
      { to: '/admin/payments', label: 'Payments', icon: <CreditCard size={18} /> },
      { to: '/admin/memberships', label: 'Memberships', icon: <Star size={18} /> },
      { to: '/admin/promotions', label: 'Promotions', icon: <Gift size={18} /> },
    ],
  },
  {
    title: 'Community',
    items: [
      { to: '/admin/community/moderation', label: 'Moderation', icon: <Shield size={18} /> },
      { to: '/admin/messaging', label: 'Messaging', icon: <Mail size={18} /> },
    ],
  },
  {
    title: 'System',
    items: [
      { to: '/admin/system', label: 'System', icon: <Settings size={18} /> },
    ],
  },
];

const INSTRUCTOR_SECTIONS: WorkspaceNavSection[] = [
  {
    title: 'Overview',
    items: [
      { to: '/instructor/dashboard', label: 'Dashboard', icon: <LayoutDashboard size={18} />, end: true },
    ],
  },
  {
    title: 'Teaching',
    items: [
      { to: '/instructor/courses', label: 'Courses', icon: <BookOpen size={18} /> },
      { to: '/instructor/students', label: 'Students', icon: <Users size={18} /> },
      { to: '/instructor/tools', label: 'Teaching Tools', icon: <Wrench size={18} /> },
      { to: '/instructor/quizzes', label: 'Quizzes', icon: <ClipboardList size={18} /> },
      { to: '/instructor/question-bank', label: 'Question Bank', icon: <HelpCircle size={18} /> },
      { to: '/instructor/exams', label: 'Exams', icon: <ClipboardList size={18} /> },
      { to: '/instructor/discussions', label: 'Discussions', icon: <MessageSquare size={18} /> },
      { to: '/instructor/co-instructors', label: 'Co-Instructors', icon: <UserCheck size={18} /> },
    ],
  },
  {
    title: 'Career',
    items: [
      { to: '/instructor/profile', label: 'Profile', icon: <User size={18} /> },
      { to: '/instructor/earnings', label: 'Earnings', icon: <Wallet size={18} /> },
    ],
  },
  {
    title: 'Account',
    items: [
      { to: '/instructor/settings', label: 'Settings', icon: <Settings size={18} /> },
    ],
  },
];

function WorkspaceShell({ portal, brandTo, portalLabel, sections }: {
  portal: 'admin' | 'instructor';
  brandTo: string;
  portalLabel: string;
  sections: WorkspaceNavSection[];
}) {
  const { user, signOut, isLoading } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [mobileSidebarOpen, setMobileSidebarOpen] = useState(false);
  const [profileMenuOpen, setProfileMenuOpen] = useState(false);
  const [langMenuOpen, setLangMenuOpen] = useState(false);
  const profileMenuRef = useRef<HTMLDivElement>(null);
  const langMenuRef = useRef<HTMLDivElement>(null);

  const breadcrumbs = buildBreadcrumbs(location.pathname, brandTo);

  useEffect(() => {
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        if (mobileSidebarOpen) setMobileSidebarOpen(false);
        if (profileMenuOpen) setProfileMenuOpen(false);
        if (langMenuOpen) setLangMenuOpen(false);
      }
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [mobileSidebarOpen, profileMenuOpen, langMenuOpen]);

  useEffect(() => {
    function handlePointer(event: MouseEvent) {
      const target = event.target as Node;
      if (profileMenuRef.current && !profileMenuRef.current.contains(target)) setProfileMenuOpen(false);
      if (langMenuRef.current && !langMenuRef.current.contains(target)) setLangMenuOpen(false);
    }
    document.addEventListener('mousedown', handlePointer);
    return () => document.removeEventListener('mousedown', handlePointer);
  }, []);

  async function changeLanguage(lng: string) {
    await setLanguage(lng as 'en' | 'fa' | 'ps');
    setLangMenuOpen(false);
  }

  if (isLoading) {
    return (
      <div className="portal-shell portal-shell-loading" role="status">
        <div className="portal-loader" aria-label={`Loading ${portalLabel}`} />
      </div>
    );
  }

  return (
    <div className="portal-shell" dir={LOCALE_INFO[getCurrentLanguage()].dir}>
      <aside
        className={`portal-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileSidebarOpen ? 'mobile-open' : ''}`}
        aria-label={`${portalLabel} navigation`}
        data-portal={portal}
      >
        <div className="portal-sidebar-header">
          <Link className="portal-brand" to={brandTo} aria-label={`Alpha Medical Academy - ${portalLabel}`}>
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
                      end={item.end}
                      className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}
                      onClick={() => setMobileSidebarOpen(false)}
                    >
                      {item.icon && <span className="nav-icon" aria-hidden="true">{item.icon}</span>}
                      <span className="nav-label">{item.label}</span>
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
          onClick={() => setMobileSidebarOpen(false)}
          aria-hidden="true"
        />
      )}

      <div className="portal-main">
        <header className="portal-topbar" role="banner">
          <div className="topbar-left">
            <button
              className="mobile-menu-button"
              onClick={() => setMobileSidebarOpen(true)}
              aria-label="Open navigation menu"
              aria-expanded={mobileSidebarOpen}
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

          <div className="topbar-center" />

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
                onClick={() => setProfileMenuOpen((v) => !v)}
                type="button"
              >
                <img
                  src={user?.profileImageUrl || ''}
                  alt=""
                  className="profile-avatar"
                  onError={(e) => { e.currentTarget.src = ''; e.currentTarget.style.display = 'none'; }}
                />
                <span className="profile-name">{user?.firstName} {user?.lastName}</span>
                <span className="profile-chevron" aria-hidden="true"><ChevronDown size={16} /></span>
              </button>
              {profileMenuOpen && (
                <div className="profile-dropdown" role="menu">
                  <div className="profile-dropdown-header">
                    <img src={user?.profileImageUrl || ''} alt="" className="profile-dropdown-avatar" />
                    <div>
                      <strong>{user?.firstName} {user?.lastName}</strong>
                      <small>{user?.email}</small>
                    </div>
                  </div>
                  <div className="profile-dropdown-divider" />
                  {portal === 'instructor' && (
                    <Link to="/instructor/profile" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                      <span className="profile-dropdown-icon" aria-hidden="true"><User size={16} /></span> Profile
                    </Link>
                  )}
                  {portal === 'admin' && (
                    <Link to="/admin/users" className="profile-dropdown-item" role="menuitem" onClick={() => setProfileMenuOpen(false)}>
                      <span className="profile-dropdown-icon" aria-hidden="true"><Users size={16} /></span> Users
                    </Link>
                  )}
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

function buildBreadcrumbs(pathname: string, homePath: string): { label: string; path: string | null }[] {
  const segments = pathname.split('/').filter(Boolean);
  const crumbs = [{ label: 'Dashboard', path: homePath }];
  let currentPath = `/${segments[0] ?? ''}`;
  for (const segment of segments.slice(1)) {
    currentPath += `/${segment}`;
    if (segment === 'dashboard') continue;
    const label = segment
      .replace(/-/g, ' ')
      .replace(/\b\w/g, (c) => c.toUpperCase());
    crumbs.push({ label, path: currentPath });
  }
  return crumbs;
}

export function AdminLayout() {
  return (
    <ErrorBoundary>
      <ProtectedRoute roles={['SuperAdministrator']}>
        <WorkspaceShell portal="admin" brandTo="/admin/dashboard" portalLabel="Admin workspace" sections={ADMIN_SECTIONS} />
      </ProtectedRoute>
    </ErrorBoundary>
  );
}

export function InstructorLayout() {
  return (
    <ErrorBoundary>
      <ProtectedRoute roles={['Instructor']}>
        <WorkspaceShell portal="instructor" brandTo="/instructor/dashboard" portalLabel="Instructor workspace" sections={INSTRUCTOR_SECTIONS} />
      </ProtectedRoute>
    </ErrorBoundary>
  );
}
