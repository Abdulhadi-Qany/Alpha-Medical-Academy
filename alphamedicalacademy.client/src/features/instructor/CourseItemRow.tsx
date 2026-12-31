import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Archive, BookOpen, Copy, ExternalLink, MoreHorizontal, Pencil, Trash2,
} from 'lucide-react';
import type { CourseLibraryItem } from './courseLibraryApi';

type Translate = (key: string, options?: Record<string, unknown>) => string;

interface DraftStep {
  key: 'details' | 'section' | 'lesson' | 'content';
  done: boolean;
}

export function getDraftSteps(course: CourseLibraryItem): DraftStep[] {
  return [
    { key: 'details', done: course.shortDescription.trim().length > 0 },
    { key: 'section', done: course.sectionCount > 0 },
    { key: 'lesson', done: course.lessonCount > 0 },
    { key: 'content', done: course.lessonCount > 0 && course.contentReadinessPercent >= 100 },
  ];
}

export function StatusBadge({ status, t }: { status: string; t: Translate }) {
  const label = t(`instructorCourses.status.${status}`);
  return <span className={`cl-status cl-status-${status.toLowerCase()}`}>{label}</span>;
}

function DraftChecklist({ course, t }: { course: CourseLibraryItem; t: Translate }) {
  const steps = getDraftSteps(course);
  const done = steps.filter((step) => step.done).length;
  const nextStep = steps.find((step) => !step.done);
  const percent = Math.round((done / steps.length) * 100);
  return (
    <div className="cl-draft">
      <div className="cl-draft-info">
        <span className="cl-draft-count">{t('instructorCourses.draft.progress', { done, total: steps.length })}</span>
        <span className="cl-draft-next">
          {nextStep
            ? t('instructorCourses.draft.next', { step: t(`instructorCourses.draft.steps.${nextStep.key}`) })
            : t('instructorCourses.draft.ready')}
        </span>
        <span
          className="cl-draft-track"
          role="progressbar"
          aria-label={t('instructorCourses.draft.progress', { done, total: steps.length })}
          aria-valuemin={0}
          aria-valuemax={steps.length}
          aria-valuenow={done}
        >
          <span className="cl-draft-fill" style={{ width: `${percent}%` }} />
        </span>
      </div>
      <Link className="cl-btn cl-btn-primary cl-btn-sm" to={`/instructor/courses/${course.id}`}>
        {t('instructorCourses.draft.continue')}
      </Link>
    </div>
  );
}

function formatRelativeTime(value: string, language: string): string {
  const then = new Date(value).getTime();
  if (Number.isNaN(then)) return value;
  const diffSeconds = Math.round((then - Date.now()) / 1000);
  const formatter = new Intl.RelativeTimeFormat(language, { numeric: 'auto' });
  const abs = Math.abs(diffSeconds);
  if (abs < 60) return formatter.format(0, 'minute');
  if (abs < 3600) return formatter.format(Math.round(diffSeconds / 60), 'minute');
  if (abs < 86400) return formatter.format(Math.round(diffSeconds / 3600), 'hour');
  if (abs < 86400 * 30) return formatter.format(Math.round(diffSeconds / 86400), 'day');
  return formatter.format(Math.round(diffSeconds / (86400 * 30)), 'month');
}

function CourseCover({ course }: { course: CourseLibraryItem }) {
  return (
    <div className="cl-cover">
      {course.thumbnailUrl
        ? <img src={course.thumbnailUrl} alt="" loading="lazy" />
        : <span className="cl-cover-fallback" aria-hidden="true"><BookOpen size={22} /></span>}
    </div>
  );
}

interface ActionsMenuProps {
  course: CourseLibraryItem;
  t: Translate;
  onDuplicate: (course: CourseLibraryItem) => void;
  onArchive: (course: CourseLibraryItem) => void;
  onDelete: (course: CourseLibraryItem) => void;
}

function CourseActionsMenu({ course, t, onDuplicate, onArchive, onDelete }: ActionsMenuProps) {
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) return;
    const handlePointer = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) setOpen(false);
    };
    const handleKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpen(false);
    };
    document.addEventListener('mousedown', handlePointer);
    document.addEventListener('keydown', handleKey);
    return () => {
      document.removeEventListener('mousedown', handlePointer);
      document.removeEventListener('keydown', handleKey);
    };
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const firstItem = menuRef.current?.querySelector<HTMLElement>('[role="menuitem"]');
    firstItem?.focus();
  }, [open]);

  function handleMenuKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') return;
    const items = Array.from(menuRef.current?.querySelectorAll<HTMLElement>('[role="menuitem"]') ?? []);
    if (items.length === 0) return;
    event.preventDefault();
    const currentIndex = items.indexOf(document.activeElement as HTMLElement);
    const nextIndex = event.key === 'ArrowDown'
      ? (currentIndex + 1) % items.length
      : (currentIndex - 1 + items.length) % items.length;
    items[nextIndex]?.focus();
  }

  const close = () => setOpen(false);

  return (
    <div className="cl-menu" ref={containerRef}>
      <button
        type="button"
        className="cl-icon-btn"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-label={t('instructorCourses.openActions', { title: course.title })}
        onClick={() => setOpen((value) => !value)}
      >
        <MoreHorizontal size={18} aria-hidden="true" />
      </button>
      {open && (
        <div className="cl-menu-dropdown" role="menu" ref={menuRef} onKeyDown={handleMenuKeyDown} aria-label={t('instructorCourses.openActions', { title: course.title })}>
          <Link role="menuitem" className="cl-menu-item" to={`/instructor/courses/${course.id}`} onClick={close}>
            <Pencil size={16} aria-hidden="true" />{t('instructorCourses.actions.open')}
          </Link>
          {course.status === 'Published' && (
            <a role="menuitem" className="cl-menu-item" href={`/courses/${course.slug}`} target="_blank" rel="noreferrer" onClick={close}>
              <ExternalLink size={16} aria-hidden="true" />{t('instructorCourses.actions.preview')}
            </a>
          )}
          <button type="button" role="menuitem" className="cl-menu-item" onClick={() => { close(); onDuplicate(course); }}>
            <Copy size={16} aria-hidden="true" />{t('instructorCourses.actions.duplicate')}
          </button>
          {course.status !== 'Archived' && (
            <button type="button" role="menuitem" className="cl-menu-item" onClick={() => { close(); onArchive(course); }}>
              <Archive size={16} aria-hidden="true" />{t('instructorCourses.actions.archive')}
            </button>
          )}
          {course.status === 'Draft' && (
            <button type="button" role="menuitem" className="cl-menu-item cl-menu-item-danger" onClick={() => { close(); onDelete(course); }}>
              <Trash2 size={16} aria-hidden="true" />{t('instructorCourses.actions.delete')}
            </button>
          )}
        </div>
      )}
    </div>
  );
}

