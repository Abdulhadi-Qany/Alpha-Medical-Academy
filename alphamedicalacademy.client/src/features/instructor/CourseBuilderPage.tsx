import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { AlertCircle, ArrowLeft, Eye, Lock, Send } from 'lucide-react';
import './CourseLibrary.css';
import './CourseBuilder.css';
import { ApiError } from '../../services/api';
import { useTranslation } from '../../i18n/LanguageContext';
import {
  getCourse,
  getCourseReadiness,
  requestEditAccess,
  submitForReview,
  updateCourse,
  type CourseDetail,
  type UpdateCourseRequest,
} from '../course-management/courseManagementApi';
import { getCurriculumPreview, type CurriculumPreviewDto } from '../course-management/curriculumApi';
import { StatusBadge } from './CourseItemRow';
import { BuilderConfirmDialog } from './BuilderConfirmDialog';
import { CourseDetailsPanel } from './CourseDetailsPanel';
import { CourseSettingsPanel } from './CourseSettingsPanel';
import { CurriculumPanel } from './CurriculumPanel';

const TAB_KEYS = ['details', 'curriculum', 'settings'] as const;
type TabKey = (typeof TAB_KEYS)[number];

type PendingAction = { kind: 'tab'; tab: TabKey } | { kind: 'back' };

function courseErrorDetail(err: unknown): string {
  if (err instanceof ApiError) return err.response?.detail || err.getFirstValidationError() || err.message;
  if (err instanceof Error) return err.message;
  return '';
}

