import { useCallback, useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import {
  getCurriculum,
  createSection,
  updateSection,
  deleteSection,
  duplicateSection,
  reorderSections,
  createLesson,
  updateLesson,
  deleteLesson,
  duplicateLesson,
  reorderLessons,
  validateCurriculum,
  type SectionDto,
  type LessonDto,
  type CreateSectionRequest,
  type UpdateSectionRequest,
  type CreateLessonRequest,
  type UpdateLessonRequest,
  LESSON_TYPES,
} from './curriculumApi';

const LESSON_TYPE_LABELS: Record<string, string> = Object.fromEntries(
  LESSON_TYPES.map((t) => [t.value, t.label])
);

export function CurriculumBuilder() {
  const { id: courseId } = useParams<{ id: string }>();

  const [sections, setSections] = useState<SectionDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [dirty, setDirty] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);
  const [openSectionId, setOpenSectionId] = useState<string | null>(null);
  const [openLessonId, setOpenLessonId] = useState<string | null>(null);
  const [editingSection, setEditingSection] = useState<SectionDto | null>(null);
  const [editingLesson, setEditingLesson] = useState<LessonDto | null>(null);
  const [draggingSectionId, setDraggingSectionId] = useState<string | null>(null);
  const [draggingLessonId, setDraggingLessonId] = useState<string | null>(null);
  const [dragOverSectionId, setDragOverSectionId] = useState<string | null>(null);
  const [dragOverLessonId, setDragOverLessonId] = useState<string | null>(null);

  const loadCurriculum = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getCurriculum(courseId!);
      setSections(data.sections);
      setDirty(false);
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Curriculum could not be loaded.');
    } finally {
      setLoading(false);
    }
  }, [courseId]);

  useEffect(() => {
    if (!courseId) return;
    (async () => {
      await loadCurriculum();
    })();
  }, [courseId, loadCurriculum]);

  const handleSave = async () => {
    setSaving(true);
    setError(null);
    setMessage(null);
    try {
      // Reorder sections
      const sectionOrder = sections.map((s) => s.id);
      await reorderSections(courseId!, sectionOrder);

      // Reorder lessons within each section and handle moves
      for (const section of sections) {
        const lessonOrder = section.lessons.map((l) => l.id);
        await reorderLessons(lessonOrder);
      }

      await validateCurriculum(courseId!);
      setDirty(false);
      setMessage('Curriculum saved successfully.');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Curriculum could not be saved.');
    } finally {
      setSaving(false);
    }
  };

  const handleAddSection = () => {
    setEditingSection(null);
    setOpenSectionId('new');
  };

  const handleEditSection = (section: SectionDto) => {
    setEditingSection(section);
    setOpenSectionId(section.id);
  };

  const handleSaveSection = async (payload: CreateSectionRequest | UpdateSectionRequest) => {
    try {
      if (editingSection) {
        await updateSection(editingSection.id, payload as UpdateSectionRequest);
      } else {
        await createSection(payload as CreateSectionRequest);
      }
      setOpenSectionId(null);
      setEditingSection(null);
      setDirty(true);
      await loadCurriculum();
      setMessage('Section saved.');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Section could not be saved.');
    }
  };

  const handleDeleteSection = async (sectionId: string) => {
    if (!window.confirm('Delete this section and all its lessons?')) return;
    try {
      await deleteSection(sectionId);
      setDirty(true);
      await loadCurriculum();
      setMessage('Section deleted.');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Section could not be deleted.');
    }
  };

  const handleAddLesson = (sectionId: string) => {
    setEditingLesson(null);
    setOpenLessonId(`new-${sectionId}`);
  };

  const handleEditLesson = (lesson: LessonDto) => {
    setEditingLesson(lesson);
    setOpenLessonId(lesson.id);
  };

  const handleSaveLesson = async (payload: CreateLessonRequest | UpdateLessonRequest) => {
    try {
      if (editingLesson) {
        await updateLesson(editingLesson.id, payload as UpdateLessonRequest);
      } else {
        await createLesson(payload as CreateLessonRequest);
      }
      setOpenLessonId(null);
      setEditingLesson(null);
      setDirty(true);
      await loadCurriculum();
      setMessage('Lesson saved.');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Lesson could not be saved.');
    }
  };

  const handleDeleteLesson = async (lessonId: string) => {
    if (!window.confirm('Delete this lesson?')) return;
    try {
      await deleteLesson(lessonId);
      setDirty(true);
      await loadCurriculum();
      setMessage('Lesson deleted.');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Lesson could not be deleted.');
    }
  };

  const handleDuplicateSection = async (sectionId: string) => {
    try {
      await duplicateSection(sectionId);
      setDirty(true);
      await loadCurriculum();
      setMessage('Section duplicated.');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Section could not be duplicated.');
    }
  };

  const handleDuplicateLesson = async (lessonId: string) => {
    try {
      await duplicateLesson(lessonId);
      setDirty(true);
      await loadCurriculum();
      setMessage('Lesson duplicated.');
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Lesson could not be duplicated.');
    }
  };

  // Drag and drop handlers
  const onSectionDragStart = (id: string) => {
    setDraggingSectionId(id);
  };

  const onSectionDragOver = (e: React.DragEvent, targetId: string) => {
    e.preventDefault();
    setDragOverSectionId(targetId);
  };

  const onSectionDragEnd = () => {
    setDraggingSectionId(null);
    setDragOverSectionId(null);
  };

  const onSectionDrop = async (targetId: string) => {
    if (!draggingSectionId || draggingSectionId === targetId) {
      setDraggingSectionId(null);
      setDragOverSectionId(null);
      return;
    }
    const draggingIndex = sections.findIndex((s) => s.id === draggingSectionId);
    const targetIndex = sections.findIndex((s) => s.id === targetId);
    if (draggingIndex === -1 || targetIndex === -1) {
      setDraggingSectionId(null);
      setDragOverSectionId(null);
      return;
    }
    const newSections = [...sections];
    const [removed] = newSections.splice(draggingIndex, 1);
    newSections.splice(targetIndex, 0, removed);
    setSections(newSections);
    setDirty(true);
    setDraggingSectionId(null);
    setDragOverSectionId(null);
  };

  const onLessonDragStart = (id: string) => {
    setDraggingLessonId(id);
  };

  const onLessonDragOver = (e: React.DragEvent, targetId: string) => {
    e.preventDefault();
    setDragOverLessonId(targetId);
  };

  const onLessonDragEnd = () => {
    setDraggingLessonId(null);
    setDragOverLessonId(null);
  };

  const onLessonDrop = async (targetSectionId: string, targetLessonId: string) => {
    if (!draggingLessonId) {
      setDraggingLessonId(null);
      setDragOverLessonId(null);
      return;
    }

    const sourceSection = sections.find((s) => s.lessons.some((l) => l.id === draggingLessonId));
    const targetSection = sections.find((s) => s.id === targetSectionId);
    if (!sourceSection || !targetSection) {
      setDraggingLessonId(null);
      setDragOverLessonId(null);
      return;
    }

    const lessonIndex = sourceSection.lessons.findIndex((l) => l.id === draggingLessonId);
    const [lesson] = sourceSection.lessons.splice(lessonIndex, 1);

    if (sourceSection.id === targetSection.id) {
      const targetIndex = targetSection.lessons.findIndex((l) => l.id === targetLessonId);
      if (targetIndex !== -1) {
        targetSection.lessons.splice(targetIndex, 0, lesson);
      }
    } else {
      const targetIndex = targetSection.lessons.findIndex((l) => l.id === targetLessonId);
      if (targetIndex !== -1) {
        targetSection.lessons.splice(targetIndex, 0, lesson);
      } else {
        targetSection.lessons.push(lesson);
      }
    }

    setSections([...sections]);
    setDirty(true);
    setDraggingLessonId(null);
    setDragOverLessonId(null);
  };

  if (loading) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Curriculum Builder</div>
        <h1>Loading curriculum…</h1>
      </section>
    );
  }

  if (error) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">Curriculum Builder</div>
        <h1>Error</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error}</div>
        <button className="button button-primary" onClick={loadCurriculum}>Try again</button>
      </section>
    );
  }

  return (
    <section className="dashboard-page curriculum-builder-page">
      <div className="eyebrow">Curriculum Builder</div>
      <h1>Course Curriculum</h1>

      <div className="curriculum-toolbar">
        <button
          className="button button-primary"
          disabled={!dirty || saving}
          onClick={handleSave}
        >
          {saving ? 'Saving…' : 'Save Curriculum'}
        </button>
        <button className="button button-outline" onClick={handleAddSection}>
          + Add Section
        </button>
        {dirty && <span className="dirty-indicator">Unsaved changes</span>}
      </div>

      {message && <div className="account-action-result is-success" role="status">{message}</div>}
      {error && <div className="catalog-error catalog-error-panel" role="alert">{error}</div>}

      <div className="curriculum-canvas">
        {sections.map((section) => (
          <section
            key={section.id}
            className={`curriculum-section ${draggingSectionId === section.id ? 'dragging' : ''} ${dragOverSectionId === section.id ? 'drag-over' : ''}`}
            onDragStart={() => onSectionDragStart(section.id)}
            onDragOver={(e) => onSectionDragOver(e, section.id)}
            onDragEnd={onSectionDragEnd}
            onDrop={() => onSectionDrop(section.id)}
          >
            <div className="curriculum-section-header">
              <span className="drag-handle" role="button" aria-label="Drag section" tabIndex={0}>
                ⋮⋮
              </span>
              <div className="section-title-controls">
                <input
                  className="section-title-input"
                  value={section.title}
                  onChange={(e) => {
                    setSections(
                      sections.map((s) =>
                        s.id === section.id ? { ...s, title: e.target.value } : s
                      )
                    );
                    setDirty(true);
                  }}
                />
                <button
                  className="button button-outline"
                  onClick={() => handleEditSection(section)}
                >
                  Edit
                </button>
                <button
                  className="button button-outline"
                  onClick={() => handleDuplicateSection(section.id)}
                >
                  Duplicate
                </button>
                <button
                  className="button button-outline text-link-danger"
                  onClick={() => handleDeleteSection(section.id)}
                >
                  Delete
                </button>
              </div>
            </div>

            <div className="curriculum-section-body">
              <div className="lessons-list">
                {section.lessons.map((lesson) => (
                  <div
                    key={lesson.id}
                    className={`curriculum-lesson ${draggingLessonId === lesson.id ? 'dragging' : ''} ${dragOverLessonId === lesson.id ? 'drag-over' : ''}`}
                    onDragStart={() => onLessonDragStart(lesson.id)}
                    onDragOver={(e) => onLessonDragOver(e, lesson.id)}
                    onDragEnd={onLessonDragEnd}
                    onDrop={() => onLessonDrop(section.id, lesson.id)}
                  >
                    <span className="drag-handle" role="button" aria-label="Drag lesson" tabIndex={0}>
                      ⋮⋮
                    </span>
                    <div className="lesson-info">
                      <div className="lesson-title">{lesson.title}</div>
                      <div className="lesson-meta">
                        <span className="lesson-type">{LESSON_TYPE_LABELS[lesson.lessonType] ?? lesson.lessonType}</span>
                        <span className="lesson-duration">{lesson.durationMinutes} min</span>
                        {lesson.isFreePreview && <span className="lesson-free-preview">Free Preview</span>}
                        {!lesson.isRequired && <span className="lesson-optional">Optional</span>}
                      </div>
                    </div>
                    <div className="lesson-actions">
                      <button
                        className="button button-outline"
                        onClick={() => handleEditLesson(lesson)}
                      >
                        Edit
                      </button>
                      <button
                        className="button button-outline"
                        onClick={() => handleDuplicateLesson(lesson.id)}
                      >
                        Duplicate
                      </button>
                      <button
                        className="button button-outline text-link-danger"
                        onClick={() => handleDeleteLesson(lesson.id)}
                      >
                        Delete
                      </button>
                    </div>
                  </div>
                ))}
                {section.lessons.length === 0 && (
                  <div className="lessons-empty">No lessons yet. Add your first lesson.</div>
                )}
                <button
                  className="button button-outline add-lesson-btn"
                  onClick={() => handleAddLesson(section.id)}
                >
                  + Add Lesson
                </button>
              </div>
            </div>
          </section>
        ))}
        {sections.length === 0 && (
          <div className="curriculum-empty">
            <p>No sections yet. Add your first section to start building the curriculum.</p>
          </div>
        )}
      </div>

      {/* Section Edit Modal */}
      {openSectionId && (
        <div className="modal-overlay" onClick={() => setOpenSectionId(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>{editingSection ? 'Edit Section' : 'Add Section'}</h3>
            <form
              onSubmit={(e) => {
                e.preventDefault();
                const formData = new FormData(e.currentTarget);
                handleSaveSection({
                  title: formData.get('title') as string,
                  description: formData.get('description') as string,
                  learningObjectives: formData.getAll('learningObjectives').filter(Boolean),
                  isAvailable: formData.get('isAvailable') === 'on',
                } as CreateSectionRequest);
              }}
              className="modal-form"
            >
              <div className="form-field">
                <label>Title</label>
                <input
                  name="title"
                  required
                  defaultValue={editingSection?.title ?? ''}
                />
              </div>
              <div className="form-field">
                <label>Description</label>
                <textarea name="description" defaultValue={editingSection?.description ?? ''} />
              </div>
              <div className="form-field">
                <label>Learning Objectives (comma-separated)</label>
                <input
                  name="learningObjectives"
                  defaultValue={editingSection?.learningObjectives.join(', ') ?? ''}
                />
              </div>
              <div className="form-field">
                <label>
                  <input name="isAvailable" type="checkbox" defaultChecked={editingSection?.isAvailable ?? true} />
                  Available to students
                </label>
              </div>
              <div className="modal-actions">
                <button type="button" className="button button-outline" onClick={() => setOpenSectionId(null)}>
                  Cancel
                </button>
                <button type="submit" className="button button-primary">
                  Save Section
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Lesson Edit Modal */}
      {openLessonId && (
        <div className="modal-overlay" onClick={() => setOpenLessonId(null)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3>{editingLesson ? 'Edit Lesson' : 'Add Lesson'}</h3>
            <form
              onSubmit={(e) => {
                e.preventDefault();
                const formData = new FormData(e.currentTarget);
                const sectionId = openLessonId!.replace('new-', '');
                handleSaveLesson({
                  sectionId,
                  title: formData.get('title') as string,
                  description: formData.get('description') as string,
                  content: formData.get('content') as string,
                  videoUrl: formData.get('videoUrl') as string,
                  externalUrl: formData.get('externalUrl') as string,
                  resourceUrl: formData.get('resourceUrl') as string,
                  lessonType: formData.get('lessonType') as string,
                  isFreePreview: formData.get('isFreePreview') === 'on',
                  isRequired: formData.get('isRequired') === 'on',
                  durationMinutes: parseInt(formData.get('durationMinutes') as string) || 0,
                } as CreateLessonRequest);
              }}
              className="modal-form"
            >
              <div className="form-field">
                <label>Title</label>
                <input name="title" required defaultValue={editingLesson?.title ?? ''} />
              </div>
              <div className="form-field">
                <label>Description</label>
                <textarea name="description" defaultValue={editingLesson?.description ?? ''} />
              </div>
              <div className="form-field">
                <label>Content</label>
                <textarea name="content" defaultValue={editingLesson?.content ?? ''} />
              </div>
              <div className="form-field">
                <label>Lesson Type</label>
                <select name="lessonType" defaultValue={editingLesson?.lessonType ?? 'TextLesson'}>
                  {LESSON_TYPES.map((t) => (
                    <option key={t.value} value={t.value}>
                      {t.label}
                    </option>
                  ))}
                </select>
              </div>
              <div className="form-grid">
                <div className="form-field">
                  <label>Duration (minutes)</label>
                  <input
                    name="durationMinutes"
                    type="number"
                    min="0"
                    defaultValue={editingLesson?.durationMinutes ?? 0}
                  />
                </div>
                <div className="form-field">
                  <label>
                    <input name="isFreePreview" type="checkbox" defaultChecked={editingLesson?.isFreePreview ?? false} />
                    Free Preview
                  </label>
                </div>
                <div className="form-field">
                  <label>
                    <input name="isRequired" type="checkbox" defaultChecked={editingLesson?.isRequired ?? true} />
                    Required
                  </label>
                </div>
              </div>
              <div className="modal-actions">
                <button type="button" className="button button-outline" onClick={() => setOpenLessonId(null)}>
                  Cancel
                </button>
                <button type="submit" className="button button-primary">
                  Save Lesson
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </section>
  );
}

