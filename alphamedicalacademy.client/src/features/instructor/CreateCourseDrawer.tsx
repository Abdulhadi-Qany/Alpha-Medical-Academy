import { useEffect, useMemo, useRef, useState } from 'react';
import { Loader2, X } from 'lucide-react';
import { ApiError } from '../../services/api';
import {
  createCourseDraft,
  getLibraryCategories,
  getLibraryDepartments,
  type LibraryCategory,
  type LibraryDepartment,
} from './courseLibraryApi';

type Translate = (key: string, options?: Record<string, unknown>) => string;

interface CreateCourseDrawerProps {
  language: string;
  t: Translate;
  onClose: () => void;
  onCreated: (course: { id: string; slug: string; title: string }) => void;
}

interface FormState {
  title: string;
  shortDescription: string;
  difficulty: 'Beginner' | 'Intermediate' | 'Advanced';
  departmentId: string;
  categoryId: string;
}

type FieldName = 'title' | 'shortDescription' | 'departmentId' | 'categoryId';

const TITLE_MAX = 180;
const DESCRIPTION_MAX = 500;
const INITIAL_FORM: FormState = {
  title: '',
  shortDescription: '',
  difficulty: 'Beginner',
  departmentId: '',
  categoryId: '',
};

function localizedName(item: { name: string; nameFa?: string | null; namePs?: string | null }, language: string): string {
  if (language === 'fa' && item.nameFa) return item.nameFa;
  if (language === 'ps' && item.namePs) return item.namePs;
  return item.name;
}

