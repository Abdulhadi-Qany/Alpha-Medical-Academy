import { useEffect, useId, useMemo, useRef, useState } from 'react';
import { Check, Loader2 } from 'lucide-react';
import { ApiError } from '../../services/api';
import {
  createLesson,
  createSection,
  updateLesson,
  updateSection,
  type LessonDto,
  type SectionDto,
} from '../course-management/curriculumApi';
import {
  deleteResource,
  getLessonResources,
  uploadResource,
  type ResourceDto,
} from '../course-management/contentManagementApi';

type Translate = (key: string, options?: Record<string, unknown>) => string;

export const LESSON_TYPE_VALUES = [
  'VideoLecture',
  'TextLesson',
  'PdfResource',
  'Presentation',
  'AudioLesson',
  'ExternalLink',
  'Quiz',
  'Assignment',
  'PracticalActivity',
] as const;

export type LessonTypeValue = (typeof LESSON_TYPE_VALUES)[number];

type UrlField = 'videoUrl' | 'externalUrl' | 'resourceUrl';

function activeUrlField(type: LessonTypeValue): { field: UrlField; labelKey: string } | null {
  switch (type) {
    case 'VideoLecture': return { field: 'videoUrl', labelKey: 'videoUrl' };
    case 'AudioLesson': return { field: 'resourceUrl', labelKey: 'audioUrl' };
    case 'PdfResource': return { field: 'resourceUrl', labelKey: 'pdfUrl' };
    case 'Presentation': return { field: 'resourceUrl', labelKey: 'presentationUrl' };
    case 'ExternalLink': return { field: 'externalUrl', labelKey: 'externalUrl' };
    default: return null;
  }
}

function apiErrorDetail(err: unknown): string {
  if (err instanceof ApiError) return err.response?.detail || err.getFirstValidationError() || err.message;
  if (err instanceof Error) return err.message;
  return '';
}

function isHttpUrl(value: string): boolean {
  try {
    const url = new URL(value);
    return url.protocol === 'http:' || url.protocol === 'https:';
  } catch {
    return false;
  }
}

/* ------------------------------------------------------------------ */
/* Section editor                                                      */
/* ------------------------------------------------------------------ */

interface SectionForm {
  title: string;
  description: string;
  objectives: string;
  isAvailable: boolean;
}

type SectionField = 'title' | 'description';

function sectionBaseline(section?: SectionDto): SectionForm {
  return {
    title: section?.title ?? '',
    description: section?.description ?? '',
    objectives: (section?.learningObjectives ?? []).join('\n'),
    isAvailable: section?.isAvailable ?? true,
  };
}

interface SectionEditorProps {
  mode: 'create' | 'edit';
  courseId: string;
  section?: SectionDto;
  sectionNumber?: number;
  canEdit: boolean;
  language: string;
  t: Translate;
  onDirtyChange: (dirty: boolean) => void;
  onSavingChange: (saving: boolean) => void;
  onCreated: (section: SectionDto) => void;
  onUpdated: (section: SectionDto) => void;
  onCancel: () => void;
}