export function CourseBuilderPage() {
  const { courseId } = useParams<{ courseId: string }>();
  const location = useLocation();
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const { t, language } = useTranslation();
  const [created] = useState(() => Boolean((location.state as { created?: boolean } | null)?.created));

  const [course, setCourse] = useState<CourseDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [accessRequestMessage, setAccessRequestMessage] = useState<string | null>(null);
  const [requestingAccess, setRequestingAccess] = useState(false);
  const [showPreview, setShowPreview] = useState(false);
  const [preview, setPreview] = useState<CurriculumPreviewDto | null>(null);
  const [previewLoading, setPreviewLoading] = useState(false);
  const [previewError, setPreviewError] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [reloadToken, setReloadToken] = useState(0);
  const [activeDirty, setActiveDirty] = useState(false);
  const [pendingAction, setPendingAction] = useState<PendingAction | null>(null);

  const tabRefs = useRef<Array<HTMLButtonElement | null>>([]);

  const rawTab = searchParams.get('tab');
  const tab: TabKey = (TAB_KEYS as readonly string[]).includes(rawTab ?? '') ? (rawTab as TabKey) : 'curriculum';

  useEffect(() => {
    if (!courseId) return;
    let active = true;
    setLoading(true);
    setError(null);
    setActiveDirty(false);
    getCourse(courseId)
      .then((data) => {
        if (!active) return;
        setCourse(data);
      })
      .catch((err: unknown) => {
        if (active) setError(courseErrorDetail(err));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => { active = false; };
  }, [courseId, reloadToken]);

  useEffect(() => {
    if (!activeDirty) return;
    const handleBeforeUnload = (event: BeforeUnloadEvent) => {
      event.preventDefault();
      event.returnValue = '';
    };
    window.addEventListener('beforeunload', handleBeforeUnload);
    return () => window.removeEventListener('beforeunload', handleBeforeUnload);
  }, [activeDirty]);

  const handleDirtyChange = useCallback((dirty: boolean) => {
    setActiveDirty(dirty);
  }, []);

  const saveCourse = useCallback(async (payload: UpdateCourseRequest): Promise<CourseDetail> => {
    if (!courseId) throw new Error('Missing course');
    await updateCourse(courseId, payload);
    const fresh = await getCourse(courseId);
    setCourse(fresh);
    return fresh;
  }, [courseId]);

  async function handleSubmitForReview() {
    if (!courseId || !canSubmit) return;
    setSubmitting(true);
    setSubmitError(null);
    try {
      const readiness = await getCourseReadiness(courseId);
      if (!readiness.isReady) {
        setSubmitError(readiness.missingRequirements.join('; '));
        return;
      }
      await submitForReview(courseId, {});
      const fresh = await getCourse(courseId);
      setCourse(fresh);
    } catch (err: unknown) {
      setSubmitError(courseErrorDetail(err));
    } finally {
      setSubmitting(false);
    }
  }

  async function openPreview() {
    if (!courseId) return;
    setShowPreview(true);
    setPreviewLoading(true);
    setPreviewError(null);
    setPreview(null);
    try {
      const data = await getCurriculumPreview(courseId);
      setPreview(data);
    } catch (err: unknown) {
      setPreviewError(courseErrorDetail(err));
    } finally {
      setPreviewLoading(false);
    }
  }

  function applyTab(next: TabKey) {
    setActiveDirty(false);
    setPendingAction(null);
    const nextParams = new URLSearchParams(searchParams);
    nextParams.set('tab', next);
    setSearchParams(nextParams, { replace: true });
  }

  function selectTab(next: TabKey, moveFocus = false) {
    if (next === tab) return;
    if (activeDirty) {
      setPendingAction({ kind: 'tab', tab: next });
      return;
    }
    applyTab(next);
    if (moveFocus) {
      const index = TAB_KEYS.indexOf(next);
      window.requestAnimationFrame(() => tabRefs.current[index]?.focus());
    }
  }

  function handleTabKeyDown(event: React.KeyboardEvent<HTMLButtonElement>, index: number) {
    const rtl = document.documentElement.dir === 'rtl';
    let nextIndex = -1;
    if (event.key === 'ArrowRight') nextIndex = rtl ? (index - 1 + TAB_KEYS.length) % TAB_KEYS.length : (index + 1) % TAB_KEYS.length;
    else if (event.key === 'ArrowLeft') nextIndex = rtl ? (index + 1) % TAB_KEYS.length : (index - 1 + TAB_KEYS.length) % TAB_KEYS.length;
    else if (event.key === 'Home') nextIndex = 0;
    else if (event.key === 'End') nextIndex = TAB_KEYS.length - 1;
    if (nextIndex < 0) return;
    event.preventDefault();
    selectTab(TAB_KEYS[nextIndex], true);
  }

  function confirmDiscard() {
    const action = pendingAction;
    setPendingAction(null);
    if (!action) return;
    if (action.kind === 'tab') applyTab(action.tab);
    else navigate('/instructor/courses');
  }

  const canEdit = Boolean(course && !course.isEditLocked);
  const canSubmit = Boolean(course && (course.status === 'Draft' || course.status === 'Rejected') && !course.isEditLocked);

  async function handleRequestEditAccess() {
    if (!courseId) return;
    setRequestingAccess(true);
    setAccessRequestMessage(null);
    try {
      await requestEditAccess(courseId, 'Instructor requested edit access');
      setAccessRequestMessage(t('instructorCourses.builder.editAccessRequested'));
    } catch (err: unknown) {
      setAccessRequestMessage(courseErrorDetail(err));
    } finally {
      setRequestingAccess(false);
    }
  }

  return (
    <div className="cl-page cb-page">
      <Link
        className="cl-back-link"
        to="/instructor/courses"
        onClick={(event) => {
          if (activeDirty) {
            event.preventDefault();
            setPendingAction({ kind: 'back' });
          }
        }}
      >
        <ArrowLeft size={16} aria-hidden="true" className="cl-chevron-back" />
        {t('instructorCourses.builder.back')}
      </Link>

      {created && (
        <p className="cl-created-banner" role="status">{t('instructorCourses.toast.created')}</p>
      )}

      {loading && (
        <div className="cl-state" role="status" aria-label={t('common.loading')}>
          <span className="cl-skeleton cl-skeleton-line cl-skeleton-title" />
          <span className="cl-skeleton cl-skeleton-line cb-skeleton-wide" />
          <span className="cl-skeleton cl-skeleton-line cb-skeleton-mid" />
        </div>
      )}

      {!loading && error && (
        <section className="cl-state" role="alert">
          <span className="cl-state-icon cl-state-icon-error" aria-hidden="true"><AlertCircle size={22} /></span>
          <h2>{t('instructorCourses.error.title')}</h2>
          <p>{error}</p>
          <button type="button" className="cl-btn cl-btn-primary" onClick={() => setReloadToken((value) => value + 1)}>
            {t('instructorCourses.error.retry')}
          </button>
        </section>
      )}

      {!loading && !error && course && (
        <>
          <header className="cb-header">
            <div className="cl-builder-title cb-title-row">
              <h1 className="cl-page-title">{course.title}</h1>
              <StatusBadge status={course.status} t={t} />
              <div className="cb-header-actions">
                <button type="button" className="cl-btn cl-btn-outline" onClick={() => void openPreview()}>
                  <Eye size={16} aria-hidden="true" />
                  {t('instructorCourses.actions.preview')}
                </button>
                {canSubmit && (
                  <button type="button" className="cl-btn cl-btn-primary" onClick={() => void handleSubmitForReview()} disabled={submitting || activeDirty}>
                    <Send size={16} aria-hidden="true" />
                    {submitting ? t('instructorCourses.builder.saveState.saving') : t('instructorDashboard.courses.submitForReview')}
                  </button>
                )}
              </div>
            </div>
            {submitError && (
              <p className="cl-inline-alert cl-inline-alert-error" role="alert">{submitError}</p>
            )}
            <div className="cb-tabs" role="tablist" aria-label={t('instructorCourses.builder.tabsLabel')}>
              {TAB_KEYS.map((key, index) => (
                <button
                  key={key}
                  ref={(element) => { tabRefs.current[index] = element; }}
                  id={`cb-tab-${key}`}
                  type="button"
                  role="tab"
                  aria-selected={tab === key}
                  aria-controls={`cb-panel-${key}`}
                  tabIndex={tab === key ? 0 : -1}
                  className={`cb-tab${tab === key ? ' is-active' : ''}`}
                  onClick={() => selectTab(key)}
                  onKeyDown={(event) => handleTabKeyDown(event, index)}
                >
                  {t(`instructorCourses.builder.tabs.${key}`)}
                </button>
              ))}
            </div>
          </header>

          {!canEdit && (
            <div className="cb-readonly" role="status">
              <Lock size={18} aria-hidden="true" />
              <div>
                <strong>{t('instructorCourses.builder.readOnlyTitle')}</strong>
                <p>{t('instructorCourses.builder.readOnlyText', { status: t(`instructorCourses.status.${course.status}`) })}</p>
                {accessRequestMessage && <p role="status">{accessRequestMessage}</p>}
                <button type="button" className="cl-btn cl-btn-outline" onClick={() => void handleRequestEditAccess()} disabled={requestingAccess}>
                  {requestingAccess ? t('instructorCourses.builder.saveState.saving') : t('instructorCourses.builder.requestEditAccess')}
                </button>
              </div>
            </div>
          )}

          <div
            id={`cb-panel-${tab}`}
            role="tabpanel"
            aria-labelledby={`cb-tab-${tab}`}
            tabIndex={0}
            className="cb-panel"
          >
            {tab === 'details' && (
              <CourseDetailsPanel
                key={`details:${course.id}`}
                course={course}
                canEdit={Boolean(canEdit)}
                language={language}
                t={t}
                onDirtyChange={handleDirtyChange}
                onSave={saveCourse}
              />
            )}
            {tab === 'curriculum' && (
              <CurriculumPanel
                key={`curriculum:${course.id}`}
                courseId={course.id}
                canEdit={Boolean(canEdit)}
                language={language}
                t={t}
                onDirtyChange={handleDirtyChange}
              />
            )}
            {tab === 'settings' && (
              <CourseSettingsPanel
                key={`settings:${course.id}`}
                course={course}
                canEdit={Boolean(canEdit)}
                t={t}
                onDirtyChange={handleDirtyChange}
                onSave={saveCourse}
              />
            )}
          </div>
        </>
      )}

      {pendingAction && (
        <BuilderConfirmDialog
          title={t('instructorCourses.builder.discard.title')}
          text={t('instructorCourses.builder.discard.text')}
          confirmLabel={t('instructorCourses.builder.discard.confirm')}
          cancelLabel={t('instructorCourses.builder.discard.cancel')}
          onConfirm={confirmDiscard}
          onCancel={() => setPendingAction(null)}
        />
      )}

      {showPreview && (
        <div className="cb-modal-overlay" role="presentation" onClick={() => setShowPreview(false)}>
          <div className="cb-modal" role="dialog" aria-modal="true" aria-label={t('instructorCourses.actions.preview')} onClick={(event) => event.stopPropagation()}>
            <div className="cb-modal-head">
              <h2>{preview?.courseTitle ?? course?.title}</h2>
              <button type="button" className="cl-icon-btn" onClick={() => setShowPreview(false)} aria-label={t('common.close')}>
                ×
              </button>
            </div>
            {previewLoading && <p role="status">{t('common.loading')}</p>}
            {previewError && <p role="alert">{previewError}</p>}
            {preview && (
              <div className="cb-modal-body">
                {preview.courseDescription && <p>{preview.courseDescription}</p>}
                <ol className="cb-preview-sections">
                  {preview.sections.map((section) => (
                    <li key={section.id}>
                      <strong>{section.title || t('instructorCourses.builder.curriculum.untitledSection')}</strong>
                      <ul>
                        {section.lessons.map((lesson) => (
                          <li key={lesson.id}>{lesson.title || t('instructorCourses.builder.curriculum.untitledLesson')}</li>
                        ))}
                      </ul>
                    </li>
                  ))}
                </ol>
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
