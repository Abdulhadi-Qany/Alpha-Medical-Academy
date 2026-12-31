import { useEffect, useMemo, useRef, useState } from 'react';
import { Check, Loader2 } from 'lucide-react';
import { ApiError } from '../../services/api';
import type { CourseDetail, UpdateCourseRequest } from '../course-management/courseManagementApi';

type Translate = (key: string, options?: Record<string, unknown>) => string;

interface CourseSettingsPanelProps {
  course: CourseDetail;
  canEdit: boolean;
  t: Translate;
  onDirtyChange: (dirty: boolean) => void;
  onSave: (payload: UpdateCourseRequest) => Promise<CourseDetail>;
}

interface SettingsForm {
  durationMinutes: string;
  price: string;
  visibility: string;
  ownership: string;
  certificateAvailable: boolean;
}

type FieldName = 'durationMinutes' | 'price';

const VISIBILITIES = ['Public', 'Private', 'Unlisted'];
const OWNERSHIPS = ['Individual', 'Institutional', 'Collaborative'];
const FIELD_ORDER: FieldName[] = ['durationMinutes', 'price'];

function decimalText(value: number | null | undefined): string {
  if (value == null) return '';
  const numeric = Number(value);
  if (!Number.isFinite(numeric)) return '';
  return String(numeric);
}

function formFromCourse(course: CourseDetail): SettingsForm {
  return {
    durationMinutes: decimalText(course.durationMinutes ?? 0),
    price: decimalText(course.price ?? 0),
    visibility: VISIBILITIES.includes(course.visibility) ? course.visibility : 'Public',
    ownership: OWNERSHIPS.includes(course.ownership) ? course.ownership : 'Individual',
    certificateAvailable: Boolean(course.certificateAvailable),
  };
}

function errorDetail(err: unknown): string {
  if (err instanceof ApiError) return err.response?.detail || err.getFirstValidationError() || err.message;
  if (err instanceof Error) return err.message;
  return '';
}