export function CreateCourseDrawer({ language, t, onClose, onCreated }: CreateCourseDrawerProps) {
  const [form, setForm] = useState<FormState>(INITIAL_FORM);
  const [touched, setTouched] = useState<Partial<Record<FieldName, boolean>>>({});
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);
  const [confirmDiscard, setConfirmDiscard] = useState(false);

  const [departments, setDepartments] = useState<LibraryDepartment[]>([]);
  const [categories, setCategories] = useState<LibraryCategory[]>([]);
  const [optionsLoading, setOptionsLoading] = useState(true);
  const [optionsError, setOptionsError] = useState(false);
  const [optionsReload, setOptionsReload] = useState(0);

  const panelRef = useRef<HTMLDivElement>(null);
  const titleInputRef = useRef<HTMLInputElement>(null);
  const cancelButtonRef = useRef<HTMLButtonElement>(null);
  const keepEditingRef = useRef<HTMLButtonElement>(null);
  const saveErrorRef = useRef<HTMLDivElement>(null);
  const savingRef = useRef(false);
  const dirtyRef = useRef(false);
  const confirmRef = useRef(false);
  const wasConfirmingRef = useRef(false);
  const localeNumber = useMemo(() => new Intl.NumberFormat(language), [language]);

  const errors = useMemo(() => {
    const result: Partial<Record<FieldName, string>> = {};
    const title = form.title.trim();
    if (!title) result.title = t('instructorCourses.create.validation.titleRequired');
    else if (title.length > TITLE_MAX) result.title = t('instructorCourses.create.validation.titleLong');
    if (form.shortDescription.length > DESCRIPTION_MAX) {
      result.shortDescription = t('instructorCourses.create.validation.shortDescriptionLong');
    }
    if (!form.departmentId) result.departmentId = t('instructorCourses.create.validation.departmentRequired');
    if (!form.categoryId) result.categoryId = t('instructorCourses.create.validation.categoryRequired');
    return result;
  }, [form, t]);

  const dirty = JSON.stringify(form) !== JSON.stringify(INITIAL_FORM);
  savingRef.current = saving;
  dirtyRef.current = dirty;
  confirmRef.current = confirmDiscard;

  useEffect(() => {
    let active = true;
    setOptionsLoading(true);
    setOptionsError(false);
    Promise.all([getLibraryDepartments(), getLibraryCategories()])
      .then(([departmentList, categoryList]) => {
        if (!active) return;
        setDepartments(departmentList);
        setCategories(categoryList);
      })
      .catch(() => {
        if (active) setOptionsError(true);
      })
      .finally(() => {
        if (active) setOptionsLoading(false);
      });
    return () => { active = false; };
  }, [optionsReload]);

  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    titleInputRef.current?.focus();
    return () => {
      document.body.style.overflow = previousOverflow;
      previous?.focus?.();
    };
  }, []);

  useEffect(() => {
    if (confirmDiscard) {
      wasConfirmingRef.current = true;
      keepEditingRef.current?.focus();
    } else if (wasConfirmingRef.current) {
      wasConfirmingRef.current = false;
      cancelButtonRef.current?.focus();
    }
  }, [confirmDiscard]);

  useEffect(() => {
    if (saveError) saveErrorRef.current?.scrollIntoView({ block: 'nearest' });
  }, [saveError]);

  function requestClose() {
    if (savingRef.current) return;
    if (!dirtyRef.current) {
      onClose();
      return;
    }
    if (confirmRef.current) {
      setConfirmDiscard(false);
      return;
    }
    setConfirmDiscard(true);
  }

  useEffect(() => {
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        requestClose();
      }
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => document.removeEventListener('keydown', handleKeyDown);
  });

  function handlePanelKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    if (event.key !== 'Tab') return;
    const panel = panelRef.current;
    if (!panel) return;
    const focusable = Array.from(panel.querySelectorAll<HTMLElement>(
      'button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), a[href]',
    )).filter((element) => element.offsetParent !== null);
    if (focusable.length === 0) return;
    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault();
      first.focus();
    }
  }

  function updateField<K extends keyof FormState>(field: K, value: FormState[K]) {
    setForm((current) => ({ ...current, [field]: value }));
    setSaveError(null);
  }

  function markTouched(field: FieldName) {
    setTouched((current) => ({ ...current, [field]: true }));
  }

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    if (savingRef.current) return;
    setSubmitted(true);
    if (Object.keys(errors).length > 0) {
      const firstField: FieldName | undefined = (['title', 'shortDescription', 'departmentId', 'categoryId'] as FieldName[])
        .find((field) => errors[field]);
      if (firstField === 'title') titleInputRef.current?.focus();
      else panelRef.current?.querySelector<HTMLElement>(`[name="${firstField}"]`)?.focus();
      return;
    }
    savingRef.current = true;
    setSaving(true);
    setSaveError(null);
    try {
      const created = await createCourseDraft({
        title: form.title.trim(),
        shortDescription: form.shortDescription.trim(),
        difficulty: form.difficulty,
        departmentId: form.departmentId,
        categoryId: form.categoryId,
        language: language === 'fa' || language === 'ps' ? language : 'en',
      });
      onCreated({ id: created.id, slug: created.slug, title: created.title || form.title.trim() });
    } catch (error) {
      const message = error instanceof ApiError || error instanceof Error
        ? error.message
        : t('instructorCourses.toast.failed');
      setSaveError(message);
    } finally {
      savingRef.current = false;
      setSaving(false);
    }
  }

  const showError = (field: FieldName) => Boolean((touched[field] || submitted) && errors[field]);

  return (
    <div className="cl-drawer-overlay" onMouseDown={(event) => { if (event.target === event.currentTarget) requestClose(); }}>
      <div
        className="cl-drawer"
        role="dialog"
        aria-modal="true"
        aria-labelledby="cl-create-title"
        aria-describedby="cl-create-description"
        ref={panelRef}
        onKeyDown={handlePanelKeyDown}
      >
        <div className="cl-drawer-header">
          <div>
            <h2 id="cl-create-title">{t('instructorCourses.create.title')}</h2>
            <p id="cl-create-description">{t('instructorCourses.create.description')}</p>
          </div>
          <button type="button" className="cl-icon-btn" onClick={requestClose} disabled={saving} aria-label={t('instructorCourses.create.close')}>
            <X size={18} aria-hidden="true" />
          </button>
        </div>

        <form className="cl-drawer-form" onSubmit={handleSubmit} noValidate aria-busy={saving}>
          <div className="cl-drawer-body">
            <div className="cl-field">
              <label htmlFor="cl-course-title">{t('instructorCourses.create.fields.title')}</label>
              <input
                id="cl-course-title"
                name="title"
                ref={titleInputRef}
                type="text"
                value={form.title}
                maxLength={TITLE_MAX}
                placeholder={t('instructorCourses.create.fields.titlePlaceholder')}
                onChange={(event) => updateField('title', event.target.value)}
                onBlur={() => markTouched('title')}
                aria-invalid={showError('title')}
                aria-describedby={showError('title') ? 'cl-course-title-error' : 'cl-course-title-count'}
                aria-required="true"
                autoComplete="off"
                required
              />
              <div className="cl-field-meta">
                {showError('title')
                  ? <span className="cl-field-error" id="cl-course-title-error" role="alert">{errors.title}</span>
                  : <span />}
                <span id="cl-course-title-count" className={`cl-char-count ${form.title.length >= TITLE_MAX * 0.9 ? 'is-near' : ''}`}>
                  {t('instructorCourses.create.limits.title', {
                    count: localeNumber.format(form.title.length),
                    max: localeNumber.format(TITLE_MAX),
                  })}
                </span>
              </div>
            </div>

            <div className="cl-field">
              <label htmlFor="cl-course-description">{t('instructorCourses.create.fields.shortDescription')}</label>
              <textarea
                id="cl-course-description"
                name="shortDescription"
                rows={3}
                value={form.shortDescription}
                maxLength={DESCRIPTION_MAX}
                placeholder={t('instructorCourses.create.fields.shortDescriptionPlaceholder')}
                onChange={(event) => updateField('shortDescription', event.target.value)}
                onBlur={() => markTouched('shortDescription')}
                aria-invalid={showError('shortDescription')}
                aria-describedby={showError('shortDescription') ? 'cl-course-description-error' : 'cl-course-description-count'}
              />
              <div className="cl-field-meta">
                {showError('shortDescription')
                  ? <span className="cl-field-error" id="cl-course-description-error" role="alert">{errors.shortDescription}</span>
                  : <span />}
                <span id="cl-course-description-count" className={`cl-char-count ${form.shortDescription.length >= DESCRIPTION_MAX * 0.9 ? 'is-near' : ''}`}>
                  {t('instructorCourses.create.limits.shortDescription', {
                    count: localeNumber.format(form.shortDescription.length),
                    max: localeNumber.format(DESCRIPTION_MAX),
                  })}
                </span>
              </div>
            </div>

            {optionsError && (
              <div className="cl-inline-alert" role="alert">
                <span>{t('instructorCourses.create.optionsError')}</span>
                <button type="button" className="cl-btn cl-btn-secondary cl-btn-sm" onClick={() => setOptionsReload((value) => value + 1)}>
                  {t('instructorCourses.create.optionsRetry')}
                </button>
              </div>
            )}

            <div className="cl-field-row">
              <div className="cl-field">
                <label htmlFor="cl-course-department">{t('instructorCourses.create.fields.department')}</label>
                <select
                  id="cl-course-department"
                  name="departmentId"
                  value={form.departmentId}
                  onChange={(event) => updateField('departmentId', event.target.value)}
                  onBlur={() => markTouched('departmentId')}
                  disabled={optionsLoading || optionsError}
                  aria-required="true"
                  aria-invalid={showError('departmentId')}
                  aria-describedby={showError('departmentId') ? 'cl-course-department-error' : undefined}
                >
                  <option value="">
                    {optionsLoading
                      ? t('common.loading')
                      : t('instructorCourses.create.fields.departmentPlaceholder')}
                  </option>
                  {departments.map((department) => (
                    <option key={department.id} value={department.id}>
                      {localizedName(department, language)}
                    </option>
                  ))}
                </select>
                {showError('departmentId') && (
                  <span className="cl-field-error" id="cl-course-department-error" role="alert">{errors.departmentId}</span>
                )}
              </div>

              <div className="cl-field">
                <label htmlFor="cl-course-category">{t('instructorCourses.create.fields.category')}</label>
                <select
                  id="cl-course-category"
                  name="categoryId"
                  value={form.categoryId}
                  onChange={(event) => updateField('categoryId', event.target.value)}
                  onBlur={() => markTouched('categoryId')}
                  disabled={optionsLoading || optionsError}
                  aria-required="true"
                  aria-invalid={showError('categoryId')}
                  aria-describedby={showError('categoryId') ? 'cl-course-category-error' : undefined}
                >
                  <option value="">
                    {optionsLoading
                      ? t('common.loading')
                      : t('instructorCourses.create.fields.categoryPlaceholder')}
                  </option>
                  {categories.map((category) => (
                    <option key={category.id} value={category.id}>
                      {localizedName(category, language)}
                    </option>
                  ))}
                </select>
                {showError('categoryId') && (
                  <span className="cl-field-error" id="cl-course-category-error" role="alert">{errors.categoryId}</span>
                )}
              </div>
            </div>

            <div className="cl-field cl-field-narrow">
              <label htmlFor="cl-course-difficulty">{t('instructorCourses.create.fields.difficulty')}</label>
              <select
                id="cl-course-difficulty"
                name="difficulty"
                value={form.difficulty}
                onChange={(event) => updateField('difficulty', event.target.value as FormState['difficulty'])}
              >
                {(['Beginner', 'Intermediate', 'Advanced'] as const).map((level) => (
                  <option key={level} value={level}>
                    {t(`instructorCourses.create.difficulty.${level}`)}
                  </option>
                ))}
              </select>
            </div>

            {saveError && (
              <div className="cl-inline-alert cl-inline-alert-error" role="alert" ref={saveErrorRef}>
                <span>{saveError}</span>
              </div>
            )}
          </div>

          <div className="cl-drawer-footer">
            {confirmDiscard ? (
              <div className="cl-discard" role="alertdialog" aria-labelledby="cl-discard-title" aria-describedby="cl-discard-text">
                <div>
                  <strong id="cl-discard-title">{t('instructorCourses.create.discardTitle')}</strong>
                  <p id="cl-discard-text">{t('instructorCourses.create.discardText')}</p>
                </div>
                <div className="cl-discard-actions">
                  <button
                    type="button"
                    className="cl-btn cl-btn-secondary cl-btn-sm"
                    ref={keepEditingRef}
                    onClick={() => setConfirmDiscard(false)}
                  >
                    {t('instructorCourses.create.discardCancel')}
                  </button>
                  <button type="button" className="cl-btn cl-btn-danger cl-btn-sm" onClick={onClose}>
                    {t('instructorCourses.create.discardConfirm')}
                  </button>
                </div>
              </div>
            ) : (
              <>
                <button type="button" className="cl-btn cl-btn-secondary" ref={cancelButtonRef} onClick={requestClose} disabled={saving}>
                  {t('common.cancel')}
                </button>
                <button
                  type="submit"
                  className="cl-btn cl-btn-primary"
                  disabled={saving || optionsLoading || optionsError}
                  aria-busy={saving}
                >
                  {saving && <Loader2 size={16} className="cl-spin" aria-hidden="true" />}
                  {t('instructorCourses.create.submit')}
                </button>
              </>
            )}
          </div>
        </form>
      </div>
    </div>
  );
}
