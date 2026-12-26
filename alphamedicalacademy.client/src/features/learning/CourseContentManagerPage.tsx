import { useEffect, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { formatDuration } from '../catalog/formatters';
import { AssignmentManager } from './AssignmentManager';
import { VideoManager } from './VideoManager';

interface ManagedLesson {
  id: string;
  title: string;
  description: string;
  content: string | null;
  videoUrl: string | null;
  durationMinutes: number;
  position: number;
}

interface ManagedSection {
  id: string;
  title: string;
  description: string;
  position: number;
  lessons: ManagedLesson[];
}

export function CourseContentManagerPage() {
  const { courseId = '' } = useParams();
  const [sectionLoad, setSectionLoad] = useState<{ courseId: string; sections?: ManagedSection[]; error?: string } | null>(null);
  const [refresh, setRefresh] = useState(0);
  const [mutation, setMutation] = useState<{ key: string; error?: string } | null>(null);
  const [editingSectionId, setEditingSectionId] = useState<string | null>(null);
  const [editingLessonId, setEditingLessonId] = useState<string | null>(null);
  const currentLoad = sectionLoad?.courseId === courseId ? sectionLoad : null;

  useEffect(() => {
    let active = true;
    apiRequest<ManagedSection[]>(`/admin/catalog/courses/${encodeURIComponent(courseId)}/sections`)
      .then((sections) => { if (active) setSectionLoad({ courseId, sections }); })
      .catch((requestError: unknown) => {
        if (!active) return;
        setSectionLoad({ courseId, error: messageFor(requestError) });
      });
    return () => { active = false; };
  }, [courseId, refresh]);

  async function createSection(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    await mutate('new-section', `/admin/catalog/courses/${courseId}/sections`, 'POST', {
      title: String(data.get('title') ?? ''),
      description: String(data.get('description') ?? '')
    }, form);
  }

  async function createLesson(event: FormEvent<HTMLFormElement>, sectionId: string) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    await mutate(`new-lesson-${sectionId}`, `/admin/catalog/courses/${courseId}/sections/${sectionId}/lessons`, 'POST', {
      title: String(data.get('title') ?? ''),
      description: String(data.get('description') ?? ''),
      content: String(data.get('content') ?? '') || null,
      videoUrl: String(data.get('videoUrl') ?? '') || null,
      durationMinutes: Number(data.get('durationMinutes'))
    }, form);
  }

  async function updateSection(event: FormEvent<HTMLFormElement>, sectionId: string) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    if (await mutate(`edit-section-${sectionId}`, `/admin/catalog/courses/${courseId}/sections/${sectionId}`, 'PUT', {
      title: String(data.get('title') ?? ''),
      description: String(data.get('description') ?? '')
    }, form)) setEditingSectionId(null);
  }

  async function updateLesson(event: FormEvent<HTMLFormElement>, sectionId: string, lessonId: string) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    if (await mutate(`edit-lesson-${lessonId}`, `/admin/catalog/courses/${courseId}/sections/${sectionId}/lessons/${lessonId}`, 'PUT', {
      title: String(data.get('title') ?? ''),
      description: String(data.get('description') ?? ''),
      content: String(data.get('content') ?? '') || null,
      videoUrl: String(data.get('videoUrl') ?? '') || null,
      durationMinutes: Number(data.get('durationMinutes'))
    }, form)) setEditingLessonId(null);
  }

  async function deleteItem(key: string, path: string, label: string) {
    if (!window.confirm(`Delete ${label}? This cannot be undone.`)) return;
    await mutate(key, path, 'DELETE');
  }

  async function mutate(key: string, path: string, method: 'POST' | 'PUT' | 'DELETE', body?: object, form?: HTMLFormElement): Promise<boolean> {
    setMutation({ key });
    try {
      await apiRequest<unknown>(path, { method, ...(body ? { body: JSON.stringify(body) } : {}) });
      form?.reset();
      setMutation({ key: '' });
      setRefresh((count) => count + 1);
      return true;
    } catch (requestError: unknown) {
      setMutation({ key, error: messageFor(requestError) });
      return false;
    }
  }

  return (
    <section className="content-manager-page">
      <Link className="back-link" to="/student"><ArrowLeft size={16} aria-hidden="true" /> My learning</Link>
      <div className="eyebrow">Instructor workspace</div>
      <h1>Course content</h1>
      <p className="content-manager-intro">Organize the course into sections and create lessons with written material or links to externally hosted video. Content is editable while the course is a draft or has been returned for revision.</p>
      {currentLoad === null ? <div className="catalog-loading" role="status">Loading course structure…</div> : currentLoad.error ? (
        <div className="catalog-error catalog-error-panel" role="alert"><strong>Course content could not be loaded.</strong><span>{currentLoad.error}</span></div>
      ) : (
        <>
          {mutation?.error && <p className="catalog-error content-manager-error" role="alert">{mutation.error}</p>}
          {currentLoad.sections?.map((section) => (
            <section className="content-manager-section" key={section.id}>
              <div className="content-manager-section-heading"><div><span className="eyebrow">Section {section.position + 1}</span><h2>{section.title}</h2><p>{section.description}</p></div><div className="content-manager-actions"><button className="filter-clear" disabled={Boolean(mutation?.key)} onClick={() => setEditingSectionId(editingSectionId === section.id ? null : section.id)} type="button">{editingSectionId === section.id ? 'Cancel' : 'Edit section'}</button><button className="filter-clear" disabled={Boolean(mutation?.key)} onClick={() => deleteItem(`delete-section-${section.id}`, `/admin/catalog/courses/${courseId}/sections/${section.id}`, `section “${section.title}”`)} type="button">Delete section</button></div></div>
              {editingSectionId === section.id && <form className="content-manager-form lesson-create-form" onSubmit={(event) => updateSection(event, section.id)}><label className="filter-control"><span>Section title</span><input defaultValue={section.title} maxLength={160} minLength={2} name="title" required /></label><label className="filter-control"><span>Description</span><textarea defaultValue={section.description} maxLength={2000} name="description" rows={3} /></label><button className="button button-outline" disabled={Boolean(mutation?.key)} type="submit">Save section</button></form>}
              {section.lessons.map((lesson) => (
                <article className="content-manager-lesson" key={lesson.id}>
                  {editingLessonId === lesson.id ? <form className="content-manager-form lesson-create-form" onSubmit={(event) => updateLesson(event, section.id, lesson.id)}><label className="filter-control"><span>Lesson title</span><input defaultValue={lesson.title} maxLength={180} minLength={2} name="title" required /></label><label className="filter-control"><span>Description</span><input defaultValue={lesson.description} maxLength={2000} name="description" /></label><label className="filter-control"><span>Lesson text</span><textarea defaultValue={lesson.content ?? ''} maxLength={20000} name="content" rows={5} /></label><label className="filter-control"><span>Video URL (HTTP or HTTPS)</span><input defaultValue={lesson.videoUrl ?? ''} maxLength={2048} name="videoUrl" type="url" /></label><label className="filter-control"><span>Duration in minutes</span><input defaultValue={lesson.durationMinutes} max={600} min={1} name="durationMinutes" required type="number" /></label><div className="content-manager-actions"><button className="button button-outline" disabled={Boolean(mutation?.key)} type="submit">Save lesson</button><button className="filter-clear" onClick={() => setEditingLessonId(null)} type="button">Cancel</button></div></form> : <><div><strong>{lesson.title}</strong><p>{lesson.description || 'No description'}</p><small>{formatDuration(lesson.durationMinutes)}{lesson.videoUrl ? ' · Video link' : ''}{lesson.content ? ' · Written material' : ''}</small></div><div className="content-manager-actions"><button className="filter-clear" disabled={Boolean(mutation?.key)} onClick={() => setEditingLessonId(lesson.id)} type="button">Edit</button><button className="filter-clear" disabled={Boolean(mutation?.key)} onClick={() => deleteItem(`delete-lesson-${lesson.id}`, `/admin/catalog/courses/${courseId}/sections/${section.id}/lessons/${lesson.id}`, `lesson “${lesson.title}”`)} type="button">Delete</button></div></>}
                  <VideoManager courseId={courseId} sectionId={section.id} lessonId={lesson.id} />
                  <AssessmentEditor lessonId={lesson.id} />
                </article>
                ))}
              <form className="content-manager-form lesson-create-form" onSubmit={(event) => createLesson(event, section.id)}>
                <h3>Add a lesson</h3>
                <label className="filter-control"><span>Lesson title</span><input maxLength={180} minLength={2} name="title" required /></label>
                <label className="filter-control"><span>Short description</span><input maxLength={2000} name="description" /></label>
                <label className="filter-control"><span>Lesson text</span><textarea maxLength={20000} name="content" rows={5} /></label>
                <label className="filter-control"><span>Video URL (HTTP or HTTPS)</span><input maxLength={2048} name="videoUrl" type="url" /></label>
                <label className="filter-control"><span>Duration in minutes</span><input max={600} min={1} name="durationMinutes" required type="number" defaultValue={10} /></label>
                <button className="button button-outline" disabled={Boolean(mutation?.key)} type="submit">{mutation?.key === `new-lesson-${section.id}` ? 'Adding lesson…' : 'Add lesson'}</button>
              </form>
            </section>
          ))}
          <form className="content-manager-form" onSubmit={createSection}>
            <div className="eyebrow">Course structure</div><h2>Add a section</h2>
            <label className="filter-control"><span>Section title</span><input maxLength={160} minLength={2} name="title" required /></label>
            <label className="filter-control"><span>Description</span><textarea maxLength={2000} name="description" rows={3} /></label>
            <button className="button button-primary" disabled={Boolean(mutation?.key)} type="submit">{mutation?.key === 'new-section' ? 'Adding section…' : 'Add section'}</button>
          </form>
          <AssignmentManager courseId={courseId} />
          <p className="content-manager-note">Section and lesson order follows creation order. Editing course content is locked after approval; ask an academic manager to return an approved course for revision.</p>
        </>
      )}
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The course content request failed.';
}

