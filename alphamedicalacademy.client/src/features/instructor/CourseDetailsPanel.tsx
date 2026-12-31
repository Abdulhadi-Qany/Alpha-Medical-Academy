import { useEffect, useMemo, useRef, useState } from 'react';
import { Check, Loader2 } from 'lucide-react';
import { ApiError } from '../../services/api';
import type { CourseDetail, UpdateCourseRequest } from '../course-management/courseManagementApi';
import {
  getLibraryCategories,
  getLibraryDepartments,
  type LibraryCategory,
  type LibraryDepartment,
} from './courseLibraryApi';

type Translate = (key: string, options?: Record<string, unknown>) => string;

interface CourseDetailsPanelProps {
  course: CourseDetail;
  canEdit: boolean;
  language: string;
  t: Translate;
  onDirtyChange: (dirty: boolean) => void;
  onSave: (payload: UpdateCourseRequest) => Promise<CourseDetail>;
}

interface DetailsForm {
  title: string;
  shortDescription: string;
  fullDescription: string;
  departmentId: string;
  categoryId: string;
  difficulty: 'Beginner' | 'Intermediate' | 'Advanced';
  language: string;
  objectives: string[];
}

type FieldName = keyof DetailsForm;

const TITLE_MAX = 180;
const SHORT_MAX = 500;
const FULL_MAX = 10000;
const DIFFICULTIES: DetailsForm['difficulty'][] = ['Beginner', 'Intermediate', 'Advanced'];
const LANGUAGES = ['en', 'fa', 'ps'];
const FIELD_ORDER: FieldName[] = ['title', 'shortDescription', 'fullDescription', 'departmentId', 'categoryId'];

function formFromCourse(course: CourseDetail): DetailsForm {
  const difficulty = DIFFICULTIES.includes(course.difficulty as DetailsForm['difficulty'])
    ? (course.difficulty as DetailsForm['difficulty'])
    : 'Beginner';
  return {
    title: course.title ?? '',
    shortDescription: course.shortDescription ?? '',
    fullDescription: course.fullDescription ?? '',
    departmentId: course.departmentId ?? '',
    categoryId: course.categoryId ?? '',
    difficulty,
    language: course.language || 'en',
    objectives: course.learningObjectives?.map((objective) => objective.description ?? '') ?? [],
  };
}

function localizedName(item: { name: string; nameFa?: string | null; namePs?: string | null }, language: string): string {
  if (language === 'fa' && item.nameFa) return item.nameFa;
  if (language === 'ps' && item.namePs) return item.namePs;
  return item.name;
}

function errorDetail(err: unknown): string {
  if (err instanceof ApiError) return err.response?.detail || err.getFirstValidationError() || err.message;
  if (err instanceof Error) return err.message;
  return '';
}