export function SectionEditor({
  mode,
  courseId,
  section,
  sectionNumber,
  canEdit,
  language,
  t,
  onDirtyChange,
  onSavingChange,
  onCreated,
  onUpdated,
  onCancel,
}: SectionEditorProps) {
  const uid = useId().replace(/:/g, '');
  const ids = {
    heading: `${uid}-heading`,
    title: `${uid}-title`,
    titleError: `${uid}-title-error`,
    titleCount: `${uid}-title-count`,
    description: `${uid}-description`,
    descriptionError: `${uid}-description-error`,
    descriptionCount: `${uid}-description-count`,
    objectives: `${uid}-objectives`,
    objectivesHint: `${uid}-objectives-hint`,
    available: `${uid}-available`,
  };

  const baseline = useMemo(() => sectionBaseline(mode === 'edit' ? section : undefined), [mode, section]);
  const [form, setForm] = useState<SectionForm>(baseline);
  const [touched, setTouched] = useState<Partial<Record<SectionField, boolean>>>({});
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [justSaved, setJustSaved] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);

  const titleRef = useRef<HTMLInputElement>(null);
  const descriptionRef = useRef<HTMLTextAreaElement>(null);
  const headingRef = useRef<HTMLHeadingElement>(null);
  const errorRef = useRef<HTMLDivElement>(null);
  const savingRef = useRef(false);
  savingRef.current = saving;

  const localeNumber = useMemo(() => new Intl.NumberFormat(language), [language]);
  const dirty = useMemo(() => JSON.stringify(form) !== JSON.stringify(baseline), [form, baseline]);

  useEffect(() => {
    if (mode === 'create') titleRef.current?.focus();
    else headingRef.current?.focus();
  }, [mode]);

  useEffect(() => {
    onDirtyChange(dirty);
  }, [dirty, onDirtyChange]);

  useEffect(() => {
    if (saveError) errorRef.current?.scrollIntoView({ block: 'nearest' });
  }, [saveError]);

  const errors = useMemo(() => {
    const result: Partial<Record<SectionField, string>> = {};
    const title = form.title.trim();
    if (!title) result.title = t('instructorCourses.builder.curriculum.section.validation.titleRequired');
    else if (title.length > 160) result.title = t('instructorCourses.builder.curriculum.section.validation.titleLong');
    if (form.description.length > 2000) result.description = t('instructorCourses.builder.curriculum.section.validation.descriptionLong');
    return result;
  }, [form, t]);

  function showError(field: SectionField): boolean {
    return (touched[field] || submitted) && Boolean(errors[field]);
  }

  function updateField<K extends keyof SectionForm>(field: K, value: SectionForm[K]) {
    setForm((current) => ({ ...current, [field]: value }));
    setJustSaved(false);
    setSaveError(null);
  }

  function discardChanges() {
    setForm(sectionBaseline(section));
    setTouched({});
    setSubmitted(false);
    setJustSaved(false);
    setSaveError(null);
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (savingRef.current || !canEdit) return;
    setSubmitted(true);
    const firstInvalid: SectionField | null = errors.title ? 'title' : errors.description ? 'description' : null;
    if (firstInvalid) {
      (firstInvalid === 'title' ? titleRef : descriptionRef).current?.focus();
      return;
    }
    const payload = {
      title: form.title.trim(),
      description: form.description.trim(),
      learningObjectives: form.objectives.split('\n').map((line) => line.trim()).filter(Boolean),
      isAvailable: form.isAvailable,
    };
    setSaving(true);
    onSavingChange(true);
    setJustSaved(false);
    setSaveError(null);
    try {
      if (mode === 'create') {
        const saved = await createSection({ courseId, ...payload });
        onCreated(saved);
      } else if (section) {
        const saved = await updateSection(section.id, payload);
        setForm(sectionBaseline(saved));
        setTouched({});
        setSubmitted(false);
        setJustSaved(true);
        onUpdated(saved);
      }
    } catch (err) {
      setSaveError(apiErrorDetail(err));
    } finally {
      setSaving(false);
      onSavingChange(false);
    }
  }

  return (
    <section className="cb-editor" aria-labelledby={ids.heading}>
      <header className="cb-editor-head">
        <p className="cb-editor-eyebrow">
          {mode === 'create'
            ? t('instructorCourses.builder.curriculum.section.newLabel')
            : t('instructorCourses.builder.curriculum.section.label', {
              number: localeNumber.format(sectionNumber ?? 1),
            })}
        </p>
        <h2 id={ids.heading} className="cb-editor-title" ref={headingRef} tabIndex={-1}>
          {mode === 'create'
            ? t('instructorCourses.builder.curriculum.section.headingNew')
            : t('instructorCourses.builder.curriculum.section.headingEdit')}
        </h2>
      </header>

      <form className="cb-editor-form" onSubmit={handleSubmit} noValidate>
        {saveError && (
          <div className="cl-inline-alert cl-inline-alert-error" role="alert" ref={errorRef}>
            <span>
              <strong>{t('instructorCourses.builder.saveState.error')}</strong>
              {saveError ? ` ${saveError}` : ''}
            </span>
          </div>
        )}

        <div className="cl-field">
          <label htmlFor={ids.title}>{t('instructorCourses.builder.curriculum.section.title')}</label>
          <input
            id={ids.title}
            name="title"
            type="text"
            ref={titleRef}
            value={form.title}
            maxLength={160}
            placeholder={t('instructorCourses.builder.curriculum.section.titlePlaceholder')}
            onChange={(event) => updateField('title', event.target.value)}
            onBlur={() => setTouched((current) => ({ ...current, title: true }))}
            disabled={!canEdit}
            aria-invalid={showError('title')}
            aria-describedby={`${showError('title') ? `${ids.titleError} ` : ''}${ids.titleCount}`}
            aria-required="true"
            autoComplete="off"
          />
          <div className="cl-field-meta">
            {showError('title')
              ? <span className="cl-field-error" id={ids.titleError} role="alert">{errors.title}</span>
              : <span />}
            <span id={ids.titleCount} className={`cl-char-count ${form.title.length >= 144 ? 'is-near' : ''}`}>
              {t('instructorCourses.builder.curriculum.charCount', {
                count: localeNumber.format(form.title.length),
                max: localeNumber.format(160),
              })}
            </span>
          </div>
        </div>

        <div className="cl-field">
          <label htmlFor={ids.description}>{t('instructorCourses.builder.curriculum.section.description')}</label>
          <textarea
            id={ids.description}
            name="description"
            rows={3}
            ref={descriptionRef}
            value={form.description}
            maxLength={2000}
            placeholder={t('instructorCourses.builder.curriculum.section.descriptionPlaceholder')}
            onChange={(event) => updateField('description', event.target.value)}
            onBlur={() => setTouched((current) => ({ ...current, description: true }))}
            disabled={!canEdit}
            aria-invalid={showError('description')}
            aria-describedby={`${showError('description') ? `${ids.descriptionError} ` : ''}${ids.descriptionCount}`}
          />
          <div className="cl-field-meta">
            {showError('description')
              ? <span className="cl-field-error" id={ids.descriptionError} role="alert">{errors.description}</span>
              : <span />}
            <span id={ids.descriptionCount} className={`cl-char-count ${form.description.length >= 1800 ? 'is-near' : ''}`}>
              {t('instructorCourses.builder.curriculum.charCount', {
                count: localeNumber.format(form.description.length),
                max: localeNumber.format(2000),
              })}
            </span>
          </div>
        </div>

        <div className="cl-field">
          <label htmlFor={ids.objectives}>{t('instructorCourses.builder.curriculum.section.objectives')}</label>
          <textarea
            id={ids.objectives}
            name="objectives"
            rows={3}
            value={form.objectives}
            placeholder={t('instructorCourses.builder.curriculum.section.objectivesHint')}
            onChange={(event) => updateField('objectives', event.target.value)}
            disabled={!canEdit}
            aria-describedby={ids.objectivesHint}
          />
          <span className="cb-field-hint" id={ids.objectivesHint}>
            {t('instructorCourses.builder.curriculum.section.objectivesHint')}
          </span>
        </div>

        <label className="cb-check" htmlFor={ids.available}>
          <input
            id={ids.available}
            name="isAvailable"
            type="checkbox"
            checked={form.isAvailable}
            onChange={(event) => updateField('isAvailable', event.target.checked)}
            disabled={!canEdit}
          />
          <span>{t('instructorCourses.builder.curriculum.section.available')}</span>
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
              {mode === 'create' ? (
                <button type="button" className="cl-btn cl-btn-secondary" onClick={onCancel} disabled={saving}>
                  {t('instructorCourses.builder.curriculum.cancel')}
                </button>
              ) : (
                <button type="button" className="cl-btn cl-btn-secondary" onClick={discardChanges} disabled={!dirty || saving}>
                  {t('instructorCourses.builder.curriculum.discardChanges')}
                </button>
              )}
              <button type="submit" className="cl-btn cl-btn-primary" disabled={!dirty || saving} aria-busy={saving || undefined}>
                {saving && <Loader2 size={16} className="cl-spin" aria-hidden="true" />}
                {saving
                  ? t('instructorCourses.builder.saveState.saving')
                  : mode === 'create'
                    ? t('instructorCourses.builder.curriculum.section.create')
                    : t('instructorCourses.builder.curriculum.section.save')}
              </button>
            </div>
          </footer>
        )}
      </form>
    </section>
  );
}