interface CourseItemProps {
  course: CourseLibraryItem;
  language: string;
  t: Translate;
  onDuplicate: (course: CourseLibraryItem) => void;
  onArchive: (course: CourseLibraryItem) => void;
  onDelete: (course: CourseLibraryItem) => void;
}

function CourseBody({ course, t }: { course: CourseLibraryItem; t: Translate }) {
  return (
    <div className="cl-body">
      <div className="cl-title-row">
        <h3 className="cl-title">
          <Link to={`/instructor/courses/${course.id}`}>{course.title}</Link>
        </h3>
        <StatusBadge status={course.status} t={t} />
      </div>
      <p className="cl-summary">
        {t('instructorCourses.summary', { sections: course.sectionCount, lessons: course.lessonCount })}
      </p>
      {course.status === 'Draft' && <DraftChecklist course={course} t={t} />}
    </div>
  );
}

function CourseSide({ course, language, t, onDuplicate, onArchive, onDelete }: CourseItemProps) {
  const date = new Date(course.updatedAtUtc);
  const fullDate = Number.isNaN(date.getTime())
    ? ''
    : new Intl.DateTimeFormat(language, { dateStyle: 'medium', timeStyle: 'short' }).format(date);
  return (
    <div className="cl-side">
      <div className="cl-stat">
        <span className="cl-stat-label">{t('instructorCourses.studentsLabel')}</span>
        <span className="cl-stat-value">
          {new Intl.NumberFormat(language).format(course.studentCount ?? 0)}
        </span>
      </div>
      <div className="cl-edited">
        <span className="cl-stat-label">{t('instructorCourses.editedLabel')}</span>
        <time dateTime={course.updatedAtUtc} title={fullDate}>
          {t('instructorCourses.edited', { when: formatRelativeTime(course.updatedAtUtc, language) })}
        </time>
      </div>
      <CourseActionsMenu course={course} t={t} onDuplicate={onDuplicate} onArchive={onArchive} onDelete={onDelete} />
    </div>
  );
}

export function CourseRow(props: CourseItemProps) {
  return (
    <li className="cl-row">
      <CourseCover course={props.course} />
      <CourseBody course={props.course} t={props.t} />
      <CourseSide {...props} />
    </li>
  );
}

export function CourseGridCard(props: CourseItemProps) {
  return (
    <li className="cl-card">
      <CourseCover course={props.course} />
      <div className="cl-card-body">
        <CourseBody course={props.course} t={props.t} />
        <CourseSide {...props} />
      </div>
    </li>
  );
}

export function CourseSkeletonList({ count = 4 }: { count?: number }) {
  return (
    <ul className="cl-list" aria-hidden="true">
      {Array.from({ length: count }, (_, index) => (
        <li className="cl-row cl-skeleton-row" key={index}>
          <span className="cl-skeleton cl-skeleton-cover" />
          <div className="cl-skeleton-body">
            <span className="cl-skeleton cl-skeleton-line cl-skeleton-title" />
            <span className="cl-skeleton cl-skeleton-line cl-skeleton-short" />
          </div>
          <div className="cl-skeleton-side">
            <span className="cl-skeleton cl-skeleton-line cl-skeleton-stat" />
            <span className="cl-skeleton cl-skeleton-line cl-skeleton-stat" />
          </div>
        </li>
      ))}
    </ul>
  );
}

export function CourseSkeletonGrid({ count = 6 }: { count?: number }) {
  return (
    <ul className="cl-grid" aria-hidden="true">
      {Array.from({ length: count }, (_, index) => (
        <li className="cl-card cl-skeleton-card" key={index}>
          <span className="cl-skeleton cl-skeleton-card-cover" />
          <div className="cl-card-body">
            <span className="cl-skeleton cl-skeleton-line cl-skeleton-title" />
            <span className="cl-skeleton cl-skeleton-line cl-skeleton-short" />
          </div>
        </li>
      ))}
    </ul>
  );
}