export function CourseSettingsPanel({ course, canEdit, t, onDirtyChange, onSave }: CourseSettingsPanelProps) {
  const baseline = useMemo(() => formFromCourse(course), [course]);
  const [form, setForm] = useState<SettingsForm>(baseline);
  const [touched, setTouched] = useState<Partial<Record<FieldName, boolean>>>({});
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [justSaved, setJustSaved] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);

  const durationRef = useRef<HTMLInputElement>(null);
  const priceRef = useRef<HTMLInputElement>(null);
  const errorRef = useRef<HTMLDivElement>(null);
  const savingRef = useRef(false);
  savingRef.current = saving;

  const dirty = useMemo(() => JSON.stringify(form) !== JSON.stringify(baseline), [form, baseline]);

  useEffect(() => {
    onDirtyChange(dirty);
  }, [dirty, onDirtyChange]);

  useEffect(() => {
    if (saveError) errorRef.current?.scrollIntoView({ block: 'nearest' });
  }, [saveError]);

  const errors = useMemo(() => {
    const result: Partial<Record<FieldName, string>> = {};
    const duration = form.durationMinutes.trim();
    if (!/^\d+$/.test(duration) || Number(duration) > 1000000) {
      result.durationMinutes = t('instructorCourses.builder.settings.validation.durationInvalid');
    }
    const price = form.price.trim();
    if (!/^\d+(\.\d{1,2})?$/.test(price)) {
      result.price = t('instructorCourses.builder.settings.validation.priceInvalid');
    }
    return result;
  }, [form, t]);

  function showError(field: FieldName): boolean {
    return (touched[field] || submitted) && Boolean(errors[field]);
  }

  function updateField<K extends keyof SettingsForm>(field: K, value: SettingsForm[K]) {
    setForm((current) => ({ ...current, [field]: value }));
    setJustSaved(false);
    setSaveError(null);
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (savingRef.current || !canEdit) return;
    setSubmitted(true);
    const firstInvalid = FIELD_ORDER.find((field) => Boolean(errors[field]));
    if (firstInvalid) {
      (firstInvalid === 'durationMinutes' ? durationRef : priceRef).current?.focus();
      return;
    }
    const payload: UpdateCourseRequest = {
      durationMinutes: Number(form.durationMinutes.trim()),
      price: Number(form.price.trim()),
      visibility: form.visibility,
      ownership: form.ownership,
      certificateAvailable: form.certificateAvailable,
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

  return (
    <section className="cb-card" aria-labelledby="cb-settings-heading">
      <header className="cb-card-head">
        <h2 id="cb-settings-heading" className="cb-card-title">{t('instructorCourses.builder.settings.title')}</h2>
        <p className="cb-card-desc">{t('instructorCourses.builder.settings.description')}</p>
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

        <div className="cl-field-row">
          <div className="cl-field">
            <label htmlFor="cb-setting-duration">{t('instructorCourses.builder.settings.fields.durationMinutes')}</label>
            <input
              id="cb-setting-duration"
              name="durationMinutes"
              type="text"
              inputMode="numeric"
              ref={durationRef}
              value={form.durationMinutes}
              placeholder="0"
              onChange={(event) => updateField('durationMinutes', event.target.value)}
              onBlur={() => setTouched((current) => ({ ...current, durationMinutes: true }))}
              disabled={!canEdit}
              aria-invalid={showError('durationMinutes')}
              aria-describedby={showError('durationMinutes') ? 'cb-setting-duration-error' : 'cb-setting-duration-hint'}
              autoComplete="off"
            />
            {showError('durationMinutes')
              ? <span className="cl-field-error" id="cb-setting-duration-error" role="alert">{errors.durationMinutes}</span>
              : <span className="cb-field-hint" id="cb-setting-duration-hint">{t('instructorCourses.builder.settings.hints.durationMinutes')}</span>}
          </div>

          <div className="cl-field">
            <label htmlFor="cb-setting-price">{t('instructorCourses.builder.settings.fields.price')}</label>
            <input
              id="cb-setting-price"
              name="price"
              type="text"
              inputMode="decimal"
              ref={priceRef}
              value={form.price}
              placeholder="0"
              onChange={(event) => updateField('price', event.target.value)}
              onBlur={() => setTouched((current) => ({ ...current, price: true }))}
              disabled={!canEdit}
              aria-invalid={showError('price')}
              aria-describedby={showError('price') ? 'cb-setting-price-error' : 'cb-setting-price-hint'}
              autoComplete="off"
            />
            {showError('price')
              ? <span className="cl-field-error" id="cb-setting-price-error" role="alert">{errors.price}</span>
              : <span className="cb-field-hint" id="cb-setting-price-hint">{t('instructorCourses.builder.settings.hints.price')}</span>}
          </div>
        </div>

        <div className="cl-field-row">
          <div className="cl-field">
            <label htmlFor="cb-setting-visibility">{t('instructorCourses.builder.settings.fields.visibility')}</label>
            <select
              id="cb-setting-visibility"
              name="visibility"
              value={form.visibility}
              onChange={(event) => updateField('visibility', event.target.value)}
              disabled={!canEdit}
            >
              {VISIBILITIES.map((value) => (
                <option key={value} value={value}>
                  {t(`instructorCourses.builder.settings.visibility.${value}`)}
                </option>
              ))}
            </select>
          </div>

          <div className="cl-field">
            <label htmlFor="cb-setting-ownership">{t('instructorCourses.builder.settings.fields.ownership')}</label>
            <select
              id="cb-setting-ownership"
              name="ownership"
              value={form.ownership}
              onChange={(event) => updateField('ownership', event.target.value)}
              disabled={!canEdit}
            >
              {OWNERSHIPS.map((value) => (
                <option key={value} value={value}>
                  {t(`instructorCourses.builder.settings.ownership.${value}`)}
                </option>
              ))}
            </select>
          </div>
        </div>

        <label className="cb-check" htmlFor="cb-setting-certificate">
          <input
            id="cb-setting-certificate"
            name="certificateAvailable"
            type="checkbox"
            checked={form.certificateAvailable}
            onChange={(event) => updateField('certificateAvailable', event.target.checked)}
            disabled={!canEdit}
          />
          <span>{t('instructorCourses.builder.settings.fields.certificateAvailable')}</span>
        </label>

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
                disabled={!dirty || saving}
                aria-busy={saving || undefined}
              >
                {saving && <Loader2 size={16} className="cl-spin" aria-hidden="true" />}
                {saving
                  ? t('instructorCourses.builder.saveState.saving')
                  : t('instructorCourses.builder.settings.save')}
              </button>
            </div>
          </footer>
        )}
      </form>
    </section>
  );
}
