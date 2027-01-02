import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { Link, NavLink, useLocation, useNavigate } from 'react-router-dom';
import { ArrowRight, ArrowUpRight, ChevronDown, Globe, Search } from 'lucide-react';
import { apiRequest } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { getHomePathForUser } from '../auth/roleHome';
import { NotificationLink } from '../notifications/NotificationLink';
import { ThemeToggle } from '../../theme/ThemeToggle';
import { useTranslation } from '../../i18n/LanguageContext';
import { SUPPORTED_LOCALES, LOCALE_INFO, setLanguage } from '../../i18n';
import type { CourseCategory, CourseSummary, Department, PagedResult } from '../catalog/types';

export function SiteHeader() {
  const { user, signOut } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const { t } = useTranslation();
  const [signOutError, setSignOutError] = useState<string | null>(null);
  const [mobileOpen, setMobileOpen] = useState(false);
  const [desktopMenu, setDesktopMenu] = useState<'courses' | 'more' | null>(null);
  const [accountOpen, setAccountOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const [searchTerm, setSearchTerm] = useState('');
  const [searchResults, setSearchResults] = useState<CourseSummary[]>([]);
  const [deptMatches, setDeptMatches] = useState<Department[]>([]);
  const [instructorMatches, setInstructorMatches] = useState<Array<{ slug: string; name: string }>>([]);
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
  const [instructors, setInstructors] = useState<Array<{ slug: string; name: string; department: string }>>([]);

  async function changeLanguage(lng: string) {
    await setLanguage(lng as 'en' | 'fa' | 'ps');
    setLangOpen(false);
  }

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<CourseCategory[]>('/categories'),
      apiRequest<Department[]>('/departments'),
      apiRequest<Array<{ slug: string; name: string; department: string }>>('/content/instructors'),
    ])
      .then(([categoryData, departmentData, instructorData]) => {
        if (!active) return;
        setCategories(categoryData);
        setDepartments(departmentData);
        setInstructors(instructorData);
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
        setLangOpen(false);
        setMobileOpen(false);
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
    function handleKey(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        setDesktopMenu(null);
        setAccountOpen(false);
        setSearchOpen(false);
        setLangOpen(false);
        setMobileOpen(false);
      }
    }
    document.addEventListener('keydown', handleKey);
    return () => document.removeEventListener('keydown', handleKey);
  }, []);

  useEffect(() => {
    const term = searchTerm.trim();
    if (term.length < 2) {
      queueMicrotask(() => {
        setSearchResults([]);
        setDeptMatches([]);
        setInstructorMatches([]);
      });
      return;
    }
    let active = true;
    const handle = window.setTimeout(() => {
      setSearchLoading(true);
      apiRequest<PagedResult<CourseSummary>>(`/courses?search=${encodeURIComponent(term)}&pageSize=5`)
        .then((result) => {
          if (!active) return;
          setSearchResults(result.items);
          setSearchError(null);
          const lower = term.toLowerCase();
          setDeptMatches(departments.filter((d) => d.name.toLowerCase().includes(lower)).slice(0, 4));
          setInstructorMatches(instructors.filter((i) => i.name.toLowerCase().includes(lower)).slice(0, 4));
        })
        .catch((error: unknown) => {
          if (!active) return;
          setSearchError(error instanceof Error ? error.message : t('home.chrome.searchUnavailable'));
        })
        .finally(() => {
          if (active) setSearchLoading(false);
        });
    }, 280);
    return () => {
      active = false;
      window.clearTimeout(handle);
    };
  }, [searchTerm, t, departments, instructors]);

  async function handleSignOut() {
    setSignOutError(null);
    try {
      await signOut();
    } catch (error) {
      setSignOutError(error instanceof Error ? error.message : t('home.chrome.signOutError'));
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
  const homeLabel = user && (isAdmin || user.roles.includes('Instructor'))
    ? t('home.chrome.workspace')
    : t('home.chrome.myLearning');

  return (
    <header className="home-header" ref={headerRef}>
      <div className="home-header-inner">
        <Link className="home-brand" to="/" aria-label={t('home.chrome.homeLabel')}>
          <span className="home-brand-mark" aria-hidden="true">A</span>
          <span className="home-brand-name">Alpha <strong>Medical Academy</strong></span>
        </Link>

        <div className="home-desktop-nav" ref={desktopRef}>
          <nav className="home-main-nav" aria-label={t('home.chrome.mainNav')}>
            <NavLink to="/" end>{t('navigation.home')}</NavLink>
            <div className="home-nav-dropdown">
              <button
                aria-expanded={desktopMenu === 'courses'}
                className={desktopMenu === 'courses' ? 'home-nav-trigger is-active' : 'home-nav-trigger'}
                onClick={() => setDesktopMenu((current) => (current === 'courses' ? null : 'courses'))}
                type="button"
              >
                {t('navigation.courses')} <span aria-hidden="true"><ChevronDown size={15} /></span>
              </button>
              {desktopMenu === 'courses' && (
                <div className="home-nav-mega">
                  <div className="home-nav-mega-col">
                    <span className="home-nav-mega-title">{t('navigation.categories')}</span>
                    {categories.slice(0, 6).map((category) => (
                      <Link key={category.id} to={`/courses?categoryId=${encodeURIComponent(category.id)}`}>
                        {category.name}
                      </Link>
                    ))}
                    <Link className="home-nav-mega-more" to="/categories">
                      {t('home.chrome.allCategories')} <ArrowRight size={14} aria-hidden="true" />
                    </Link>
                  </div>
                  <div className="home-nav-mega-col">
                    <span className="home-nav-mega-title">{t('navigation.departments')}</span>
                    {departments.slice(0, 6).map((department) => (
                      <Link key={department.id} to={`/courses?departmentId=${encodeURIComponent(department.id)}`}>
                        {department.name}
                      </Link>
                    ))}
                    <Link className="home-nav-mega-more" to="/departments">
                      {t('home.chrome.allDepartments')} <ArrowRight size={14} aria-hidden="true" />
                    </Link>
                  </div>
                  <div className="home-nav-mega-col home-nav-mega-feature">
                    <span className="home-nav-mega-title">{t('home.chrome.startHere')}</span>
                    <Link to="/courses">{t('home.chrome.browseAllCourses')}</Link>
                    <Link to="/membership">{t('navigation.membership')}</Link>
                    <Link to="/pricing">{t('navigation.pricing')}</Link>
                  </div>
                </div>
              )}
            </div>
            <NavLink to="/departments">{t('navigation.departments')}</NavLink>
            <NavLink to="/learning-pathways">{t('home.chrome.learningPathways')}</NavLink>
            <NavLink to="/about">{t('navigation.about')}</NavLink>
            <NavLink to="/admissions">{t('home.chrome.admissions')}</NavLink>
            <div className="home-nav-dropdown">
              <button
                aria-expanded={desktopMenu === 'more'}
                className={desktopMenu === 'more' ? 'home-nav-trigger is-active' : 'home-nav-trigger'}
                onClick={() => setDesktopMenu((current) => (current === 'more' ? null : 'more'))}
                type="button"
              >
                {t('home.chrome.more')} <span aria-hidden="true"><ChevronDown size={15} /></span>
              </button>
              {desktopMenu === 'more' && (
                <div className="home-nav-dropdown-panel">
                  <NavLink to="/instructors">{t('navigation.instructors')}</NavLink>
                  <NavLink to="/blog">{t('home.chrome.journal')}</NavLink>
                  <NavLink to="/news">{t('navigation.news')}</NavLink>
                  <NavLink to="/testimonials">{t('navigation.testimonials')}</NavLink>
                  <NavLink to="/pricing">{t('navigation.pricing')}</NavLink>
                  <NavLink to="/faq">{t('navigation.faq')}</NavLink>
                  <NavLink to="/contact">{t('navigation.contact')}</NavLink>
                </div>
              )}
            </div>
          </nav>
        </div>

        <div className="home-header-actions">
          <div className="home-header-search" ref={searchRef}>
            <form className="home-header-search-form" onSubmit={submitSearch} role="search">
              <label className="sr-only" htmlFor="header-search-input">{t('home.chrome.searchCourses')}</label>
              <span aria-hidden="true"><Search size={16} /></span>
              <input
                id="header-search-input"
                type="search"
                placeholder={t('home.chrome.searchCourses')}
                value={searchTerm}
                onFocus={() => setSearchOpen(true)}
                onChange={(event) => {
                  setSearchTerm(event.target.value);
                  setSearchOpen(true);
                }}
              />
            </form>
            {searchOpen && searchTerm.trim().length >= 2 && (
              <div className="home-header-search-dropdown">
                {searchLoading && <p className="home-header-search-hint" role="status">{t('home.chrome.searching')}</p>}
                {!searchLoading && searchError && <p className="home-header-search-hint" role="alert">{searchError}</p>}
                {!searchLoading && !searchError && searchResults.length === 0 && (
                  <p className="home-header-search-hint">
                    {t('home.chrome.noMatches', { term: searchTerm.trim() })}
                  </p>
                )}
                {!searchLoading && !searchError && (searchResults.length > 0 || deptMatches.length > 0 || instructorMatches.length > 0) && (
                  <div className="home-header-search-groups">
                    {searchResults.length > 0 && (
                      <div>
                        <p className="home-header-search-group-title">Courses</p>
                        <ul>
                          {searchResults.map((course) => (
                            <li key={course.id}>
                              <Link to={`/courses/${encodeURIComponent(course.slug)}`} onClick={() => setSearchOpen(false)}>
                                <span className="home-header-search-title">{course.title}</span>
                                <span className="home-header-search-meta">{course.department} · {course.category}</span>
                              </Link>
                            </li>
                          ))}
                        </ul>
                      </div>
                    )}
                    {deptMatches.length > 0 && (
                      <div>
                        <p className="home-header-search-group-title">Departments</p>
                        <ul>
                          {deptMatches.map((dept) => (
                            <li key={dept.id}>
                              <Link to={`/courses?departmentId=${encodeURIComponent(dept.id)}`} onClick={() => setSearchOpen(false)}>
                                <span className="home-header-search-title">{dept.name}</span>
                              </Link>
                            </li>
                          ))}
                        </ul>
                      </div>
                    )}
                    {instructorMatches.length > 0 && (
                      <div>
                        <p className="home-header-search-group-title">Instructors</p>
                        <ul>
                          {instructorMatches.map((inst) => (
                            <li key={inst.slug}>
                              <Link to={`/instructors/${encodeURIComponent(inst.slug)}`} onClick={() => setSearchOpen(false)}>
                                <span className="home-header-search-title">{inst.name}</span>
                              </Link>
                            </li>
                          ))}
                        </ul>
                      </div>
                    )}
                  </div>
                )}
                <button
                  className="home-header-search-all"
                  onClick={() => {
                    setSearchOpen(false);
                    navigate(`/courses?search=${encodeURIComponent(searchTerm.trim())}`);
                  }}
                  type="button"
                >
                  {t('home.chrome.seeAllResults')} <ArrowRight size={14} aria-hidden="true" />
                </button>
              </div>
            )}
          </div>

          <ThemeToggle
            ariaLabel={t('home.chrome.themePreference')}
            label={t('home.chrome.theme')}
            labels={{ light: t('home.chrome.themeLight'), dark: t('home.chrome.themeDark'), system: t('home.chrome.themeSystem') }}
          />

          <div className="home-lang" ref={langRef}>
            <button
              aria-expanded={langOpen}
              aria-label={t('home.chrome.selectLanguage')}
              className={langOpen ? 'home-lang-trigger is-active' : 'home-lang-trigger'}
              onClick={() => setLangOpen((current) => !current)}
              type="button"
            >
              <span aria-hidden="true"><Globe size={18} /></span>
            </button>
            {langOpen && (
              <div className="home-lang-dropdown" role="menu">
                {SUPPORTED_LOCALES.map((lng) => (
                  <button
                    key={lng}
                    className="home-lang-option"
                    onClick={() => changeLanguage(lng)}
                    role="menuitem"
                    type="button"
                  >
                    {LOCALE_INFO[lng].nativeName}
                  </button>
                ))}
              </div>
            )}
          </div>

          {user ? (
            <>
              <NotificationLink />
              <div className="home-account" ref={accountRef}>
                <button
                  aria-expanded={accountOpen}
                  className="home-account-trigger"
                  onClick={() => setAccountOpen((current) => !current)}
                  type="button"
                >
                  <span className="home-account-avatar" aria-hidden="true">{(user.firstName[0] ?? 'A').toUpperCase()}</span>
                  <span className="home-account-name">{user.firstName}</span>
                  <span aria-hidden="true"><ChevronDown size={15} /></span>
                </button>
                {accountOpen && (
                  <div className="home-account-dropdown">
                    <div className="home-account-head">
                      <strong>{user.firstName} {user.lastName}</strong>
                      <span>{user.email}</span>
                    </div>
                    <Link to={homePath}>{homeLabel}</Link>
                    <Link to="/student/wishlist">{t('navigation.wishlist')}</Link>
                    <Link to="/student/assignments">{t('navigation.assignments')}</Link>
                    <Link to="/student/account">{t('home.chrome.accountSettings')}</Link>
                    {canManageCourses && <Link to="/instructor/courses">{t('home.chrome.courseStudio')}</Link>}
                    {canManageCourses && <Link to="/instructor/settings">{t('home.chrome.instructorSettings')}</Link>}
                    {canReview && <Link to="/academic/review">{t('home.chrome.reviewCourses')}</Link>}
                    {isAdmin && <Link to="/admin/users">{t('home.chrome.manageUsers')}</Link>}
                    {isAdmin && <Link to="/admin/roles">{t('home.chrome.rolesPermissions')}</Link>}
                    <button className="home-account-signout" onClick={handleSignOut} type="button">
                      {t('home.chrome.signOut')}
                    </button>
                  </div>
                )}
              </div>
            </>
          ) : (
            <>
              <Link className="home-header-login" to="/login">{t('home.chrome.logIn')}</Link>
              <Link className="home-btn home-btn-gold home-header-join" to="/register">
                {t('home.chrome.getStarted')} <ArrowUpRight size={15} aria-hidden="true" />
              </Link>
            </>
          )}

          <button
            aria-expanded={mobileOpen}
            aria-label={t('home.chrome.toggleMenu')}
            className="home-mobile-toggle"
            onClick={() => setMobileOpen((current) => !current)}
            type="button"
          >
            <span />
            <span />
            <span />
          </button>
        </div>
      </div>

      {signOutError && <p className="home-header-notice" role="alert">{signOutError}</p>}

      {mobileOpen && (
        <div className="home-mobile-drawer" role="dialog" aria-label={t('home.chrome.mobileNav')}>
          <div className="home-mobile-preferences">
            <ThemeToggle
              ariaLabel={t('home.chrome.themePreference')}
              label={t('home.chrome.theme')}
              labels={{ light: t('home.chrome.themeLight'), dark: t('home.chrome.themeDark'), system: t('home.chrome.themeSystem') }}
            />
            <div className="home-mobile-langs">
              {SUPPORTED_LOCALES.map((lng) => (
                <button
                  key={lng}
                  type="button"
                  onClick={() => changeLanguage(lng)}
                  aria-label={`${t('home.chrome.selectLanguage')}: ${LOCALE_INFO[lng].nativeName}`}
                >
                  {LOCALE_INFO[lng].nativeName}
                </button>
              ))}
            </div>
          </div>
          <nav className="home-mobile-nav" aria-label={t('home.chrome.mobileNav')}>
            <MobileLink to="/">{t('navigation.home')}</MobileLink>
            <MobileLink to="/courses">{t('home.chrome.mobileBrowse')}</MobileLink>
            <MobileLink to="/categories">{t('home.chrome.mobileCategories')}</MobileLink>
            <MobileLink to="/departments">{t('home.chrome.mobileDepartments')}</MobileLink>
            <MobileLink to="/learning-pathways">{t('home.chrome.learningPathways')}</MobileLink>
            <MobileLink to="/instructors">{t('navigation.instructors')}</MobileLink>
            <MobileLink to="/blog">{t('home.chrome.journal')}</MobileLink>
            <MobileLink to="/news">{t('navigation.news')}</MobileLink>
            <MobileLink to="/pricing">{t('navigation.pricing')}</MobileLink>
            <MobileLink to="/membership">{t('navigation.membership')}</MobileLink>
            <MobileLink to="/testimonials">{t('navigation.testimonials')}</MobileLink>
            <MobileLink to="/about">{t('home.chrome.mobileAbout')}</MobileLink>
            <MobileLink to="/faq">{t('navigation.faq')}</MobileLink>
            <MobileLink to="/contact">{t('navigation.contact')}</MobileLink>
          </nav>
          <div className="home-mobile-nav-footer">
            {user ? (
              <>
                <Link className="home-btn home-btn-outline-light" to={homePath}>{homeLabel}</Link>
                <button className="home-btn home-btn-ghost" onClick={handleSignOut} type="button">
                  {t('home.chrome.signOut')}
                </button>
              </>
            ) : (
              <>
                <Link className="home-btn home-btn-outline-light" to="/login">{t('home.chrome.logIn')}</Link>
                <Link className="home-btn home-btn-gold" to="/register">{t('home.chrome.getStarted')}</Link>
              </>
            )}
          </div>
        </div>
      )}
    </header>
  );
}

function MobileLink({ to, children }: { to: string; children: ReactNode }) {
  return <NavLink to={to}>{children}</NavLink>;
}