interface AssessmentOptionDraft {
  text: string;
  isCorrect: boolean;
}

interface AssessmentQuestionDraft {
  key: string;
  prompt: string;
  options: AssessmentOptionDraft[];
}

interface ManagedAssessment {
  title: string;
  passingScorePercent: number;
  questions: { prompt: string; options: { text: string; isCorrect: boolean }[] }[];
}

function blankQuestion(): AssessmentQuestionDraft {
  return { key: `${Date.now()}-${Math.random()}`, prompt: '', options: [{ text: '', isCorrect: true }, { text: '', isCorrect: false }] };
}

function toQuestionDrafts(assessment: ManagedAssessment | null): AssessmentQuestionDraft[] {
  return assessment?.questions.map((question) => ({
    key: `${Date.now()}-${Math.random()}`,
    prompt: question.prompt,
    options: question.options.map((option) => ({ ...option }))
  })) ?? [blankQuestion()];
}

function AssessmentEditor({ lessonId }: { lessonId: string }) {
  const [loaded, setLoaded] = useState(false);
  const [assessment, setAssessment] = useState<ManagedAssessment | null>(null);
  const [editing, setEditing] = useState(false);
  const [title, setTitle] = useState('Lesson knowledge check');
  const [passingScorePercent, setPassingScorePercent] = useState(70);
  const [questions, setQuestions] = useState<AssessmentQuestionDraft[]>([blankQuestion()]);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    let active = true;
    apiRequest<ManagedAssessment | undefined>(`/admin/catalog/lessons/${encodeURIComponent(lessonId)}/assessment`)
      .then((result) => {
        if (!active) return;
        const existing = result ?? null;
        setAssessment(existing);
        if (existing) {
          setTitle(existing.title);
          setPassingScorePercent(existing.passingScorePercent);
          setQuestions(toQuestionDrafts(existing));
        }
        setLoaded(true);
      })
      .catch((loadError: unknown) => {
        if (active) {
          setError(messageFor(loadError));
          setLoaded(true);
        }
      });
    return () => { active = false; };
  }, [lessonId]);

  function updateQuestion(index: number, update: (question: AssessmentQuestionDraft) => AssessmentQuestionDraft) {
    setQuestions((current) => current.map((question, questionIndex) => questionIndex === index ? update(question) : question));
  }

  async function saveAssessment(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const requestQuestions = questions.map((question) => ({
      prompt: question.prompt,
      options: question.options.filter((option) => option.text.trim()).map((option) => ({ ...option, text: option.text.trim() }))
    }));
    if (requestQuestions.some((question) => !question.prompt.trim() || question.options.length < 2 || question.options.filter((option) => option.isCorrect).length !== 1)) {
      setError('Each question needs a prompt, at least two options, and exactly one correct option.');
      return;
    }

    setSaving(true);
    setError(null);
    try {
      await apiRequest<void>(`/admin/catalog/lessons/${encodeURIComponent(lessonId)}/assessment`, {
        method: 'PUT',
        body: JSON.stringify({ title, passingScorePercent, questions: requestQuestions })
      });
      setAssessment({ title, passingScorePercent, questions: requestQuestions });
      setEditing(false);
    } catch (saveError: unknown) {
      setError(messageFor(saveError));
    } finally {
      setSaving(false);
    }
  }

  async function deleteAssessment() {
    if (!window.confirm('Delete this assessment? Submitted attempts prevent deletion.')) return;
    setSaving(true);
    setError(null);
    try {
      await apiRequest<void>(`/admin/catalog/lessons/${encodeURIComponent(lessonId)}/assessment`, { method: 'DELETE' });
      setAssessment(null);
      setTitle('Lesson knowledge check');
      setQuestions([blankQuestion()]);
    } catch (deleteError: unknown) {
      setError(messageFor(deleteError));
    } finally {
      setSaving(false);
    }
  }

  if (!loaded) return <p className="assessment-editor-hint" role="status">Loading assessment…</p>;

  return (
    <div className="assessment-editor">
      {error && <p className="catalog-error" role="alert">{error}</p>}
      {!editing ? (
        <div className="assessment-editor-summary">
          <span>{assessment ? `Assessment: ${assessment.title} · ${assessment.questions.length} question${assessment.questions.length === 1 ? '' : 's'}` : 'No assessment for this lesson yet.'}</span>
          <div className="content-manager-actions">
            <button className="filter-clear" disabled={saving} onClick={() => { setError(null); setEditing(true); }} type="button">{assessment ? 'Edit assessment' : 'Add assessment'}</button>
            {assessment && <button className="filter-clear" disabled={saving} onClick={deleteAssessment} type="button">Delete assessment</button>}
          </div>
        </div>
      ) : (
        <form className="assessment-editor-form" onSubmit={saveAssessment}>
          <div className="eyebrow">Lesson assessment</div>
          <label className="filter-control"><span>Assessment title</span><input maxLength={180} minLength={2} onChange={(event) => setTitle(event.target.value)} required value={title} /></label>
          <label className="filter-control"><span>Passing score (%)</span><input max={100} min={1} onChange={(event) => setPassingScorePercent(Number(event.target.value))} required type="number" value={passingScorePercent} /></label>
          {questions.map((question, questionIndex) => (
            <fieldset className="assessment-editor-question" key={question.key}>
              <legend>Question {questionIndex + 1}</legend>
              <label className="filter-control"><span>Question prompt</span><textarea maxLength={1000} minLength={2} onChange={(event) => updateQuestion(questionIndex, (current) => ({ ...current, prompt: event.target.value }))} required rows={2} value={question.prompt} /></label>
              {question.options.map((option, optionIndex) => (
                <div className="assessment-editor-option" key={optionIndex}>
                  <label className="filter-control"><span>Option {optionIndex + 1}</span><input maxLength={500} onChange={(event) => updateQuestion(questionIndex, (current) => ({ ...current, options: current.options.map((item, index) => index === optionIndex ? { ...item, text: event.target.value } : item) }))} required={optionIndex < 2} value={option.text} /></label>
                  <label className="assessment-correct-choice"><input checked={option.isCorrect} name={`correct-${question.key}`} onChange={() => updateQuestion(questionIndex, (current) => ({ ...current, options: current.options.map((item, index) => ({ ...item, isCorrect: index === optionIndex })) }))} type="radio" /><span>Correct</span></label>
                  {question.options.length > 2 && <button aria-label={`Remove option ${optionIndex + 1}`} className="filter-clear" onClick={() => updateQuestion(questionIndex, (current) => {
                    const remaining = current.options.filter((_, index) => index !== optionIndex);
                    if (!remaining.some((item) => item.isCorrect)) remaining[0] = { ...remaining[0], isCorrect: true };
                    return { ...current, options: remaining };
                  })} type="button">Remove</button>}
                </div>
              ))}
              {question.options.length < 6 && <button className="filter-clear" onClick={() => updateQuestion(questionIndex, (current) => ({ ...current, options: [...current.options, { text: '', isCorrect: false }] }))} type="button">Add option</button>}
              {questions.length > 1 && <button className="filter-clear" onClick={() => setQuestions((current) => current.filter((_, index) => index !== questionIndex))} type="button">Remove question</button>}
            </fieldset>
          ))}
          {questions.length < 30 && <button className="filter-clear" onClick={() => setQuestions((current) => [...current, blankQuestion()])} type="button">Add question</button>}
          <div className="content-manager-actions"><button className="button button-primary" disabled={saving} type="submit">{saving ? 'Saving…' : 'Save assessment'}</button><button className="filter-clear" disabled={saving} onClick={() => { setError(null); setEditing(false); }} type="button">Cancel</button></div>
          {assessment && <p className="assessment-editor-hint">Assessments are locked after a learner submits an attempt so that saved scores remain valid.</p>}
        </form>
      )}
    </div>
  );
}
