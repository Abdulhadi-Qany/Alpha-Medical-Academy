import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { ArrowRight, ArrowUpRight, ChevronDown, Copyright, Globe, Search } from 'lucide-react';
import { apiRequest } from '../services/api';
import { useAuth } from '../features/auth/authContext';
import { getHomePathForUser } from '../features/auth/roleHome';
import { NotificationLink } from '../features/notifications/NotificationLink';
import { ThemeToggle } from '../theme/ThemeToggle';
import { ToastViewport } from '../components/ToastViewport';
import { NewsletterForm } from '../features/public/components';
import type { CourseCategory, CourseSummary, Department, PagedResult } from '../features/catalog/types';
import { useTranslation } from '../i18n/LanguageContext';
import { SUPPORTED_LOCALES, LOCALE_INFO, setLanguage } from '../i18n';

export function PublicLayout() {
  const { user, signOut, serviceError } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  useTranslation(); // Initialize i18n for RTL support
  const [signOutError, setSignOutError] = useState<string | null>(null);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [desktopMenu, setDesktopMenu] = useState<'courses' | 'more' | null>(null);
  const [accountOpen, setAccountOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const [searchTerm, setSearchTerm] = useState('');
  const [searchResults, setSearchResults] = useState<CourseSummary[]>([]);
  const [searchLoading, setSearchLoading] = useState(false);
  const [searchError, setSearchError] = useState<string | null>(null);
  const [langOpen, setLangOpen] = useState(false);

  const headerRef = useRef<HTMLElement>(null);
  const searchRef = useRef<HTMLDivElement>(null);
  const accountRef = useRef<HTMLDivElement>(null);
  const desktopRef = useRef<HTMLDivElement>(null);
  const langRef = useRef<HTMLDivElement>(null);

  const [categories, setCategories] = useState<CourseCategory[]>([]);
  const [departments, setDepartments] = useState<Department[]>([]);

  async function changeLanguage(lng: string) {
    await setLanguage(lng as 'en' | 'fa' | 'ps');
    setLangOpen(false);
  }

  useEffect(() => {
    let active = true;
    Promise.all([apiRequest<CourseCategory[]>('/categories'), apiRequest<Department[]>('/departments')])
      .then(([categoryData, departmentData]) => {
        if (!active) return;
        setCategories(categoryData);
        setDepartments(departmentData);
      })
      .catch(() => {
        /* navigation fallbacks are optional */
      });
    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    queueMicrotask(() => {
      setMobileOpen(false);
      setDesktopMenu(null);
      setAccountOpen(false);
      setSearchOpen(false);
    });
  }, [location.pathname]);

  useEffect(() => {
    function handlePointer(event: MouseEvent) {
      const target = event.target as Node;
      if (headerRef.current && !headerRef.current.contains(target)) {
        setDesktopMenu(null);
        setAccountOpen(false);
        setSearchOpen(false);
      }
      if (searchRef.current && !searchRef.current.contains(target)) setSearchOpen(false);
      if (accountRef.current && !accountRef.current.contains(target)) setAccountOpen(false);
      if (desktopRef.current && !desktopRef.current.contains(target)) setDesktopMenu(null);
      if (langRef.current && !langRef.current.contains(target)) setLangOpen(false);
    }
    document.addEventListener('mousedown', handlePointer);
    return () => document.removeEventListener('mousedown', handlePointer);
  }, []);

  useEffect(() => {
    const term = searchTerm.trim();
    if (term.length < 2) return;
    let active = true;
    const handle = window.setTimeout(() => {
      setSearchLoading(true);
      apiRequest<PagedResult<CourseSummary>>(`/courses?search=${encodeURIComponent(term)}&pageSize=5`)
        .then((result) => {
          if (!active) return;
          setSearchResults(result.items);
          setSearchError(null);
        })
        .catch((error: unknown) => {
          if (!active) return;
          setSearchError(error instanceof Error ? error.message : 'Search is unavailable.');
        })
        .finally(() => {
          if (active) setSearchLoading(false);
        });
    }, 280);
    return () => {
      active = false;
      window.clearTimeout(handle);
    };
  }, [searchTerm]);

  async function handleSignOut() {
    setSignOutError(null);
    try {
      await signOut();
    } catch (error) {
      setSignOutError(error instanceof Error ? error.message : 'Sign out could not be completed.');
    }
  }

  function submitSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const term = searchTerm.trim();
    setSearchOpen(false);
    setMobileOpen(false);
    navigate(term ? `/courses?search=${encodeURIComponent(term)}` : '/courses');
  }

  const isAdmin = user?.roles.includes('SuperAdministrator') ?? false;
  const canManageCourses = user?.permissions.includes('courses.manage') ?? false;
  const canReview = canManageCourses && (user?.permissions.includes('courses.review') ?? false);
  const homePath = user ? getHomePathForUser(user) : '/student';
  const homeLabel = user && (isAdmin || user.roles.includes('Instructor')) ? 'Workspace' : 'My learning';

  return (
    <div className="site-shell">
      <a className="skip-link" href="#main-content">Skip to content</a>
      <header className="site-header" ref={headerRef}>
        <Link className="brand" to="/" aria-label="Alpha Medical Academy home">
          <span className="brand-mark" aria-hidden="true">A</span>
          <span className="brand-name">Alpha <strong>Medical Academy</strong></span>
        </Link>

        <div className="desktop-nav" ref={desktopRef}>
          <nav className="main-nav" aria-label="Main navigation">
            <NavLink to="/" end>Home</NavLink>
            <div className="nav-dropdown">
              <button
                aria-expanded={desktopMenu === 'courses'}
                className={desktopMenu === 'courses' ? 'nav-trigger is-active' : 'nav-trigger'}
                onClick={() => setDesktopMenu((current) => (current === 'courses' ? null : 'courses'))}
                type="button"
              >
                Courses <span aria-hidden="true"><ChevronDown size={15} /></span>
              </button>
              {desktopMenu === 'courses' && (
                <div className="nav-mega">
                  <div className="nav-mega-col">
                    <span className="nav-mega-title">Categories</span>
                    {categories.slice(0, 6).map((category) => (
                      <Link key={category.id} to={`/courses?categoryId=${encodeURIComponent(category.id)}`}>
                        {category.name}
                      </Link>
                    ))}
                    <Link className="nav-mega-more" to="/categories">All categories <ArrowRight size={14} aria-hidden="true" /></Link>
                  </div>
                  <div className="nav-mega-col">
                    <span className="nav-mega-title">Departments</span>
                    {departments.slice(0, 6).map((department) => (
                      <Link key={department.id} to={`/courses?departmentId=${encodeURIComponent(department.id)}`}>
                        {department.name}
                      </Link>
                    ))}
                    <Link className="nav-mega-more" to="/departments">All departments <ArrowRight size={14} aria-hidden="true" /></Link>
                  </div>
                  <div className="nav-mega-col nav-mega-feature">
                    <span className="nav-mega-title">Start here</span>
                    <Link to="/courses">Browse all courses</Link>
                    <Link to="/membership">Membership</Link>
                    <Link to="/pricing">Pricing</Link>
                  </div>
                </div>
              )}
            </div>
            <NavLink to="/departments">Departments</NavLink>
            <NavLink to="/learning-pathways">Learning Pathways</NavLink>
            <NavLink to="/about">About</NavLink>
            <NavLink to="/admissions">Admissions</NavLink>
            <div className="nav-dropdown">
              <button
                aria-expanded={desktopMenu === 'more'}
                className={desktopMenu === 'more' ? 'nav-trigger is-active' : 'nav-trigger'}
                onClick={() => setDesktopMenu((current) => (current === 'more' ? null : 'more'))}
                type="button"
              >
                More <span aria-hidden="true"><ChevronDown size={15} /></span>
              </button>
              {desktopMenu === 'more' && (
                <div className="nav-dropdown-panel">
                  <NavLink to="/instructors">Instructors</NavLink>
                  <NavLink to="/blog">Journal</NavLink>
                  <NavLink to="/news">News</NavLink>
                  <NavLink to="/testimonials">Testimonials</NavLink>
                  <NavLink to="/pricing">Pricing</NavLink>
                  <NavLink to="/faq">FAQ</NavLink>
                  <NavLink to="/contact">Contact</NavLink>
                </div>
              )}
            </div>
          </nav>
        </div>

        <div className="header-actions">
          <div className="header-search" ref={searchRef}>
            <form className="header-search-form" onSubmit={submitSearch} role="search">
              <label className="sr-only" htmlFor="header-search-input">Search courses</label>
              <span aria-hidden="true"><Search size={16} /></span>
              <input
                id="header-search-input"
                placeholder="Search courses"
                value={searchTerm}
                onFocus={() => setSearchOpen(true)}
                onChange={(event) => {
                  setSearchTerm(event.target.value);
                  setSearchOpen(true);
                }}
              />
            </form>
            {searchOpen && searchTerm.trim().length >= 2 && (
              <div className="header-search-dropdown">
                {searchLoading && <p className="header-search-hint" role="status">Searching…</p>}
                {!searchLoading && searchError && <p className="header-search-hint" role="alert">{searchError}</p>}
                {!searchLoading && !searchError && searchResults.length === 0 && (
                  <p className="header-search-hint">No courses match “{searchTerm.trim()}”.</p>
                )}
                {!searchLoading && !searchError && searchResults.length > 0 && (
                  <ul>
                    {searchResults.map((course) => (
                      <li key={course.id}>
                        <Link to={`/courses/${encodeURIComponent(course.slug)}`} onClick={() => setSearchOpen(false)}>
                          <span className="header-search-result-title">{course.title}</span>
                          <span className="header-search-result-meta">{course.department} · {course.category}</span>
                        </Link>
                      </li>
                    ))}
                  </ul>
                )}
                <button className="header-search-all" onClick={() => { setSearchOpen(false); navigate(`/courses?search=${encodeURIComponent(searchTerm.trim())}`); }} type="button">
                  See all results <ArrowRight size={14} aria-hidden="true" />
                </button>
              </div>
            )}
          </div>

          <ThemeToggle />
          <div className="lang-selector" ref={langRef}>
            <button
              aria-expanded={langOpen}
              aria-label="Select language"
              className={langOpen ? 'lang-trigger is-active' : 'lang-trigger'}
              onClick={() => setLangOpen((current) => !current)}
              type="button"
            >
              <span aria-hidden="true"><Globe size={18} /></span>
            </button>
            {langOpen && (
              <div className="lang-dropdown" role="menu">
                {SUPPORTED_LOCALES.map((lng) => (
                  <button
                    key={lng}
                    className="lang-option"
                    onClick={() => changeLanguage(lng)}
                    role="menuitem"
                    type="button"
                  >
                    <span className="lang-flag">{LOCALE_INFO[lng].nativeName}</span>
                  </button>
                ))}
              </div>
            )}
          </div>
          {user ? (
            <>
              <NotificationLink />
              <div className="account-menu" ref={accountRef}>
                <button
                  aria-expanded={accountOpen}
                  className="account-trigger"
                  onClick={() => setAccountOpen((current) => !current)}
                  type="button"
                >
                  <span className="account-avatar" aria-hidden="true">{(user.firstName[0] ?? 'A').toUpperCase()}</span>
                  <span className="account-name">{user.firstName}</span>
                  <span aria-hidden="true"><ChevronDown size={15} /></span>
                </button>
                {accountOpen && (
                  <div className="account-dropdown">
                    <div className="account-dropdown-head">
                      <strong>{user.firstName} {user.lastName}</strong>
                      <span>{user.email}</span>
                    </div>
                    <Link to={homePath}>{homeLabel}</Link>
                    <Link to="/student/wishlist">Wishlist</Link>
                    <Link to="/student/assignments">Assignments</Link>
                    <Link to="/student/account">Account settings</Link>
                    {canManageCourses && <Link to="/instructor/courses">Course studio</Link>}
                    {canManageCourses && <Link to="/instructor/settings">Instructor settings</Link>}
                    {canReview && <Link to="/academic/review">Review courses</Link>}
                    {isAdmin && <Link to="/admin/users">Manage users</Link>}
                    {isAdmin && <Link to="/admin/roles">Roles &amp; permissions</Link>}
                    <button className="account-signout" onClick={handleSignOut} type="button">Sign out</button>
                  </div>
                )}
              </div>
            </>
          ) : (
            <>
              <Link className="button button-quiet header-login" to="/login">Log in</Link>
              <Link className="button button-primary header-join" to="/register">Get started <span aria-hidden="true"><ArrowUpRight size={15} /></span></Link>
            </>
          )}
          <button
            aria-expanded={mobileOpen}
            aria-label="Toggle navigation menu"
            className="mobile-toggle"
            onClick={() => setMobileOpen((current) => !current)}
            type="button"
          >
            <span />
            <span />
            <span />
          </button>
        </div>
      </header>

      {mobileOpen && (
        <div className="mobile-drawer" role="dialog" aria-label="Mobile navigation">
          <nav className="mobile-nav" aria-label="Mobile navigation">
            <MobileLink to="/" onNavigate={() => setMobileOpen(false)}>Home</MobileLink>
            <MobileLink to="/courses" onNavigate={() => setMobileOpen(false)}>Browse courses</MobileLink>
            <MobileLink to="/categories" onNavigate={() => setMobileOpen(false)}>Course categories</MobileLink>
            <MobileLink to="/departments" onNavigate={() => setMobileOpen(false)}>Medical departments</MobileLink>
            <MobileLink to="/instructors" onNavigate={() => setMobileOpen(false)}>Instructors</MobileLink>
            <MobileLink to="/blog" onNavigate={() => setMobileOpen(false)}>Journal</MobileLink>
            <MobileLink to="/news" onNavigate={() => setMobileOpen(false)}>News</MobileLink>
            <MobileLink to="/pricing" onNavigate={() => setMobileOpen(false)}>Pricing</MobileLink>
            <MobileLink to="/membership" onNavigate={() => setMobileOpen(false)}>Membership</MobileLink>
            <MobileLink to="/testimonials" onNavigate={() => setMobileOpen(false)}>Testimonials</MobileLink>
            <MobileLink to="/about" onNavigate={() => setMobileOpen(false)}>About us</MobileLink>
            <MobileLink to="/faq" onNavigate={() => setMobileOpen(false)}>FAQ</MobileLink>
            <MobileLink to="/contact" onNavigate={() => setMobileOpen(false)}>Contact</MobileLink>
          </nav>
          <div className="mobile-nav-footer">
            {user ? (
              <>
                <Link className="button button-outline" to={homePath} onClick={() => setMobileOpen(false)}>{homeLabel}</Link>
                <button className="button button-quiet" onClick={handleSignOut} type="button">Sign out</button>
              </>
            ) : (
              <>
                <Link className="button button-outline" to="/login" onClick={() => setMobileOpen(false)}>Log in</Link>
                <Link className="button button-primary" to="/register" onClick={() => setMobileOpen(false)}>Get started</Link>
              </>
            )}
          </div>
        </div>
      )}

      {(serviceError || signOutError) && (
        <div className="service-notice" role="status">{serviceError ?? signOutError}</div>
      )}

      <main id="main-content">
        <Outlet />
      </main>
      <ToastViewport />

      <footer className="site-footer pub-footer">
        <div className="pub-footer-top">
          <div className="pub-footer-brand">
            <Link className="brand brand-footer" to="/">
              <span className="brand-mark" aria-hidden="true">A</span>
              <span className="brand-name">Alpha <strong>Medical Academy</strong></span>
            </Link>
            <p>Learn Medicine. Advance Knowledge. Transform Healthcare.</p>
          </div>
          <div className="pub-footer-links">
            <div>
              <h3>Explore</h3>
              <Link to="/courses">Courses</Link>
              <Link to="/categories">Categories</Link>
              <Link to="/departments">Departments</Link>
              <Link to="/learning-pathways">Learning Pathways</Link>
              <Link to="/instructors">Instructors</Link>
            </div>
            <div>
              <h3>Academy</h3>
              <Link to="/about">About</Link>
              <Link to="/admissions">Admissions</Link>
              <Link to="/blog">Journal</Link>
              <Link to="/news">News</Link>
              <Link to="/testimonials">Testimonials</Link>
            </div>
            <div>
              <h3>Support</h3>
              <Link to="/contact">Contact</Link>
              <Link to="/faq">FAQ</Link>
              <Link to="/pricing">Pricing</Link>
              <Link to="/membership">Membership</Link>
            </div>
          </div>
          <div className="pub-footer-newsletter">
            <h3>Newsletter</h3>
            <p>Learning notes and academy news, delivered.</p>
            <NewsletterForm />
          </div>
        </div>
        <div className="pub-footer-bottom">
          <span><Copyright size={14} aria-hidden="true" /> {new Date().getFullYear()} Alpha Medical Academy</span>
          <nav aria-label="Legal">
            <Link to="/privacy">Privacy</Link>
            <Link to="/terms">Terms</Link>
            <Link to="/refund">Refund</Link>
          </nav>
        </div>
      </footer>
    </div>
  );
}

function MobileLink({ to, children, onNavigate }: { to: string; children: ReactNode; onNavigate: () => void }) {
  return (
    <NavLink to={to} onClick={onNavigate}>
      {children}
    </NavLink>
  );
}