import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import {
  AlertCircle, ChevronLeft, ChevronRight, LayoutGrid, List, Lock, Plus, RefreshCw, Search, X,
} from 'lucide-react';
import './CourseLibrary.css';
import { ApiError } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { useTranslation } from '../../i18n/LanguageContext';
import {
  archiveCourse,
  deleteDraftCourse,
  duplicateCourse,
  getCourseStatistics,
  listLibraryCourses,
  type CourseLibraryItem,
  type CourseStatistics,
  type LibraryCourseStatus,
} from './courseLibraryApi';
import {
  CourseGridCard, CourseRow, CourseSkeletonGrid, CourseSkeletonList,
} from './CourseItemRow';
import { CreateCourseDrawer } from './CreateCourseDrawer';

const PAGE_SIZE = 10;

const STATUS_VALUES: LibraryCourseStatus[] = [
  'Draft', 'PendingReview', 'Approved', 'Published', 'Unpublished', 'Rejected', 'Archived',
];

const SORT_OPTIONS = [
  { value: 'edited', sortBy: 'updatedAtUtc', sortDir: 'desc' as const },
  { value: 'title', sortBy: 'title', sortDir: 'asc' as const },
  { value: 'newest', sortBy: 'createdAtUtc', sortDir: 'desc' as const },
];

const TAB_KEYS: { status: LibraryCourseStatus | ''; labelKey: string; countKey: keyof CourseStatistics | null }[] = [
  { status: '', labelKey: 'instructorCourses.all', countKey: 'total' },
  { status: 'Draft', labelKey: 'instructorCourses.status.Draft', countKey: 'draft' },
  { status: 'PendingReview', labelKey: 'instructorCourses.status.PendingReview', countKey: 'pendingReview' },
  { status: 'Published', labelKey: 'instructorCourses.status.Published', countKey: 'published' },
  { status: 'Rejected', labelKey: 'instructorCourses.status.Rejected', countKey: 'needsRevision' },
  { status: 'Archived', labelKey: 'instructorCourses.status.Archived', countKey: 'archived' },
];

type ViewMode = 'list' | 'grid';
type ToastState = { kind: 'success' | 'error'; message: string; retry?: () => void };
type ConfirmState = { action: 'archive' | 'delete'; course: CourseLibraryItem } | null;