/* ------------------------------------------------------------------ */
/* Lesson editor                                                       */
/* ------------------------------------------------------------------ */

interface LessonForm {
  sectionId: string;
  title: string;
  lessonType: LessonTypeValue;
  description: string;
  content: string;
  durationMinutes: string;
  videoUrl: string;
  externalUrl: string;
  resourceUrl: string;
  isFreePreview: boolean;
  isRequired: boolean;
}

type LessonField = 'title' | 'description' | 'durationMinutes' | 'url' | 'sectionId';

function lessonBaseline(lesson?: LessonDto, defaultSectionId = ''): LessonForm {
  const type = lesson && (LESSON_TYPE_VALUES as readonly string[]).includes(lesson.lessonType)
    ? (lesson.lessonType as LessonTypeValue)
    : 'TextLesson';
  return {
    sectionId: lesson ? '' : defaultSectionId,
    title: lesson?.title ?? '',
    lessonType: type,
    description: lesson?.description ?? '',
    content: lesson?.content ?? '',
    durationMinutes: String(lesson?.durationMinutes ?? 0),
    videoUrl: lesson?.videoUrl ?? '',
    externalUrl: lesson?.externalUrl ?? '',
    resourceUrl: lesson?.resourceUrl ?? '',
    isFreePreview: lesson?.isFreePreview ?? false,
    isRequired: lesson?.isRequired ?? true,
  };
}

