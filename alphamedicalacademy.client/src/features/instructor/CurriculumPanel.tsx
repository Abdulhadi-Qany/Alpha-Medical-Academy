import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  AlertCircle, ArrowDown, ArrowLeft, ArrowUp, BookOpen, ChevronDown, Copy, GripVertical,
  MoreHorizontal, Plus, Trash2, X,
} from 'lucide-react';
import { ApiError } from '../../services/api';
import {
  deleteLesson,
  deleteSection,
  duplicateLesson,
  duplicateSection,
  getCurriculum,
  moveLesson,
  reorderLessons,
  reorderSections,
  type LessonDto,
  type SectionDto,
} from '../course-management/curriculumApi';
import { BuilderConfirmDialog } from './BuilderConfirmDialog';
import { LessonEditor, SectionEditor } from './CurriculumEditor';

type Translate = (key: string, options?: Record<string, unknown>) => string;

interface CurriculumPanelProps {
  courseId: string;
  canEdit: boolean;
  language: string;
  t: Translate;
  onDirtyChange: (dirty: boolean) => void;
}

type Selection =
  | { kind: 'section'; sectionId: string }
  | { kind: 'lesson'; sectionId: string; lessonId: string }
  | { kind: 'new-section' }
  | { kind: 'new-lesson'; sectionId: string };

type ToastState = { kind: 'success' | 'error'; message: string; retry?: () => void };

type DeleteTarget =
  | { kind: 'section'; sectionId: string }
  | { kind: 'lesson'; sectionId: string; lessonId: string };

function selectionKey(selection: Selection | null): string {
  if (!selection) return 'none';
  if (selection.kind === 'section') return `section:${selection.sectionId}`;
  if (selection.kind === 'lesson') return `lesson:${selection.lessonId}`;
  if (selection.kind === 'new-section') return 'new-section';
  return `new-lesson:${selection.sectionId}`;
}

function isSelectionInSections(selection: Selection, list: SectionDto[]): boolean {
  if (selection.kind === 'new-section') return true;
  if (selection.kind === 'new-lesson') return list.some((section) => section.id === selection.sectionId);
  if (selection.kind === 'section') return list.some((section) => section.id === selection.sectionId);
  const section = list.find((item) => item.id === selection.sectionId);
  return Boolean(section?.lessons.some((lesson) => lesson.id === selection.lessonId));
}

function apiErrorDetail(err: unknown): string {
  if (err instanceof ApiError) return err.getFirstValidationError() || err.message;
  if (err instanceof Error) return err.message;
  return '';
}

interface OutlineMenuItem {
  key: string;
  label: string;
  icon: React.ReactNode;
  onSelect: () => void;
  disabled?: boolean;
  danger?: boolean;
}

function OutlineMenu({ label, items }: { label: string; items: OutlineMenuItem[] }) {
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) return;
    const handlePointer = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) setOpen(false);
    };
    const handleKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setOpen(false);
        triggerRef.current?.focus();
      }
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
    const first = menuRef.current?.querySelector<HTMLElement>('[role="menuitem"]:not([disabled])');
    first?.focus();
  }, [open]);

  function handleMenuKeyDown(event: React.KeyboardEvent<HTMLDivElement>) {
    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp' && event.key !== 'Home' && event.key !== 'End') return;
    const items = Array.from(
      menuRef.current?.querySelectorAll<HTMLElement>('[role="menuitem"]:not([disabled])') ?? [],
    );
    if (items.length === 0) return;
    event.preventDefault();
    const currentIndex = items.indexOf(document.activeElement as HTMLElement);
    let nextIndex = 0;
    if (event.key === 'ArrowDown') nextIndex = (currentIndex + 1) % items.length;
    else if (event.key === 'ArrowUp') nextIndex = (currentIndex - 1 + items.length) % items.length;
    else if (event.key === 'End') nextIndex = items.length - 1;
    items[nextIndex]?.focus();
  }

  return (
    <div className="cl-menu cb-menu" ref={containerRef}>
      <button
        type="button"
        ref={triggerRef}
        className="cl-icon-btn cb-menu-trigger"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-label={label}
        onClick={() => setOpen((value) => !value)}
      >
        <MoreHorizontal size={18} aria-hidden="true" />
      </button>
      {open && (
        <div
          className="cl-menu-dropdown cb-menu-dropdown"
          role="menu"
          aria-label={label}
          ref={menuRef}
          onKeyDown={handleMenuKeyDown}
        >
          {items.map((item) => (
            <button
              key={item.key}
              type="button"
              role="menuitem"
              className={`cl-menu-item${item.danger ? ' cl-menu-item-danger' : ''}`}
              disabled={item.disabled}
              onClick={() => {
                setOpen(false);
                item.onSelect();
              }}
            >
              {item.icon}
              {item.label}
            </button>
          ))}
        </div>
      )}
    </div>
  );
}