export function CourseLibraryPage() {
  const { user } = useAuth();
  const { t, language } = useTranslation();
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();

  const q = searchParams.get('q') ?? '';
  const statusParam = searchParams.get('status') ?? '';
  const status = STATUS_VALUES.includes(statusParam as LibraryCourseStatus)
    ? (statusParam as LibraryCourseStatus)
    : '';
  const sortParam = searchParams.get('sort') ?? 'edited';
  const sort = SORT_OPTIONS.some((option) => option.value === sortParam) ? sortParam : 'edited';
  const page = Math.max(1, Number.parseInt(searchParams.get('page') ?? '1', 10) || 1);

  const [searchInput, setSearchInput] = useState(q);
  const [items, setItems] = useState<CourseLibraryItem[] | null>(null);
  const [total, setTotal] = useState(0);
  const [stats, setStats] = useState<CourseStatistics | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<{ status?: number; message: string } | null>(null);
  const [reloadToken, setReloadToken] = useState(0);
  const [createOpen, setCreateOpen] = useState(false);
  const [confirm, setConfirm] = useState<ConfirmState>(null);
  const [confirmBusy, setConfirmBusy] = useState(false);
  const [confirmError, setConfirmError] = useState<string | null>(null);
  const [toast, setToast] = useState<ToastState | null>(null);
  const confirmButtonRef = useRef<HTMLButtonElement>(null);

  const viewKey = `alpha-instructor-course-view:${user?.id ?? 'anonymous'}`;
  const [view, setView] = useState<ViewMode>(() => {
    try {
      return localStorage.getItem(viewKey) === 'grid' ? 'grid' : 'list';
    } catch {
      return 'list';
    }
  });

  useEffect(() => {
    try {
      localStorage.setItem(viewKey, view);
    } catch {
      /* storage may be unavailable */
    }
  }, [view, viewKey]);

  const updateQuery = useCallback((patch: Record<string, string | number | undefined>) => {
    setSearchParams((current) => {
      const next = new URLSearchParams(current);
      Object.entries(patch).forEach(([key, value]) => {
        const isDefault = value === undefined || value === '' || (key === 'page' && Number(value) <= 1);
        if (isDefault) next.delete(key);
        else next.set(key, String(value));
      });
      return next;
    });
  }, [setSearchParams]);

  useEffect(() => {
    setSearchInput(q);
  }, [q]);

  useEffect(() => {
    if (searchInput === q) return;
    const timer = window.setTimeout(() => {
      updateQuery({ q: searchInput.trim(), page: 1 });
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput, q, updateQuery]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError(null);
    const sortOption = SORT_OPTIONS.find((option) => option.value === sort) ?? SORT_OPTIONS[0];
    listLibraryCourses({
      search: q,
      status,
      page,
      pageSize: PAGE_SIZE,
      sortBy: sortOption.sortBy,
      sortDir: sortOption.sortDir,
    })
      .then((data) => {
        if (!active) return;
        setItems(data.items);
        setTotal(data.total);
        setLoading(false);
        if (data.items.length === 0 && data.total > 0) {
          const lastPage = Math.max(1, Math.ceil(data.total / PAGE_SIZE));
          if (page > lastPage) updateQuery({ page: lastPage });
        }
      })
      .catch((err: unknown) => {
        if (!active) return;
        setItems(null);
        setTotal(0);
        setLoading(false);
        setError({
          status: err instanceof ApiError ? err.status : undefined,
          message: err instanceof Error ? err.message : t('instructorCourses.error.title'),
        });
      });
    return () => { active = false; };
  }, [q, status, sort, page, reloadToken, t, updateQuery]);

  useEffect(() => {
    let active = true;
    getCourseStatistics()
      .then((data) => { if (active) setStats(data); })
      .catch(() => { /* counters stay hidden when statistics fail */ });
    return () => { active = false; };
  }, [reloadToken]);

  useEffect(() => {
    if (!toast || toast.kind !== 'success') return;
    const timer = window.setTimeout(() => setToast(null), 4000);
    return () => window.clearTimeout(timer);
  }, [toast]);

  useEffect(() => {
    if (!confirm) return;
    confirmButtonRef.current?.focus();
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !confirmBusy) setConfirm(null);
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  }, [confirm, confirmBusy]);

  const reload = useCallback(() => setReloadToken((value) => value + 1), []);

  async function runArchive(course: CourseLibraryItem) {
    try {
      await archiveCourse(course.id, 'Archived from course library');
      setConfirm(null);
      setToast({ kind: 'success', message: t('instructorCourses.toast.archived') });
      reload();
    } catch (err) {
      const message = err instanceof Error ? err.message : t('instructorCourses.toast.failed');
      if (confirm) setConfirmError(message);
      else {
        setToast({
          kind: 'error',
          message,
          retry: () => { void runArchive(course); },
        });
      }
    }
  }

  async function runDelete(course: CourseLibraryItem) {
    try {
      await deleteDraftCourse(course.id);
      setConfirm(null);
      setToast({ kind: 'success', message: t('instructorCourses.toast.deleted') });
      reload();
    } catch (err) {
      const message = err instanceof Error ? err.message : t('instructorCourses.toast.failed');
      if (confirm) setConfirmError(message);
      else {
        setToast({
          kind: 'error',
          message,
          retry: () => { void runDelete(course); },
        });
      }
    }
  }

  async function runDuplicate(course: CourseLibraryItem) {
    try {
      await duplicateCourse(course.id);
      setToast({ kind: 'success', message: t('instructorCourses.toast.duplicated') });
      reload();
    } catch (err) {
      const message = err instanceof Error ? err.message : t('instructorCourses.toast.failed');
      setToast({
        kind: 'error',
        message,
        retry: () => { void runDuplicate(course); },
      });
    }
  }

  async function handleConfirm() {
    if (!confirm || confirmBusy) return;
    setConfirmBusy(true);
    setConfirmError(null);
    if (confirm.action === 'archive') await runArchive(confirm.course);
    else await runDelete(confirm.course);
    setConfirmBusy(false);
  }

  const hasFilters = Boolean(q || status);
  const totalPages = Math.max(1, Math.ceil(total / PAGE_SIZE));
  const rangeFrom = total === 0 ? 0 : (page - 1) * PAGE_SIZE + 1;
  const rangeTo = Math.min(total, page * PAGE_SIZE);

  const localeNumber = useMemo(() => new Intl.NumberFormat(language), [language]);

  function clearFilters() {
    updateQuery({ q: '', status: '', page: 1 });
    setSearchInput('');
  }

  return (
    <div className="cl-page">
      <header className="cl-header">
        <div>
          <h1 className="cl-page-title">{t('instructorCourses.title')}</h1>
          <p className="cl-page-description">{t('instructorCourses.description')}</p>
        </div>
        <button type="button" className="cl-btn cl-btn-primary cl-create-btn" onClick={() => setCreateOpen(true)}>
          <Plus size={18} aria-hidden="true" />
          {t('instructorCourses.createCourse')}
        </button>
      </header>

      <div className="cl-toolbar">
        <div className="cl-search">
          <span className="cl-search-icon" aria-hidden="true"><Search size={16} /></span>
          <label htmlFor="cl-search-input" className="visually-hidden">{t('instructorCourses.searchLabel')}</label>
          <input
            id="cl-search-input"
            type="search"
            value={searchInput}
            placeholder={t('instructorCourses.searchPlaceholder')}
            onChange={(event) => setSearchInput(event.target.value)}
            autoComplete="off"
          />
          {searchInput && (
            <button
              type="button"
              className="cl-search-clear"
              aria-label={t('instructorCourses.clearSearch')}
              onClick={() => { setSearchInput(''); updateQuery({ q: '', page: 1 }); }}
            >
              <X size={14} aria-hidden="true" />
            </button>
          )}
        </div>

        <div className="cl-select">
          <label htmlFor="cl-status-filter" className="visually-hidden">{t('instructorCourses.statusLabel')}</label>
          <select
            id="cl-status-filter"
            value={status}
            onChange={(event) => updateQuery({ status: event.target.value, page: 1 })}
          >
            <option value="">{t('instructorCourses.allStatuses')}</option>
            {STATUS_VALUES.map((value) => (
              <option key={value} value={value}>{t(`instructorCourses.status.${value}`)}</option>
            ))}
          </select>
        </div>

        <div className="cl-select">
          <label htmlFor="cl-sort-filter" className="visually-hidden">{t('instructorCourses.sortLabel')}</label>
          <select
            id="cl-sort-filter"
            value={sort}
            onChange={(event) => updateQuery({ sort: event.target.value === 'edited' ? '' : event.target.value, page: 1 })}
          >
            {SORT_OPTIONS.map((option) => (
              <option key={option.value} value={option.value}>{t(`instructorCourses.sort.${option.value}`)}</option>
            ))}
          </select>
        </div>

        <div className="cl-view-toggle" role="group" aria-label={t('instructorCourses.viewLabel')}>
          <button
            type="button"
            className={`cl-icon-btn ${view === 'list' ? 'is-active' : ''}`}
            aria-pressed={view === 'list'}
            aria-label={t('instructorCourses.viewList')}
            title={t('instructorCourses.viewList')}
            onClick={() => setView('list')}
          >
            <List size={18} aria-hidden="true" />
          </button>
          <button
            type="button"
            className={`cl-icon-btn ${view === 'grid' ? 'is-active' : ''}`}
            aria-pressed={view === 'grid'}
            aria-label={t('instructorCourses.viewGrid')}
            title={t('instructorCourses.viewGrid')}
            onClick={() => setView('grid')}
          >
            <LayoutGrid size={18} aria-hidden="true" />
          </button>
        </div>
      </div>

      <div className="cl-tabs" role="tablist" aria-label={t('instructorCourses.tabsLabel')}>
        {TAB_KEYS.map((tab) => {
          const active = status === tab.status;
          const count = stats && tab.countKey ? stats[tab.countKey] : undefined;
          return (
            <button
              key={tab.status || 'all'}
              type="button"
              role="tab"
              aria-selected={active}
              className={`cl-tab ${active ? 'is-active' : ''}`}
              onClick={() => updateQuery({ status: tab.status, page: 1 })}
            >
              <span>{t(tab.labelKey)}</span>
              {typeof count === 'number' && (
                <span className="cl-tab-count">{localeNumber.format(count)}</span>
              )}
            </button>
          );
        })}
      </div>

      {error ? (
        error.status === 403 ? (
          <section className="cl-state" role="alert">
            <span className="cl-state-icon" aria-hidden="true"><Lock size={22} /></span>
            <h2>{t('instructorCourses.error.forbiddenTitle')}</h2>
            <p>{t('instructorCourses.error.forbiddenText')}</p>
            <Link className="cl-btn cl-btn-secondary" to="/instructor/dashboard">
              {t('instructorCourses.error.back')}
            </Link>
          </section>
        ) : (
          <section className="cl-state" role="alert">
            <span className="cl-state-icon cl-state-icon-error" aria-hidden="true"><AlertCircle size={22} /></span>
            <h2>{t('instructorCourses.error.title')}</h2>
            <p>{error.message}</p>
            <button type="button" className="cl-btn cl-btn-primary" onClick={reload}>
              <RefreshCw size={16} aria-hidden="true" />
              {t('instructorCourses.error.retry')}
            </button>
          </section>
        )
      ) : loading ? (
        <div role="status" aria-busy="true" aria-label={t('instructorCourses.loading')}>
          {view === 'grid' ? <CourseSkeletonGrid /> : <CourseSkeletonList />}
        </div>
      ) : items && items.length === 0 && hasFilters ? (
        <section className="cl-state">
          <span className="cl-state-icon" aria-hidden="true"><Search size={22} /></span>
          <h2>{t('instructorCourses.noResults.title')}</h2>
          <p>{t('instructorCourses.noResults.description')}</p>
          <button type="button" className="cl-btn cl-btn-secondary" onClick={clearFilters}>
            {t('instructorCourses.noResults.clear')}
          </button>
        </section>
      ) : items && items.length === 0 ? (
        <section className="cl-state cl-state-empty">
          <span className="cl-state-icon" aria-hidden="true"><Plus size={22} /></span>
          <h2>{t('instructorCourses.empty.title')}</h2>
          <p>{t('instructorCourses.empty.description')}</p>
          <ol className="cl-steps" aria-label={t('instructorCourses.empty.stepsLabel')}>
            {(['course', 'sections', 'lessons', 'resources', 'publish'] as const).map((step, index) => (
              <li key={step}>
                <span className="cl-step-number" aria-hidden="true">{index + 1}</span>
                <span>{t(`instructorCourses.empty.steps.${step}`)}</span>
              </li>
            ))}
          </ol>
          <button type="button" className="cl-btn cl-btn-primary" onClick={() => setCreateOpen(true)}>
            <Plus size={18} aria-hidden="true" />
            {t('instructorCourses.empty.action')}
          </button>
        </section>
      ) : items ? (
        <>
          {view === 'grid' ? (
            <ul className="cl-grid">
              {items.map((course) => (
                <CourseGridCard
                  key={course.id}
                  course={course}
                  language={language}
                  t={t}
                  onDuplicate={(value) => { void runDuplicate(value); }}
                  onArchive={(value) => { setConfirmError(null); setConfirm({ action: 'archive', course: value }); }}
                  onDelete={(value) => { setConfirmError(null); setConfirm({ action: 'delete', course: value }); }}
                />
              ))}
            </ul>
          ) : (
            <ul className="cl-list">
              {items.map((course) => (
                <CourseRow
                  key={course.id}
                  course={course}
                  language={language}
                  t={t}
                  onDuplicate={(value) => { void runDuplicate(value); }}
                  onArchive={(value) => { setConfirmError(null); setConfirm({ action: 'archive', course: value }); }}
                  onDelete={(value) => { setConfirmError(null); setConfirm({ action: 'delete', course: value }); }}
                />
              ))}
            </ul>
          )}
          <nav className="cl-pagination" aria-label={t('instructorCourses.pagination.label')}>
            <span className="cl-pagination-range">
              {t('instructorCourses.pagination.range', {
                from: localeNumber.format(rangeFrom),
                to: localeNumber.format(rangeTo),
                total: localeNumber.format(total),
              })}
            </span>
            {totalPages > 1 && (
              <div className="cl-pagination-controls">
                <button
                  type="button"
                  className="cl-btn cl-btn-secondary cl-btn-sm"
                  disabled={page <= 1}
                  onClick={() => updateQuery({ page: page - 1 })}
                  aria-label={t('instructorCourses.pagination.previous')}
                >
                  <ChevronLeft size={16} aria-hidden="true" className="cl-chevron-back" />
                  {t('instructorCourses.pagination.previous')}
                </button>
                <span className="cl-pagination-page">
                  {t('instructorCourses.pagination.page', { page: localeNumber.format(page), pages: localeNumber.format(totalPages) })}
                </span>
                <button
                  type="button"
                  className="cl-btn cl-btn-secondary cl-btn-sm"
                  disabled={page >= totalPages}
                  onClick={() => updateQuery({ page: page + 1 })}
                  aria-label={t('instructorCourses.pagination.next')}
                >
                  {t('instructorCourses.pagination.next')}
                  <ChevronRight size={16} aria-hidden="true" className="cl-chevron-next" />
                </button>
              </div>
            )}
          </nav>
        </>
      ) : null}

      {createOpen && (
        <CreateCourseDrawer
          language={language}
          t={t}
          onClose={() => setCreateOpen(false)}
          onCreated={(course) => {
            setCreateOpen(false);
            navigate(`/instructor/courses/${course.id}`, { state: { created: true } });
          }}
        />
      )}

      {confirm && (
        <div
          className="cl-dialog-overlay"
          onMouseDown={(event) => { if (event.target === event.currentTarget && !confirmBusy) setConfirm(null); }}
        >
          <div
            className="cl-dialog"
            role="dialog"
            aria-modal="true"
            aria-labelledby="cl-confirm-title"
            aria-describedby="cl-confirm-text"
          >
            <h2 id="cl-confirm-title">
              {confirm.action === 'archive'
                ? t('instructorCourses.confirm.archiveTitle', { title: confirm.course.title })
                : t('instructorCourses.confirm.deleteTitle', { title: confirm.course.title })}
            </h2>
            <p id="cl-confirm-text">
              {confirm.action === 'archive'
                ? t('instructorCourses.confirm.archiveText')
                : t('instructorCourses.confirm.deleteText')}
            </p>
            {confirmError && <p className="cl-field-error" role="alert">{confirmError}</p>}
            <div className="cl-dialog-actions">
              <button
                type="button"
                className="cl-btn cl-btn-secondary"
                onClick={() => setConfirm(null)}
                disabled={confirmBusy}
              >
                {t('instructorCourses.confirm.cancel')}
              </button>
              <button
                type="button"
                ref={confirmButtonRef}
                className={`cl-btn ${confirm.action === 'delete' ? 'cl-btn-danger' : 'cl-btn-primary'}`}
                onClick={() => { void handleConfirm(); }}
                disabled={confirmBusy}
              >
                {confirm.action === 'archive'
                  ? (confirmBusy ? t('instructorCourses.confirm.archiving') : t('instructorCourses.confirm.archive'))
                  : (confirmBusy ? t('instructorCourses.confirm.deleting') : t('instructorCourses.confirm.delete'))}
              </button>
            </div>
          </div>
        </div>
      )}

      {toast && (
        <div className={`cl-toast cl-toast-${toast.kind}`} role={toast.kind === 'error' ? 'alert' : 'status'}>
          <span>{toast.message}</span>
          {toast.kind === 'error' && toast.retry && (
            <button type="button" className="cl-toast-action" onClick={() => { const retry = toast.retry; setToast(null); retry?.(); }}>
              {t('instructorCourses.toast.retry')}
            </button>
          )}
          <button type="button" className="cl-toast-close" onClick={() => setToast(null)} aria-label={t('common.close')}>
            <X size={14} aria-hidden="true" />
          </button>
        </div>
      )}
    </div>
  );
}