interface LessonEditorProps {
  mode: 'create' | 'edit';
  lesson?: LessonDto;
  defaultSectionId?: string;
  sections: SectionDto[];
  sectionNumber?: number;
  lessonNumber?: number;
  canEdit: boolean;
  language: string;
  t: Translate;
  onDirtyChange: (dirty: boolean) => void;
  onSavingChange: (saving: boolean) => void;
  onCreated: (lesson: LessonDto, sectionId: string) => void;
  onUpdated: (lesson: LessonDto) => void;
  onCancel: () => void;
}

export function LessonEditor({
  mode,
  lesson,
  defaultSectionId = '',
  sections,
  sectionNumber,
  lessonNumber,
  canEdit,
  language,
  t,
  onDirtyChange,
  onSavingChange,
  onCreated,
  onUpdated,
  onCancel,
}: LessonEditorProps) {
  const uid = useId().replace(/:/g, '');
  const ids = {
    heading: `${uid}-heading`,
    section: `${uid}-section`,
    sectionError: `${uid}-section-error`,
    title: `${uid}-title`,
    titleError: `${uid}-title-error`,
    titleCount: `${uid}-title-count`,
    type: `${uid}-type`,
    description: `${uid}-description`,
    descriptionError: `${uid}-description-error`,
    descriptionCount: `${uid}-description-count`,
    content: `${uid}-content`,
    duration: `${uid}-duration`,
    durationError: `${uid}-duration-error`,
    url: `${uid}-url`,
    urlError: `${uid}-url-error`,
    freePreview: `${uid}-free`,
    required: `${uid}-required`,
  };

  const baseline = useMemo(
    () => lessonBaseline(mode === 'edit' ? lesson : undefined, defaultSectionId),
    [mode, lesson, defaultSectionId],
  );
  const [form, setForm] = useState<LessonForm>(baseline);
  const [touched, setTouched] = useState<Partial<Record<LessonField, boolean>>>({});
  const [submitted, setSubmitted] = useState(false);
  const [saving, setSaving] = useState(false);
  const [justSaved, setJustSaved] = useState(false);
  const [saveError, setSaveError] = useState<string | null>(null);

  const sectionRef = useRef<HTMLSelectElement>(null);
  const titleRef = useRef<HTMLInputElement>(null);
  const durationRef = useRef<HTMLInputElement>(null);
  const urlRef = useRef<HTMLInputElement>(null);
  const headingRef = useRef<HTMLHeadingElement>(null);
  const errorRef = useRef<HTMLDivElement>(null);
  const savingRef = useRef(false);
  savingRef.current = saving;

  const localeNumber = useMemo(() => new Intl.NumberFormat(language), [language]);
  const dirty = useMemo(() => JSON.stringify(form) !== JSON.stringify(baseline), [form, baseline]);
  const urlConfig = activeUrlField(form.lessonType);

  const [resources, setResources] = useState<ResourceDto[]>([]);
  const [resourcesLoading, setResourcesLoading] = useState(false);
  const [resourceFile, setResourceFile] = useState<File | null>(null);
  const [resourceTitle, setResourceTitle] = useState('');
  const [resourceUploading, setResourceUploading] = useState(false);
  const [resourceError, setResourceError] = useState<string | null>(null);
  const [resourceMessage, setResourceMessage] = useState<string | null>(null);

  useEffect(() => {
    if (mode !== 'edit' || !lesson?.id) return;
    let active = true;
    setResourcesLoading(true);
    getLessonResources(lesson.id)
      .then((data) => { if (active) setResources(data); })
      .catch(() => { if (active) setResources([]); })
      .finally(() => { if (active) setResourcesLoading(false); });
    return () => { active = false; };
  }, [mode, lesson?.id]);

  async function handleUploadResource() {
    if (!lesson?.id || !resourceFile) return;
    setResourceUploading(true);
    setResourceError(null);
    setResourceMessage(null);
    try {
      await uploadResource(lesson.id, {
        file: resourceFile,
        title: resourceTitle.trim() || resourceFile.name,
        resourceType: 'Document',
        accessLevel: 'EnrolledStudents',
        isDownloadable: true,
        isPreviewable: true,
      });
      setResourceFile(null);
      setResourceTitle('');
      const data = await getLessonResources(lesson.id);
      setResources(data);
      setResourceMessage(t('instructorCourses.builder.curriculum.lesson.resourceUploaded'));
    } catch (err: unknown) {
      setResourceError(apiErrorDetail(err));
    } finally {
      setResourceUploading(false);
    }
  }

  async function handleDeleteResource(resourceId: string) {
    setResourceUploading(true);
    setResourceError(null);
    try {
      await deleteResource(resourceId);
      setResources((previous) => previous.filter((item) => item.id !== resourceId));
    } catch (err: unknown) {
      setResourceError(apiErrorDetail(err));
    } finally {
      setResourceUploading(false);
    }
  }

  useEffect(() => {
    if (mode === 'create') titleRef.current?.focus();
    else headingRef.current?.focus();
  }, [mode]);

  useEffect(() => {
    onDirtyChange(dirty);
  }, [dirty, onDirtyChange]);

  useEffect(() => {
    if (saveError) errorRef.current?.scrollIntoView({ block: 'nearest' });
  }, [saveError]);

  const errors = useMemo(() => {
    const result: Partial<Record<LessonField, string>> = {};
    if (mode === 'create' && !form.sectionId) {
      result.sectionId = t('instructorCourses.builder.curriculum.lesson.validation.sectionRequired');
    }
    const title = form.title.trim();
    if (!title) result.title = t('instructorCourses.builder.curriculum.lesson.validation.titleRequired');
    else if (title.length > 180) result.title = t('instructorCourses.builder.curriculum.lesson.validation.titleLong');
    if (form.description.length > 2000) {
      result.description = t('instructorCourses.builder.curriculum.lesson.validation.descriptionLong');
    }
    const duration = form.durationMinutes.trim();
    if (!/^\d+$/.test(duration) || Number(duration) > 1000000) {
      result.durationMinutes = t('instructorCourses.builder.curriculum.lesson.validation.durationInvalid');
    }
    if (urlConfig) {
      const value = form[urlConfig.field].trim();
      if (value && !isHttpUrl(value)) {
        result.url = t('instructorCourses.builder.curriculum.lesson.validation.urlInvalid');
      }
    }
    return result;
  }, [form, mode, t, urlConfig]);

  function showError(field: LessonField): boolean {
    return (touched[field] || submitted) && Boolean(errors[field]);
  }

  function updateField<K extends keyof LessonForm>(field: K, value: LessonForm[K]) {
    setForm((current) => ({ ...current, [field]: value }));
    setJustSaved(false);
    setSaveError(null);
  }

  function updateType(value: LessonTypeValue) {
    setForm((current) => ({ ...current, lessonType: value }));
    setTouched((current) => ({ ...current, url: false }));
    setJustSaved(false);
    setSaveError(null);
  }

  function discardChanges() {
    setForm(lessonBaseline(lesson, defaultSectionId));
    setTouched({});
    setSubmitted(false);
    setJustSaved(false);
    setSaveError(null);
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (savingRef.current || !canEdit) return;
    setSubmitted(true);
    const firstInvalid: LessonField | null = mode === 'create' && errors.sectionId
      ? 'sectionId'
      : errors.title
        ? 'title'
        : errors.durationMinutes
          ? 'durationMinutes'
          : errors.url
            ? 'url'
            : errors.description
              ? 'description'
              : null;
    if (firstInvalid) {
      if (firstInvalid === 'sectionId') sectionRef.current?.focus();
      else if (firstInvalid === 'title') titleRef.current?.focus();
      else if (firstInvalid === 'durationMinutes') durationRef.current?.focus();
      else if (firstInvalid === 'url') urlRef.current?.focus();
      return;
    }
    const urlValue = urlConfig ? form[urlConfig.field].trim() : '';
    const payload = {
      title: form.title.trim(),
      description: form.description.trim(),
      content: form.content.trim(),
      lessonType: form.lessonType,
      videoUrl: urlConfig?.field === 'videoUrl' ? urlValue : '',
      externalUrl: urlConfig?.field === 'externalUrl' ? urlValue : '',
      resourceUrl: urlConfig?.field === 'resourceUrl' ? urlValue : '',
      isFreePreview: form.isFreePreview,
      isRequired: form.isRequired,
      durationMinutes: Number(form.durationMinutes.trim()),
    };
    setSaving(true);
    onSavingChange(true);
    setJustSaved(false);
    setSaveError(null);
    try {
      if (mode === 'create') {
        const saved = await createLesson({ sectionId: form.sectionId, ...payload });
        onCreated(saved, form.sectionId);
      } else if (lesson) {
        const saved = await updateLesson(lesson.id, payload);
        setForm(lessonBaseline(saved, ''));
        setTouched({});
        setSubmitted(false);
        setJustSaved(true);
        onUpdated(saved);
      }
    } catch (err) {
      setSaveError(apiErrorDetail(err));
    } finally {
      setSaving(false);
      onSavingChange(false);
    }
  }

  return (
    <section className="cb-editor" aria-labelledby={ids.heading}>
      <header className="cb-editor-head">
        <p className="cb-editor-eyebrow">
          {mode === 'create'
            ? t('instructorCourses.builder.curriculum.lesson.newLabel')
            : t('instructorCourses.builder.curriculum.lesson.label', {
              number: `${localeNumber.format(sectionNumber ?? 1)}.${localeNumber.format(lessonNumber ?? 1)}`,
            })}
        </p>
        <h2 id={ids.heading} className="cb-editor-title" ref={headingRef} tabIndex={-1}>
          {mode === 'create'
            ? t('instructorCourses.builder.curriculum.lesson.headingNew')
            : t('instructorCourses.builder.curriculum.lesson.headingEdit')}
        </h2>
      </header>

      <form className="cb-editor-form" onSubmit={handleSubmit} noValidate>
        {saveError && (
          <div className="cl-inline-alert cl-inline-alert-error" role="alert" ref={errorRef}>
            <span>
              <strong>{t('instructorCourses.builder.saveState.error')}</strong>
              {saveError ? ` ${saveError}` : ''}
            </span>
          </div>
        )}

        {mode === 'create' && (
          <div className="cl-field">
            <label htmlFor={ids.section}>{t('instructorCourses.builder.curriculum.lesson.section')}</label>
            <select
              id={ids.section}
              name="sectionId"
              ref={sectionRef}
              value={form.sectionId}
              onChange={(event) => updateField('sectionId', event.target.value)}
              onBlur={() => setTouched((current) => ({ ...current, sectionId: true }))}
              disabled={!canEdit}
              aria-invalid={showError('sectionId')}
              aria-describedby={showError('sectionId') ? ids.sectionError : undefined}
              aria-required="true"
            >
              <option value="">{t('instructorCourses.builder.curriculum.lesson.section')}</option>
              {sections.map((item, index) => (
                <option key={item.id} value={item.id}>
                  {`${localeNumber.format(index + 1)}. ${item.title.trim() || t('instructorCourses.builder.curriculum.untitledSection')}`}
                </option>
              ))}
            </select>
            {showError('sectionId') && (
              <span className="cl-field-error" id={ids.sectionError} role="alert">{errors.sectionId}</span>
            )}
          </div>
        )}

        <div className="cl-field">
          <label htmlFor={ids.title}>{t('instructorCourses.builder.curriculum.lesson.title')}</label>
          <input
            id={ids.title}
            name="title"
            type="text"
            ref={titleRef}
            value={form.title}
            maxLength={180}
            placeholder={t('instructorCourses.builder.curriculum.lesson.titlePlaceholder')}
            onChange={(event) => updateField('title', event.target.value)}
            onBlur={() => setTouched((current) => ({ ...current, title: true }))}
            disabled={!canEdit}
            aria-invalid={showError('title')}
            aria-describedby={`${showError('title') ? `${ids.titleError} ` : ''}${ids.titleCount}`}
            aria-required="true"
            autoComplete="off"
          />
          <div className="cl-field-meta">
            {showError('title')
              ? <span className="cl-field-error" id={ids.titleError} role="alert">{errors.title}</span>
              : <span />}
            <span id={ids.titleCount} className={`cl-char-count ${form.title.length >= 162 ? 'is-near' : ''}`}>
              {t('instructorCourses.builder.curriculum.charCount', {
                count: localeNumber.format(form.title.length),
                max: localeNumber.format(180),
              })}
            </span>
          </div>
        </div>

        <div className="cl-field-row">
          <div className="cl-field">
            <label htmlFor={ids.type}>{t('instructorCourses.builder.curriculum.lesson.type')}</label>
            <select
              id={ids.type}
              name="lessonType"
              value={form.lessonType}
              onChange={(event) => updateType(event.target.value as LessonTypeValue)}
              disabled={!canEdit}
            >
              {LESSON_TYPE_VALUES.map((value) => (
                <option key={value} value={value}>
                  {t(`instructorCourses.builder.curriculum.lesson.types.${value}`)}
                </option>
              ))}
            </select>
          </div>

          <div className="cl-field">
            <label htmlFor={ids.duration}>{t('instructorCourses.builder.curriculum.lesson.duration')}</label>
            <input
              id={ids.duration}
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
              aria-describedby={showError('durationMinutes') ? ids.durationError : undefined}
              autoComplete="off"
            />
            {showError('durationMinutes') && (
              <span className="cl-field-error" id={ids.durationError} role="alert">{errors.durationMinutes}</span>
            )}
          </div>
        </div>

        <div className="cl-field">
          <label htmlFor={ids.description}>{t('instructorCourses.builder.curriculum.lesson.description')}</label>
          <textarea
            id={ids.description}
            name="description"
            rows={2}
            value={form.description}
            maxLength={2000}
            placeholder={t('instructorCourses.builder.curriculum.lesson.descriptionPlaceholder')}
            onChange={(event) => updateField('description', event.target.value)}
            onBlur={() => setTouched((current) => ({ ...current, description: true }))}
            disabled={!canEdit}
            aria-invalid={showError('description')}
            aria-describedby={`${showError('description') ? `${ids.descriptionError} ` : ''}${ids.descriptionCount}`}
          />
          <div className="cl-field-meta">
            {showError('description')
              ? <span className="cl-field-error" id={ids.descriptionError} role="alert">{errors.description}</span>
              : <span />}
            <span id={ids.descriptionCount} className={`cl-char-count ${form.description.length >= 1800 ? 'is-near' : ''}`}>
              {t('instructorCourses.builder.curriculum.charCount', {
                count: localeNumber.format(form.description.length),
                max: localeNumber.format(2000),
              })}
            </span>
          </div>
        </div>

        <div className="cl-field">
          <label htmlFor={ids.content}>{t('instructorCourses.builder.curriculum.lesson.content')}</label>
          <textarea
            id={ids.content}
            name="content"
            rows={8}
            value={form.content}
            placeholder={t('instructorCourses.builder.curriculum.lesson.contentPlaceholder')}
            onChange={(event) => updateField('content', event.target.value)}
            disabled={!canEdit}
          />
        </div>

        {urlConfig && (
          <div className="cl-field">
            <label htmlFor={ids.url}>{t(`instructorCourses.builder.curriculum.lesson.${urlConfig.labelKey}`)}</label>
            <input
              id={ids.url}
              name={urlConfig.field}
              type="url"
              inputMode="url"
              ref={urlRef}
              value={form[urlConfig.field]}
              placeholder={t('instructorCourses.builder.curriculum.lesson.urlPlaceholder')}
              onChange={(event) => updateField(urlConfig.field, event.target.value)}
              onBlur={() => setTouched((current) => ({ ...current, url: true }))}
              disabled={!canEdit}
              aria-invalid={showError('url')}
              aria-describedby={showError('url') ? ids.urlError : undefined}
              autoComplete="off"
            />
            {showError('url') && (
              <span className="cl-field-error" id={ids.urlError} role="alert">{errors.url}</span>
            )}
          </div>
        )}

        <div className="cb-check-row">
          <label className="cb-check" htmlFor={ids.freePreview}>
            <input
              id={ids.freePreview}
              name="isFreePreview"
              type="checkbox"
              checked={form.isFreePreview}
              onChange={(event) => updateField('isFreePreview', event.target.checked)}
              disabled={!canEdit}
            />
            <span>{t('instructorCourses.builder.curriculum.lesson.freePreview')}</span>
          </label>
          <label className="cb-check" htmlFor={ids.required}>
            <input
              id={ids.required}
              name="isRequired"
              type="checkbox"
              checked={form.isRequired}
              onChange={(event) => updateField('isRequired', event.target.checked)}
              disabled={!canEdit}
            />
            <span>{t('instructorCourses.builder.curriculum.lesson.required')}</span>
          </label>
        </div>

        {mode === 'edit' && lesson?.id && (
          <section className="cb-resources">
            <h3>{t('instructor.resources')}</h3>
            {resourcesLoading && <p>{t('common.loading')}</p>}
            {resourceError && <p role="alert">{resourceError}</p>}
            {resourceMessage && <p role="status">{resourceMessage}</p>}
            {!resourcesLoading && resources.length === 0 && (
              <p>{t('instructorCourses.builder.curriculum.lesson.resourcesEmpty')}</p>
            )}
            <ul className="cb-resource-list">
              {resources.map((resource) => (
                <li key={resource.id} className="cb-resource-row">
                  <span>{resource.title}</span>
                  <button type="button" className="cl-btn cl-btn-secondary" onClick={() => void handleDeleteResource(resource.id)} disabled={resourceUploading}>
                    {t('instructorCourses.builder.curriculum.lesson.deleteResource')}
                  </button>
                </li>
              ))}
            </ul>
            <div className="cb-resource-upload">
              <input type="file" onChange={(event) => setResourceFile(event.target.files?.[0] ?? null)} disabled={resourceUploading || !canEdit} />
              <input type="text" value={resourceTitle} onChange={(event) => setResourceTitle(event.target.value)} placeholder={t('instructorCourses.builder.curriculum.lesson.resourceTitle')} disabled={resourceUploading || !canEdit} />
              <button type="button" className="cl-btn cl-btn-primary" onClick={() => void handleUploadResource()} disabled={!resourceFile || resourceUploading || !canEdit}>
                {resourceUploading ? t('instructorCourses.builder.saveState.saving') : t('instructor.uploadResource')}
              </button>
            </div>
          </section>
        )}
        {mode === 'create' && (
          <p className="cb-resource-hint">{t('instructorCourses.builder.curriculum.lesson.saveFirstForResources')}</p>
        )}

        {canEdit && (
          <footer className="cb-editor-actions">
            {justSaved && (
              <span className="cb-saved" role="status">
                <Check size={16} aria-hidden="true" />
                {t('instructorCourses.builder.saveState.saved')}
              </span>
            )}
            <div className="cb-action-buttons">
              {mode === 'create' ? (
                <button type="button" className="cl-btn cl-btn-secondary" onClick={onCancel} disabled={saving}>
                  {t('instructorCourses.builder.curriculum.cancel')}
                </button>
              ) : (
                <button type="button" className="cl-btn cl-btn-secondary" onClick={discardChanges} disabled={!dirty || saving}>
                  {t('instructorCourses.builder.curriculum.discardChanges')}
                </button>
              )}
              <button type="submit" className="cl-btn cl-btn-primary" disabled={!dirty || saving} aria-busy={saving || undefined}>
                {saving && <Loader2 size={16} className="cl-spin" aria-hidden="true" />}
                {saving
                  ? t('instructorCourses.builder.saveState.saving')
                  : mode === 'create'
                    ? t('instructorCourses.builder.curriculum.lesson.create')
                    : t('instructorCourses.builder.curriculum.lesson.save')}
              </button>
            </div>
          </footer>
        )}
      </form>
    </section>
  );
}