export function CurriculumPanel({ courseId, canEdit, language, t, onDirtyChange }: CurriculumPanelProps) {
  const [sections, setSections] = useState<SectionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [reloadToken, setReloadToken] = useState(0);
  const [openIds, setOpenIds] = useState<Set<string>>(new Set());
  const [selection, setSelection] = useState<Selection | null>(null);
  const [editorDirty, setEditorDirty] = useState(false);
  const [editorSaving, setEditorSaving] = useState(false);
  const [pendingDiscard, setPendingDiscard] = useState<{ next: Selection | null } | null>(null);
  const [toast, setToast] = useState<ToastState | null>(null);
  const [reordering, setReordering] = useState(false);
  const [mutating, setMutating] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<DeleteTarget | null>(null);
  const [deleting, setDeleting] = useState(false);
  const [dragSectionId, setDragSectionId] = useState<string | null>(null);
  const [dragLesson, setDragLesson] = useState<{ lessonId: string; sectionId: string } | null>(null);
  const [dropTarget, setDropTarget] = useState<{ kind: 'section' | 'lesson'; sectionId: string; lessonId?: string } | null>(null);

  const outlineRef = useRef<HTMLElement>(null);
  const sectionsRef = useRef<SectionDto[]>([]);
  sectionsRef.current = sections;
  const selectionRef = useRef<Selection | null>(null);
  selectionRef.current = selection;
  const editorDirtyRef = useRef(false);
  editorDirtyRef.current = editorDirty;
  const editorSavingRef = useRef(false);
  editorSavingRef.current = editorSaving;
  const reorderingRef = useRef(false);
  const mutatingRef = useRef(false);
  const deletingRef = useRef(false);

  const localeNumber = useMemo(() => new Intl.NumberFormat(language), [language]);
  const totalLessons = useMemo(
    () => sections.reduce((sum, section) => sum + section.lessons.length, 0),
    [sections],
  );

  useEffect(() => {
    let active = true;
    setLoading(true);
    setLoadError(null);
    getCurriculum(courseId)
      .then((data) => {
        if (!active) return;
        const loaded = data.sections ?? [];
        sectionsRef.current = loaded;
        setSections(loaded);
        setOpenIds(new Set(loaded.map((section) => section.id)));
        setSelection((previous) => {
          if (!previous || !isSelectionInSections(previous, loaded)) return previous?.kind === 'new-section' ? previous : null;
          return previous;
        });
      })
      .catch((err: unknown) => {
        if (active) setLoadError(apiErrorDetail(err));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => { active = false; };
  }, [courseId, reloadToken]);

  useEffect(() => {
    onDirtyChange(editorDirty);
  }, [editorDirty, onDirtyChange]);

  useEffect(() => {
    if (!toast || toast.kind !== 'success') return;
    const timer = window.setTimeout(() => setToast(null), 4000);
    return () => window.clearTimeout(timer);
  }, [toast]);

  const handleEditorDirty = useCallback((value: boolean) => {
    editorDirtyRef.current = value;
    setEditorDirty(value);
  }, []);

  const handleEditorSaving = useCallback((value: boolean) => {
    editorSavingRef.current = value;
    setEditorSaving(value);
  }, []);

  function applySelect(next: Selection | null) {
    const hadSelection = selectionRef.current !== null;
    selectionRef.current = next;
    editorDirtyRef.current = false;
    editorSavingRef.current = false;
    setSelection(next);
    setEditorDirty(false);
    setEditorSaving(false);
    if (next && (next.kind === 'lesson' || next.kind === 'new-lesson')) {
      setOpenIds((previous) => (previous.has(next.sectionId) ? previous : new Set(previous).add(next.sectionId)));
    }
    if (next === null && hadSelection) {
      window.requestAnimationFrame(() => outlineRef.current?.focus());
    }
  }

  function requestSelect(next: Selection | null) {
    if (editorSavingRef.current) return;
    if (selectionKey(next) === selectionKey(selectionRef.current)) return;
    if (editorDirtyRef.current) {
      setPendingDiscard({ next });
      return;
    }
    applySelect(next);
  }

  async function runReorder(
    computeNext: (current: SectionDto[]) => SectionDto[] | null,
    call: (next: SectionDto[]) => Promise<unknown>,
  ) {
    if (reorderingRef.current) return;
    const previous = sectionsRef.current;
    const next = computeNext(previous);
    if (!next) return;
    reorderingRef.current = true;
    setReordering(true);
    sectionsRef.current = next;
    setSections(next);
    try {
      await call(next);
      setToast((current) => (current?.retry ? null : current));
    } catch {
      sectionsRef.current = previous;
      setSections(previous);
      setToast({
        kind: 'error',
        message: t('instructorCourses.builder.curriculum.reorderError'),
        retry: () => { void runReorder(computeNext, call); },
      });
    } finally {
      reorderingRef.current = false;
      setReordering(false);
    }
  }

  function reorderSectionsTo(draggedId: string, targetId: string) {
    if (draggedId === targetId) return;
    void runReorder(
      (current) => {
        const from = current.findIndex((section) => section.id === draggedId);
        const to = current.findIndex((section) => section.id === targetId);
        if (from < 0 || to < 0 || from === to) return null;
        const next = [...current];
        const [item] = next.splice(from, 1);
        next.splice(to, 0, item);
        return next;
      },
      (next) => reorderSections(courseId, next.map((section) => section.id)),
    );
  }

  function moveSectionBy(sectionId: string, delta: number) {
    void runReorder(
      (current) => {
        const from = current.findIndex((section) => section.id === sectionId);
        if (from < 0) return null;
        const to = from + delta;
        if (to < 0 || to >= current.length) return null;
        const next = [...current];
        const [item] = next.splice(from, 1);
        next.splice(to, 0, item);
        return next;
      },
      (next) => reorderSections(courseId, next.map((section) => section.id)),
    );
  }

  function moveLessonBy(sectionId: string, lessonId: string, delta: number) {
    void runReorder(
      (current) => {
        const section = current.find((item) => item.id === sectionId);
        if (!section) return null;
        const from = section.lessons.findIndex((lesson) => lesson.id === lessonId);
        if (from < 0) return null;
        const to = from + delta;
        if (to < 0 || to >= section.lessons.length) return null;
        const lessons = [...section.lessons];
        const [item] = lessons.splice(from, 1);
        lessons.splice(to, 0, item);
        return current.map((entry) => (entry.id === sectionId ? { ...entry, lessons } : entry));
      },
      (next) => {
        const section = next.find((item) => item.id === sectionId);
        if (!section || section.lessons.length === 0) return Promise.resolve();
        return reorderLessons(section.lessons.map((lesson) => lesson.id));
      },
    );
  }

  function dropLesson(dragged: { lessonId: string; sectionId: string }, targetSectionId: string, targetLessonId?: string) {
    void runReorder(
      (current) => {
        const source = current.find((section) => section.id === dragged.sectionId);
        const target = current.find((section) => section.id === targetSectionId);
        if (!source || !target) return null;
        const from = source.lessons.findIndex((lesson) => lesson.id === dragged.lessonId);
        if (from < 0) return null;
        if (source.id === target.id) {
          let to: number;
          if (targetLessonId) {
            to = source.lessons.findIndex((lesson) => lesson.id === targetLessonId);
            if (to < 0 || to === from) return null;
          } else {
            to = source.lessons.length - 1;
            if (from === to) return null;
          }
          const lessons = [...source.lessons];
          const [item] = lessons.splice(from, 1);
          lessons.splice(to, 0, item);
          return current.map((section) => (section.id === source.id ? { ...section, lessons } : section));
        }
        const item = source.lessons[from];
        return current.map((section) => {
          if (section.id === source.id) {
            return { ...section, lessons: section.lessons.filter((lesson) => lesson.id !== dragged.lessonId) };
          }
          if (section.id === target.id) {
            return { ...section, lessons: [...section.lessons, item] };
          }
          return section;
        });
      },
      (next) => {
        if (dragged.sectionId === targetSectionId) {
          const section = next.find((item) => item.id === targetSectionId);
          if (!section || section.lessons.length === 0) return Promise.resolve();
          return reorderLessons(section.lessons.map((lesson) => lesson.id));
        }
        return moveLesson(dragged.lessonId, targetSectionId);
      },
    );
  }

  const canDrag = canEdit && !reordering && !editorSaving && !mutating && !deleting;

  function clearDrag() {
    setDragSectionId(null);
    setDragLesson(null);
    setDropTarget(null);
  }

  function onSectionDragStart(event: React.DragEvent<HTMLSpanElement>, sectionId: string) {
    if (!canDrag) {
      event.preventDefault();
      return;
    }
    event.dataTransfer.effectAllowed = 'move';
    event.dataTransfer.setData('text/plain', `section:${sectionId}`);
    setDragSectionId(sectionId);
    setDragLesson(null);
    setDropTarget(null);
  }

  function onLessonDragStart(event: React.DragEvent<HTMLSpanElement>, lessonId: string, sectionId: string) {
    if (!canDrag) {
      event.preventDefault();
      return;
    }
    event.dataTransfer.effectAllowed = 'move';
    event.dataTransfer.setData('text/plain', `lesson:${lessonId}`);
    setDragLesson({ lessonId, sectionId });
    setDragSectionId(null);
    setDropTarget(null);
  }

  function onSectionDragOver(event: React.DragEvent<HTMLLIElement>, sectionId: string) {
    if (dragSectionId) {
      if (dragSectionId === sectionId) return;
      event.preventDefault();
      event.dataTransfer.dropEffect = 'move';
      setDropTarget({ kind: 'section', sectionId });
      return;
    }
    if (dragLesson) {
      event.preventDefault();
      event.dataTransfer.dropEffect = 'move';
      setDropTarget({ kind: 'section', sectionId });
    }
  }

  function onSectionDrop(event: React.DragEvent<HTMLLIElement>, sectionId: string) {
    if (dragSectionId) {
      event.preventDefault();
      const dragged = dragSectionId;
      clearDrag();
      reorderSectionsTo(dragged, sectionId);
      return;
    }
    if (dragLesson) {
      event.preventDefault();
      const dragged = dragLesson;
      clearDrag();
      dropLesson(dragged, sectionId);
    }
  }

  function onLessonDragOver(event: React.DragEvent<HTMLLIElement>, sectionId: string, lessonId: string) {
    if (!dragLesson) return;
    event.preventDefault();
    event.stopPropagation();
    event.dataTransfer.dropEffect = 'move';
    if (dragLesson.sectionId === sectionId) {
      setDropTarget({ kind: 'lesson', sectionId, lessonId });
    } else {
      setDropTarget({ kind: 'section', sectionId });
    }
  }

  function onLessonDrop(event: React.DragEvent<HTMLLIElement>, sectionId: string, lessonId: string) {
    if (!dragLesson) return;
    event.preventDefault();
    event.stopPropagation();
    const dragged = dragLesson;
    clearDrag();
    if (dragged.sectionId === sectionId) {
      dropLesson(dragged, sectionId, lessonId);
    } else {
      dropLesson(dragged, sectionId);
    }
  }

  async function duplicateItem(kind: 'section' | 'lesson', id: string, sectionId?: string) {
    if (mutatingRef.current || reorderingRef.current) return;
    mutatingRef.current = true;
    setMutating(true);
    try {
      if (kind === 'section') {
        const result = await duplicateSection(id);
        const data = await getCurriculum(courseId);
        const loaded = data.sections ?? [];
        sectionsRef.current = loaded;
        setSections(loaded);
        setOpenIds((previous) => new Set(previous).add(result.sectionId));
        setToast({ kind: 'success', message: t('instructorCourses.builder.curriculum.duplicatedSection') });
      } else {
        await duplicateLesson(id);
        const data = await getCurriculum(courseId);
        const loaded = data.sections ?? [];
        sectionsRef.current = loaded;
        setSections(loaded);
        if (sectionId) setOpenIds((previous) => new Set(previous).add(sectionId));
        setToast({ kind: 'success', message: t('instructorCourses.builder.curriculum.duplicatedLesson') });
      }
    } catch (err) {
      const detail = apiErrorDetail(err);
      setToast({
        kind: 'error',
        message: `${t('instructorCourses.builder.curriculum.actionError')}${detail ? ` ${detail}` : ''}`,
      });
    } finally {
      mutatingRef.current = false;
      setMutating(false);
    }
  }

  async function confirmDelete() {
    if (!deleteTarget || deletingRef.current) return;
    const target = deleteTarget;
    deletingRef.current = true;
    setDeleting(true);
    try {
      if (target.kind === 'section') {
        await deleteSection(target.sectionId);
        const next = sectionsRef.current.filter((section) => section.id !== target.sectionId);
        sectionsRef.current = next;
        setSections(next);
        setOpenIds((previous) => {
          const updated = new Set(previous);
          updated.delete(target.sectionId);
          return updated;
        });
        const selected = selectionRef.current;
        if (selected && selected.kind !== 'new-section' && selected.sectionId === target.sectionId) {
          applySelect(null);
        }
        setDeleteTarget(null);
        setToast({ kind: 'success', message: t('instructorCourses.builder.curriculum.deletedSection') });
      } else {
        await deleteLesson(target.lessonId);
        const next = sectionsRef.current.map((section) => (section.id === target.sectionId
          ? { ...section, lessons: section.lessons.filter((lesson) => lesson.id !== target.lessonId) }
          : section));
        sectionsRef.current = next;
        setSections(next);
        const selected = selectionRef.current;
        if (selected?.kind === 'lesson' && selected.lessonId === target.lessonId) {
          applySelect(null);
        }
        setDeleteTarget(null);
        setToast({ kind: 'success', message: t('instructorCourses.builder.curriculum.deletedLesson') });
      }
    } catch (err) {
      const detail = apiErrorDetail(err);
      setDeleteTarget(null);
      setToast({
        kind: 'error',
        message: `${t('instructorCourses.builder.curriculum.actionError')}${detail ? ` ${detail}` : ''}`,
      });
    } finally {
      deletingRef.current = false;
      setDeleting(false);
    }
  }

  function handleSectionCreated(saved: SectionDto) {
    const created: SectionDto = { ...saved, lessons: saved.lessons ?? [] };
    const next = [...sectionsRef.current, created];
    sectionsRef.current = next;
    setSections(next);
    setOpenIds((previous) => new Set(previous).add(created.id));
    applySelect({ kind: 'section', sectionId: created.id });
    setToast({ kind: 'success', message: t('instructorCourses.builder.curriculum.sectionAdded') });
  }

  function handleSectionUpdated(saved: SectionDto) {
    const next = sectionsRef.current.map((section) => (section.id === saved.id
      ? { ...section, ...saved, lessons: section.lessons }
      : section));
    sectionsRef.current = next;
    setSections(next);
  }

  function handleLessonCreated(saved: LessonDto, sectionId: string) {
    const next = sectionsRef.current.map((section) => (section.id === sectionId
      ? { ...section, lessons: [...section.lessons, saved] }
      : section));
    sectionsRef.current = next;
    setSections(next);
    setOpenIds((previous) => new Set(previous).add(sectionId));
    applySelect({ kind: 'lesson', sectionId, lessonId: saved.id });
    setToast({ kind: 'success', message: t('instructorCourses.builder.curriculum.lessonAdded') });
  }

  function handleLessonUpdated(saved: LessonDto) {
    const next = sectionsRef.current.map((section) => ({
      ...section,
      lessons: section.lessons.map((lesson) => (lesson.id === saved.id
        ? { ...saved, resources: lesson.resources, assessment: lesson.assessment }
        : lesson)),
    }));
    sectionsRef.current = next;
    setSections(next);
  }

  function toggleSection(sectionId: string) {
    setOpenIds((previous) => {
      const next = new Set(previous);
      if (next.has(sectionId)) next.delete(sectionId);
      else next.add(sectionId);
      return next;
    });
  }

  /* Editor context ------------------------------------------------ */

  const selectedSection = selection && selection.kind !== 'new-section'
    ? sections.find((section) => section.id === selection.sectionId)
    : undefined;
  const selectedSectionIndex = selectedSection ? sections.findIndex((section) => section.id === selectedSection.id) : -1;
  const selectedLesson = selection?.kind === 'lesson' && selectedSection
    ? selectedSection.lessons.find((lesson) => lesson.id === selection.lessonId)
    : undefined;
  const selectedLessonIndex = selectedLesson && selectedSection
    ? selectedSection.lessons.findIndex((lesson) => lesson.id === selectedLesson.id)
    : -1;

  const editorHandlers = {
    onDirtyChange: handleEditorDirty,
    onSavingChange: handleEditorSaving,
  };

  let editorContent: React.ReactNode;
  if (selection?.kind === 'section' && selectedSection) {
    editorContent = (
      <SectionEditor
        key={`section:${selectedSection.id}`}
        mode="edit"
        courseId={courseId}
        section={selectedSection}
        sectionNumber={selectedSectionIndex + 1}
        canEdit={canEdit}
        language={language}
        t={t}
        {...editorHandlers}
        onCreated={handleSectionCreated}
        onUpdated={handleSectionUpdated}
        onCancel={() => requestSelect(null)}
      />
    );
  } else if (selection?.kind === 'new-section') {
    editorContent = (
      <SectionEditor
        key="new-section"
        mode="create"
        courseId={courseId}
        sectionNumber={sections.length + 1}
        canEdit={canEdit}
        language={language}
        t={t}
        {...editorHandlers}
        onCreated={handleSectionCreated}
        onUpdated={handleSectionUpdated}
        onCancel={() => requestSelect(null)}
      />
    );
  } else if (selection?.kind === 'lesson' && selectedSection && selectedLesson) {
    editorContent = (
      <LessonEditor
        key={`lesson:${selectedLesson.id}`}
        mode="edit"
        lesson={selectedLesson}
        sections={sections}
        sectionNumber={selectedSectionIndex + 1}
        lessonNumber={selectedLessonIndex + 1}
        canEdit={canEdit}
        language={language}
        t={t}
        {...editorHandlers}
        onCreated={handleLessonCreated}
        onUpdated={handleLessonUpdated}
        onCancel={() => requestSelect(null)}
      />
    );
  } else if (selection?.kind === 'new-lesson') {
    editorContent = (
      <LessonEditor
        key={`new-lesson:${selection.sectionId}`}
        mode="create"
        sections={sections}
        defaultSectionId={selection.sectionId}
        canEdit={canEdit}
        language={language}
        t={t}
        {...editorHandlers}
        onCreated={handleLessonCreated}
        onUpdated={handleLessonUpdated}
        onCancel={() => requestSelect(null)}
      />
    );
  } else {
    editorContent = (
      <div className="cb-editor-empty">
        <span className="cb-editor-empty-icon" aria-hidden="true"><BookOpen size={22} /></span>
        <h2>{t('instructorCourses.builder.curriculum.selectTitle')}</h2>
        <p>{t('instructorCourses.builder.curriculum.selectText')}</p>
      </div>
    );
  }

  /* Loading and load error ---------------------------------------- */

  if (loading) {
    return (
      <div className="cl-state cb-state" role="status" aria-label={t('instructorCourses.builder.curriculum.heading')}>
        <span className="cl-skeleton cl-skeleton-line cb-skeleton-title" />
        <span className="cl-skeleton cl-skeleton-line cb-skeleton-wide" />
        <span className="cl-skeleton cl-skeleton-line cb-skeleton-mid" />
        <span className="cl-skeleton cl-skeleton-line cb-skeleton-wide" />
      </div>
    );
  }

  if (loadError !== null) {
    return (
      <section className="cl-state" role="alert">
        <span className="cl-state-icon cl-state-icon-error" aria-hidden="true"><AlertCircle size={22} /></span>
        <h2>{t('instructorCourses.builder.curriculum.loadError')}</h2>
        {loadError && <p>{loadError}</p>}
        <button type="button" className="cl-btn cl-btn-primary" onClick={() => setReloadToken((value) => value + 1)}>
          {t('instructorCourses.builder.curriculum.retry')}
        </button>
      </section>
    );
  }

  const showEmpty = sections.length === 0 && selection?.kind !== 'new-section';

  /* Delete dialog -------------------------------------------------- */

  let deleteDialog: React.ReactNode = null;
  if (deleteTarget?.kind === 'section') {
    const section = sections.find((item) => item.id === deleteTarget.sectionId);
    const title = section?.title.trim() || t('instructorCourses.builder.curriculum.untitledSection');
    const count = section?.lessons.length ?? 0;
    deleteDialog = (
      <BuilderConfirmDialog
        title={t('instructorCourses.builder.curriculum.deleteSectionTitle', { title })}
        text={count === 0
          ? t('instructorCourses.builder.curriculum.deleteSectionEmpty')
          : count === 1
            ? t('instructorCourses.builder.curriculum.deleteSectionOne')
            : t('instructorCourses.builder.curriculum.deleteSectionMany', { count: localeNumber.format(count) })}
        confirmLabel={t('instructorCourses.builder.curriculum.deleteSectionConfirm')}
        cancelLabel={t('instructorCourses.builder.curriculum.cancel')}
        busyLabel={t('instructorCourses.builder.curriculum.deleting')}
        busy={deleting}
        tone="danger"
        onConfirm={() => { void confirmDelete(); }}
        onCancel={() => { if (!deleting) setDeleteTarget(null); }}
      />
    );
  } else if (deleteTarget?.kind === 'lesson') {
    const section = sections.find((item) => item.id === deleteTarget.sectionId);
    const lesson = section?.lessons.find((item) => item.id === deleteTarget.lessonId);
    const title = lesson?.title.trim() || t('instructorCourses.builder.curriculum.untitledLesson');
    deleteDialog = (
      <BuilderConfirmDialog
        title={t('instructorCourses.builder.curriculum.deleteLessonTitle', { title })}
        text={t('instructorCourses.builder.curriculum.deleteLessonText')}
        confirmLabel={t('instructorCourses.builder.curriculum.deleteLessonConfirm')}
        cancelLabel={t('instructorCourses.builder.curriculum.cancel')}
        busyLabel={t('instructorCourses.builder.curriculum.deleting')}
        busy={deleting}
        tone="danger"
        onConfirm={() => { void confirmDelete(); }}
        onCancel={() => { if (!deleting) setDeleteTarget(null); }}
      />
    );
  }

  return (
    <>
      {showEmpty ? (
        <div className="cb-layout cb-layout-empty">
          <div className="cb-empty">
            <span className="cb-empty-icon" aria-hidden="true"><BookOpen size={22} /></span>
            <h2>{canEdit
              ? t('instructorCourses.builder.curriculum.emptyTitle')
              : t('instructorCourses.builder.curriculum.emptyReadOnly')}</h2>
            {canEdit && <p>{t('instructorCourses.builder.curriculum.emptyText')}</p>}
            {canEdit && (
              <button
                type="button"
                className="cl-btn cl-btn-primary"
                onClick={() => requestSelect({ kind: 'new-section' })}
              >
                <Plus size={16} aria-hidden="true" />
                {t('instructorCourses.builder.curriculum.addSection')}
              </button>
            )}
          </div>
        </div>
      ) : (
        <div className={`cb-layout${selection ? ' is-editing' : ''}`}>
          <aside className="cb-outline" aria-label={t('instructorCourses.builder.curriculum.outlineLabel')} ref={outlineRef} tabIndex={-1}>
            <div className="cb-outline-head">
              <h2 className="cb-outline-title">{t('instructorCourses.builder.curriculum.heading')}</h2>
              {sections.length > 0 && (
                <span className="cb-outline-count">
                  {`${t(sections.length === 1
                    ? 'instructorCourses.builder.curriculum.sectionsOne'
                    : 'instructorCourses.builder.curriculum.sectionsMany', { count: localeNumber.format(sections.length) })} · ${t(totalLessons === 1
                    ? 'instructorCourses.builder.curriculum.lessonsOne'
                    : 'instructorCourses.builder.curriculum.lessonsMany', { count: localeNumber.format(totalLessons) })}`}
                </span>
              )}
            </div>

            {sections.length === 0 ? (
              <p className="cb-outline-empty">{t('instructorCourses.builder.curriculum.noSections')}</p>
            ) : (
              <ol className="cb-section-list">
                {sections.map((section, sectionIndex) => {
                  const sectionNumber = sectionIndex + 1;
                  const sectionTitle = section.title.trim() || t('instructorCourses.builder.curriculum.untitledSection');
                  const isOpen = openIds.has(section.id);
                  const selectedSectionActive = selection?.kind === 'section' && selection.sectionId === section.id;
                  const isSectionDropTarget = dropTarget?.kind === 'section' && dropTarget.sectionId === section.id;
                  const sectionActionLabel = t('instructorCourses.builder.curriculum.sectionActions', {
                    number: localeNumber.format(sectionNumber),
                    title: sectionTitle,
                  });
                  const menuItems: OutlineMenuItem[] = [
                    {
                      key: 'up',
                      label: t('instructorCourses.builder.curriculum.menu.moveUp'),
                      icon: <ArrowUp size={16} aria-hidden="true" />,
                      onSelect: () => moveSectionBy(section.id, -1),
                      disabled: sectionIndex === 0 || reordering || editorSaving || mutating || deleting,
                    },
                    {
                      key: 'down',
                      label: t('instructorCourses.builder.curriculum.menu.moveDown'),
                      icon: <ArrowDown size={16} aria-hidden="true" />,
                      onSelect: () => moveSectionBy(section.id, 1),
                      disabled: sectionIndex === sections.length - 1 || reordering || editorSaving || mutating || deleting,
                    },
                    {
                      key: 'duplicate',
                      label: t('instructorCourses.builder.curriculum.menu.duplicate'),
                      icon: <Copy size={16} aria-hidden="true" />,
                      onSelect: () => { void duplicateItem('section', section.id); },
                      disabled: reordering || editorSaving || mutating || deleting,
                    },
                    {
                      key: 'delete',
                      label: t('instructorCourses.builder.curriculum.menu.delete'),
                      icon: <Trash2 size={16} aria-hidden="true" />,
                      onSelect: () => setDeleteTarget({ kind: 'section', sectionId: section.id }),
                      disabled: reordering || editorSaving || mutating || deleting,
                      danger: true,
                    },
                  ];
                  return (
                    <li
                      key={section.id}
                      className={`cb-section${dragSectionId === section.id ? ' is-dragging' : ''}${isSectionDropTarget ? ' is-drop-target' : ''}`}
                      onDragOver={(event) => onSectionDragOver(event, section.id)}
                      onDrop={(event) => onSectionDrop(event, section.id)}
                    >
                      <div className={`cb-section-row${selectedSectionActive ? ' is-selected' : ''}`}>
                        {canEdit && (
                          <span
                            className="cb-drag"
                            draggable={canDrag}
                            onDragStart={(event) => onSectionDragStart(event, section.id)}
                            onDragEnd={clearDrag}
                            title={t('instructorCourses.builder.curriculum.dragSection', { number: localeNumber.format(sectionNumber) })}
                            aria-hidden="true"
                          >
                            <GripVertical size={16} />
                          </span>
                        )}
                        <button
                          type="button"
                          className="cb-expand-btn"
                          aria-expanded={isOpen}
                          aria-label={isOpen
                            ? t('instructorCourses.builder.curriculum.collapse', { title: sectionTitle })
                            : t('instructorCourses.builder.curriculum.expand', { title: sectionTitle })}
                          onClick={() => toggleSection(section.id)}
                        >
                          <ChevronDown size={16} aria-hidden="true" />
                        </button>
                        <button
                          type="button"
                          className="cb-item-btn cb-section-btn"
                          aria-current={selectedSectionActive ? 'true' : undefined}
                          onClick={() => requestSelect({ kind: 'section', sectionId: section.id })}
                        >
                          <span className="cb-number">{localeNumber.format(sectionNumber)}.</span>
                          <span className="cb-item-title">{sectionTitle}</span>
                        </button>
                        {canEdit && (
                          <OutlineMenu label={sectionActionLabel} items={menuItems} />
                        )}
                      </div>

                      {isOpen && (
                        <ol className="cb-lesson-list">
                          {section.lessons.map((lesson, lessonIndex) => {
                            const lessonNumber = `${localeNumber.format(sectionNumber)}.${localeNumber.format(lessonIndex + 1)}`;
                            const lessonTitle = lesson.title.trim() || t('instructorCourses.builder.curriculum.untitledLesson');
                            const selectedLessonActive = selection?.kind === 'lesson' && selection.lessonId === lesson.id;
                            const isLessonDropTarget = dropTarget?.kind === 'lesson' && dropTarget.lessonId === lesson.id;
                            const lessonActionLabel = t('instructorCourses.builder.curriculum.lessonActions', {
                              number: lessonNumber,
                              title: lessonTitle,
                            });
                            const lessonMenuItems: OutlineMenuItem[] = [
                              {
                                key: 'up',
                                label: t('instructorCourses.builder.curriculum.menu.moveUp'),
                                icon: <ArrowUp size={16} aria-hidden="true" />,
                                onSelect: () => moveLessonBy(section.id, lesson.id, -1),
                                disabled: lessonIndex === 0 || reordering || editorSaving || mutating || deleting,
                              },
                              {
                                key: 'down',
                                label: t('instructorCourses.builder.curriculum.menu.moveDown'),
                                icon: <ArrowDown size={16} aria-hidden="true" />,
                                onSelect: () => moveLessonBy(section.id, lesson.id, 1),
                                disabled: lessonIndex === section.lessons.length - 1 || reordering || editorSaving || mutating || deleting,
                              },
                              {
                                key: 'duplicate',
                                label: t('instructorCourses.builder.curriculum.menu.duplicate'),
                                icon: <Copy size={16} aria-hidden="true" />,
                                onSelect: () => { void duplicateItem('lesson', lesson.id, section.id); },
                                disabled: reordering || editorSaving || mutating || deleting,
                              },
                              {
                                key: 'delete',
                                label: t('instructorCourses.builder.curriculum.menu.delete'),
                                icon: <Trash2 size={16} aria-hidden="true" />,
                                onSelect: () => setDeleteTarget({ kind: 'lesson', sectionId: section.id, lessonId: lesson.id }),
                                disabled: reordering || editorSaving || mutating || deleting,
                                danger: true,
                              },
                            ];
                            return (
                              <li
                                key={lesson.id}
                                className={`cb-lesson-row${selectedLessonActive ? ' is-selected' : ''}${isLessonDropTarget ? ' is-drop-target' : ''}${dragLesson?.lessonId === lesson.id ? ' is-dragging' : ''}`}
                                onDragOver={(event) => onLessonDragOver(event, section.id, lesson.id)}
                                onDrop={(event) => onLessonDrop(event, section.id, lesson.id)}
                              >
                                {canEdit && (
                                  <span
                                    className="cb-drag cb-drag-lesson"
                                    draggable={canDrag}
                                    onDragStart={(event) => onLessonDragStart(event, lesson.id, section.id)}
                                    onDragEnd={clearDrag}
                                    title={t('instructorCourses.builder.curriculum.dragLesson', { number: lessonNumber })}
                                    aria-hidden="true"
                                  >
                                    <GripVertical size={15} />
                                  </span>
                                )}
                                <button
                                  type="button"
                                  className="cb-item-btn cb-lesson-btn"
                                  aria-current={selectedLessonActive ? 'true' : undefined}
                                  onClick={() => requestSelect({ kind: 'lesson', sectionId: section.id, lessonId: lesson.id })}
                                >
                                  <span className="cb-number cb-lesson-number">{lessonNumber}</span>
                                  <span className="cb-item-title">{lessonTitle}</span>
                                </button>
                                {canEdit && (
                                  <OutlineMenu label={lessonActionLabel} items={lessonMenuItems} />
                                )}
                              </li>
                            );
                          })}
                          {canEdit && (
                            <li className="cb-lesson-add-row">
                              <button
                                type="button"
                                className="cb-add-lesson"
                                onClick={() => requestSelect({ kind: 'new-lesson', sectionId: section.id })}
                                disabled={editorSaving || reordering || mutating || deleting}
                              >
                                <Plus size={15} aria-hidden="true" />
                                {t('instructorCourses.builder.curriculum.addLesson')}
                              </button>
                            </li>
                          )}
                        </ol>
                      )}
                    </li>
                  );
                })}
              </ol>
            )}

            {canEdit && sections.length > 0 && (
              <button
                type="button"
                className="cl-btn cl-btn-secondary cb-add-section"
                onClick={() => requestSelect({ kind: 'new-section' })}
                disabled={editorSaving || reordering || mutating || deleting}
              >
                <Plus size={16} aria-hidden="true" />
                {t('instructorCourses.builder.curriculum.addSection')}
              </button>
            )}
          </aside>

          <div className="cb-editor-pane">
            <button type="button" className="cb-back-outline" onClick={() => requestSelect(null)}>
              <ArrowLeft size={16} className="cl-chevron-back" aria-hidden="true" />
              {t('instructorCourses.builder.curriculum.backToOutline')}
            </button>
            {editorContent}
          </div>
        </div>
      )}

      {pendingDiscard && (
        <BuilderConfirmDialog
          title={t('instructorCourses.builder.discard.title')}
          text={t('instructorCourses.builder.discard.text')}
          confirmLabel={t('instructorCourses.builder.discard.confirm')}
          cancelLabel={t('instructorCourses.builder.discard.cancel')}
          onConfirm={() => {
            const pending = pendingDiscard;
            setPendingDiscard(null);
            applySelect(pending.next);
          }}
          onCancel={() => setPendingDiscard(null)}
        />
      )}

      {deleteDialog}

      {toast && (
        <div className={`cl-toast cl-toast-${toast.kind}`} role={toast.kind === 'error' ? 'alert' : 'status'}>
          <span>{toast.message}</span>
          {toast.kind === 'error' && toast.retry && (
            <button
              type="button"
              className="cl-toast-action"
              onClick={() => {
                const retry = toast.retry;
                setToast(null);
                retry?.();
              }}
            >
              {t('instructorCourses.builder.curriculum.reorderRetry')}
            </button>
          )}
          <button
            type="button"
            className="cl-toast-close"
            onClick={() => setToast(null)}
            aria-label={t('common.close')}
          >
            <X size={16} aria-hidden="true" />
          </button>
        </div>
      )}
    </>
  );
}