export function CourseDetailsPanel({ course, canEdit, language, t, onDirtyChange, onSave }: CourseDetailsPanelProps) {
  const baseline = useMemo(() => formFromCourse(course), [course]);
  const [form, setForm] = useState<DetailsForm>(baseline);
  const [touched, setTouched] = useState<Partial<Record<FieldName, boolean>>>({});
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [justSaved, setJustSaved] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);

  const [departments, setDepartments] = useState<LibraryDepartment[]>([]);
  const [categories, setCategories] = useState<LibraryCategory[]>([]);
  const [optionsLoading, setOptionsLoading] = useState(true);
  const [optionsError, setOptionsError] = useState(false);
  const [optionsReload, setOptionsReload] = useState(0);

  const inputRefs = useRef<Partial<Record<FieldName, HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement | null>>>({});
  const errorRef = useRef<HTMLDivElement>(null);
  const savingRef = useRef(false);
  savingRef.current = saving;

  const localeNumber = useMemo(() => new Intl.NumberFormat(language), [language]);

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

  const departmentOptions = useMemo(() => {
    const list: { id: string; name: string; nameFa?: string | null; namePs?: string | null }[] = [...departments];
    if (form.departmentId && !list.some((item) => item.id === form.departmentId)) {
      list.unshift({ id: form.departmentId, name: course.departmentName || form.departmentId });
    }
    return list;
  }, [departments, form.departmentId, course.departmentName]);

  const categoryOptions = useMemo(() => {
    const list: { id: string; name: string; nameFa?: string | null; namePs?: string | null }[] = [...categories];
    if (form.categoryId && !list.some((item) => item.id === form.categoryId)) {
      list.unshift({ id: form.categoryId, name: course.categoryName || form.categoryId });
    }
    return list;
  }, [categories, form.categoryId, course.categoryName]);

  const dirty = useMemo(() => JSON.stringify(form) !== JSON.stringify(baseline), [form, baseline]);

  useEffect(() => {
    onDirtyChange(dirty);
  }, [dirty, onDirtyChange]);

  useEffect(() => {
    if (saveError) errorRef.current?.scrollIntoView({ block: 'nearest' });
  }, [saveError]);

  const errors = useMemo(() => {
    const result: Partial<Record<FieldName, string>> = {};
    const title = form.title.trim();
    if (!title) result.title = t('instructorCourses.builder.details.validation.titleRequired');
    else if (title.length > TITLE_MAX) result.title = t('instructorCourses.builder.details.validation.titleLong');
    if (form.shortDescription.length > SHORT_MAX) result.shortDescription = t('instructorCourses.builder.details.validation.shortDescriptionLong');
    if (form.fullDescription.length > FULL_MAX) result.fullDescription = t('instructorCourses.builder.details.validation.fullDescriptionLong');
    if (!form.departmentId) result.departmentId = t('instructorCourses.builder.details.validation.departmentRequired');
    if (!form.categoryId) result.categoryId = t('instructorCourses.builder.details.validation.categoryRequired');
    return result;
  }, [form, t]);

  function showError(field: FieldName): boolean {
    return (touched[field] || submitted) && Boolean(errors[field]);
  }

  function updateField<K extends FieldName>(field: K, value: DetailsForm[K]) {
    setForm((current) => ({ ...current, [field]: value }));
    setJustSaved(false);
    setSaveError(null);
  }

  function addObjective() {
    setForm((current) => ({ ...current, objectives: [...current.objectives, ''] }));
    setJustSaved(false);
    setSaveError(null);
  }

  function removeObjective(index: number) {
    setForm((current) => ({ ...current, objectives: current.objectives.filter((_, i) => i !== index) }));
    setJustSaved(false);
    setSaveError(null);
  }

  function updateObjective(index: number, value: string) {
    setForm((current) => {
      const next = [...current.objectives];
      next[index] = value;
      return { ...current, objectives: next };
    });
    setJustSaved(false);
    setSaveError(null);
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (savingRef.current || !canEdit) return;
    setSubmitted(true);
    const firstInvalid = FIELD_ORDER.find((field) => Boolean(errors[field]));
    if (firstInvalid) {
      inputRefs.current[firstInvalid]?.focus();
      return;
    }
    const payload: UpdateCourseRequest = {
      title: form.title.trim(),
      shortDescription: form.shortDescription.trim(),
      fullDescription: form.fullDescription.trim(),
      departmentId: form.departmentId,
      categoryId: form.categoryId,
      difficulty: form.difficulty,
      language: form.language,
      learningObjectives: form.objectives.map((objective) => objective.trim()).filter(Boolean),
    };
    setSaving(true);
    setJustSaved(false);
    setSaveError(null);
    try {
      const fresh = await onSave(payload);
      setForm(formFromCourse(fresh));
      setTouched({});
      setSubmitted(false);
      setJustSaved(true);
    } catch (err) {
      setSaveError(errorDetail(err));
    } finally {
      setSaving(false);
    }
  }

  const metaId = (field: string, kind: 'count' | 'error') => `cb-detail-${field}-${kind}`;

  return (
    <section className="cb-card" aria-labelledby="cb-details-heading">
      <header className="cb-card-head">
        <h2 id="cb-details-heading" className="cb-card-title">{t('instructorCourses.builder.details.title')}</h2>
        <p className="cb-card-desc">{t('instructorCourses.builder.details.description')}</p>
      </header>

      <form className="cb-form" onSubmit={handleSubmit} noValidate>
        {saveError && (
          <div className="cl-inline-alert cl-inline-alert-error" role="alert" ref={errorRef}>
            <span>
              <strong>{t('instructorCourses.builder.saveState.error')}</strong>
              {saveError ? ` ${saveError}` : ''}
            </span>
          </div>
        )}

        <div className="cl-field">
          <label htmlFor="cb-detail-title">{t('instructorCourses.builder.details.fields.title')}</label>
          <input
            id="cb-detail-title"
            name="title"
            type="text"
            ref={(element) => { inputRefs.current.title = element; }}
            value={form.title}
            maxLength={TITLE_MAX}
            placeholder={t('instructorCourses.builder.details.placeholders.title')}
            onChange={(event) => updateField('title', event.target.value)}
            onBlur={() => setTouched((current) => ({ ...current, title: true }))}
            disabled={!canEdit}
            aria-invalid={showError('title')}
            aria-describedby={`${showError('title') ? `${metaId('title', 'error')} ` : ''}${metaId('title', 'count')}`}
            aria-required="true"
            autoComplete="off"
          />
          <div className="cl-field-meta">
            {showError('title')
              ? <span className="cl-field-error" id={metaId('title', 'error')} role="alert">{errors.title}</span>
              : <span />}
            <span id={metaId('title', 'count')} className={`cl-char-count ${form.title.length >= TITLE_MAX * 0.9 ? 'is-near' : ''}`}>
              {t('instructorCourses.builder.details.limits.title', {
                count: localeNumber.format(form.title.length),
                max: localeNumber.format(TITLE_MAX),
              })}
            </span>
          </div>
        </div>

        <div className="cl-field">
          <label htmlFor="cb-detail-short">{t('instructorCourses.builder.details.fields.shortDescription')}</label>
          <textarea
            id="cb-detail-short"
            name="shortDescription"
            rows={3}
            ref={(element) => { inputRefs.current.shortDescription = element; }}
            value={form.shortDescription}
            maxLength={SHORT_MAX}
            placeholder={t('instructorCourses.builder.details.placeholders.shortDescription')}
            onChange={(event) => updateField('shortDescription', event.target.value)}
            onBlur={() => setTouched((current) => ({ ...current, shortDescription: true }))}
            disabled={!canEdit}
            aria-invalid={showError('shortDescription')}
            aria-describedby={`${showError('shortDescription') ? `${metaId('shortDescription', 'error')} ` : ''}${metaId('shortDescription', 'count')}`}
          />
          <div className="cl-field-meta">
            {showError('shortDescription')
              ? <span className="cl-field-error" id={metaId('shortDescription', 'error')} role="alert">{errors.shortDescription}</span>
              : <span />}
            <span id={metaId('shortDescription', 'count')} className={`cl-char-count ${form.shortDescription.length >= SHORT_MAX * 0.9 ? 'is-near' : ''}`}>
              {t('instructorCourses.builder.details.limits.shortDescription', {
                count: localeNumber.format(form.shortDescription.length),
                max: localeNumber.format(SHORT_MAX),
              })}
            </span>
          </div>
        </div>

        <div className="cl-field">
          <label htmlFor="cb-detail-full">{t('instructorCourses.builder.details.fields.fullDescription')}</label>
          <textarea
            id="cb-detail-full"
            name="fullDescription"
            rows={7}
            ref={(element) => { inputRefs.current.fullDescription = element; }}
            value={form.fullDescription}
            maxLength={FULL_MAX}
            placeholder={t('instructorCourses.builder.details.placeholders.fullDescription')}
            onChange={(event) => updateField('fullDescription', event.target.value)}
            onBlur={() => setTouched((current) => ({ ...current, fullDescription: true }))}
            disabled={!canEdit}
            aria-invalid={showError('fullDescription')}
            aria-describedby={`${showError('fullDescription') ? `${metaId('fullDescription', 'error')} ` : ''}${metaId('fullDescription', 'count')}`}
          />
          <div className="cl-field-meta">
            {showError('fullDescription')
              ? <span className="cl-field-error" id={metaId('fullDescription', 'error')} role="alert">{errors.fullDescription}</span>
              : <span />}
            <span id={metaId('fullDescription', 'count')} className={`cl-char-count ${form.fullDescription.length >= FULL_MAX * 0.9 ? 'is-near' : ''}`}>
              {t('instructorCourses.builder.details.limits.fullDescription', {
                count: localeNumber.format(form.fullDescription.length),
                max: localeNumber.format(FULL_MAX),
              })}
            </span>
          </div>
        </div>

        {optionsError && (
          <div className="cl-inline-alert" role="alert">
            <span>{t('instructorCourses.builder.details.optionsError')}</span>
            <button type="button" className="cl-btn cl-btn-secondary cl-btn-sm" onClick={() => setOptionsReload((value) => value + 1)}>
              {t('instructorCourses.builder.details.optionsRetry')}
            </button>
          </div>
        )}

        <div className="cl-field-row">
          <div className="cl-field">
            <label htmlFor="cb-detail-department">{t('instructorCourses.builder.details.fields.department')}</label>
            <select
              id="cb-detail-department"
              name="departmentId"
              ref={(element) => { inputRefs.current.departmentId = element; }}
              value={form.departmentId}
              onChange={(event) => updateField('departmentId', event.target.value)}
              onBlur={() => setTouched((current) => ({ ...current, departmentId: true }))}
              disabled={!canEdit || optionsLoading || optionsError}
              aria-invalid={showError('departmentId')}
              aria-describedby={showError('departmentId') ? metaId('departmentId', 'error') : undefined}
              aria-required="true"
            >
              <option value="">{optionsLoading ? t('common.loading') : t('instructorCourses.builder.details.placeholders.department')}</option>
              {departmentOptions.map((department) => (
                <option key={department.id} value={department.id}>
                  {localizedName(department, language)}
                </option>
              ))}
            </select>
            {showError('departmentId') && (
              <span className="cl-field-error" id={metaId('departmentId', 'error')} role="alert">{errors.departmentId}</span>
            )}
          </div>

          <div className="cl-field">
            <label htmlFor="cb-detail-category">{t('instructorCourses.builder.details.fields.category')}</label>
            <select
              id="cb-detail-category"
              name="categoryId"
              ref={(element) => { inputRefs.current.categoryId = element; }}
              value={form.categoryId}
              onChange={(event) => updateField('categoryId', event.target.value)}
              onBlur={() => setTouched((current) => ({ ...current, categoryId: true }))}
              disabled={!canEdit || optionsLoading || optionsError}
              aria-invalid={showError('categoryId')}
              aria-describedby={showError('categoryId') ? metaId('categoryId', 'error') : undefined}
              aria-required="true"
            >
              <option value="">{optionsLoading ? t('common.loading') : t('instructorCourses.builder.details.placeholders.category')}</option>
              {categoryOptions.map((category) => (
                <option key={category.id} value={category.id}>
                  {localizedName(category, language)}
                </option>
              ))}
            </select>
            {showError('categoryId') && (
              <span className="cl-field-error" id={metaId('categoryId', 'error')} role="alert">{errors.categoryId}</span>
            )}
          </div>
        </div>

        <div className="cl-field-row">
          <div className="cl-field">
            <label htmlFor="cb-detail-difficulty">{t('instructorCourses.builder.details.fields.difficulty')}</label>
            <select
              id="cb-detail-difficulty"
              name="difficulty"
              value={form.difficulty}
              onChange={(event) => updateField('difficulty', event.target.value as DetailsForm['difficulty'])}
              disabled={!canEdit}
            >
              {DIFFICULTIES.map((level) => (
                <option key={level} value={level}>
                  {t(`instructorCourses.builder.details.difficulty.${level}`)}
                </option>
              ))}
            </select>
          </div>

          <div className="cl-field">
            <label htmlFor="cb-detail-language">{t('instructorCourses.builder.details.fields.language')}</label>
            <select
              id="cb-detail-language"
              name="language"
              value={form.language}
              onChange={(event) => updateField('language', event.target.value)}
              disabled={!canEdit}
            >
              {LANGUAGES.map((code) => (
                <option key={code} value={code}>
                  {t(`instructorCourses.builder.details.languages.${code}`)}
                </option>
              ))}
            </select>
          </div>
        </div>

        <section className="cb-objectives" aria-labelledby="cb-objectives-heading">
          <header className="cb-card-head">
            <h3 id="cb-objectives-heading" className="cb-card-title">{t('instructorCourses.builder.details.learningOutcomes.title')}</h3>
            <p className="cb-card-desc">{t('instructorCourses.builder.details.learningOutcomes.description')}</p>
          </header>
          <div className="objective-list">
            {form.objectives.map((objective, index) => (
              <div key={index} className="objective-item cb-objective-item">
                <input
                  type="text"
                  value={objective}
                  placeholder={t('instructorCourses.builder.details.learningOutcomes.placeholder')}
                  disabled={!canEdit}
                  onChange={(event) => updateObjective(index, event.target.value)}
                  aria-label={t('instructorCourses.builder.details.learningOutcomes.title')}
                />
                {canEdit && (
                  <button type="button" className="text-link text-link-danger" onClick={() => removeObjective(index)}>
                    {t('instructorCourses.builder.details.learningOutcomes.remove')}
                  </button>
                )}
              </div>
            ))}
            {canEdit && (
              <button type="button" className="cl-btn cl-btn-outline cl-btn-sm" onClick={addObjective}>
                {t('instructorCourses.builder.details.learningOutcomes.add')}
              </button>
            )}
          </div>
        </section>

        {canEdit && (
          <footer className="cb-editor-actions">
            {justSaved && (
              <span className="cb-saved" role="status">
                <Check size={16} aria-hidden="true" />
                {t('instructorCourses.builder.saveState.saved')}
              </span>
            )}
            <div className="cb-action-buttons">
              <button
                type="submit"
                className="cl-btn cl-btn-primary"
                disabled={!dirty || saving || optionsLoading || optionsError}
                aria-busy={saving || undefined}
              >
                {saving && <Loader2 size={16} className="cl-spin" aria-hidden="true" />}
                {saving
                  ? t('instructorCourses.builder.saveState.saving')
                  : t('instructorCourses.builder.details.save')}
              </button>
            </div>
          </footer>
        )}
      </form>
    </section>
  );
}
