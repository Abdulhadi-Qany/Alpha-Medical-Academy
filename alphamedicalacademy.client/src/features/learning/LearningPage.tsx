import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, ArrowRight, ArrowUpRight, Check, Circle, CheckCircle2 } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { formatDuration } from '../catalog/formatters';
import type { LearningCourse } from './types';
import { LessonAssessmentPanel } from './LessonAssessmentPanel';
import { CertificatePanel } from '../certificates/CertificatePanel';
import { CourseAssignmentsPanel } from './CourseAssignmentsPanel';
import { PremiumVideoPlayer } from './PremiumVideoPlayer';

export function LearningPage() {
  const { courseId = '' } = useParams();
  const [courseLoad, setCourseLoad] = useState<{ courseId: string; course?: LearningCourse; error?: string } | null>(null);
  const [activeLessonId, setActiveLessonId] = useState<string | null>(null);
  const [completingLessonId, setCompletingLessonId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);
  const [certificateStatusVersion, setCertificateStatusVersion] = useState(0);
  const currentLoad = courseLoad?.courseId === courseId ? courseLoad : null;
  const course = currentLoad?.course;

  useEffect(() => {
    let active = true;
    apiRequest<LearningCourse>(`/learning/courses/${encodeURIComponent(courseId)}`)
      .then((result) => { if (active) setCourseLoad({ courseId, course: result }); })
      .catch((requestError: unknown) => {
        if (!active) return;
        const message = requestError instanceof ApiError && requestError.status === 404
          ? 'This course is not available in your learning account.'
          : requestError instanceof Error ? requestError.message : 'Course lessons could not be loaded.';
        setCourseLoad({ courseId, error: message });
      });
    return () => { active = false; };
  }, [courseId]);

  async function completeLesson(lessonId: string) {
    setCompletingLessonId(lessonId);
    setActionError(null);
    try {
      await apiRequest<void>(`/learning/lessons/${encodeURIComponent(lessonId)}/complete`, { method: 'POST' });
      setCertificateStatusVersion((version) => version + 1);
      setCourseLoad((current) => {
        if (!current?.course || current.courseId !== courseId) return current;
        const alreadyComplete = current.course.sections.some((section) => section.lessons.some((lesson) => lesson.id === lessonId && lesson.isCompleted));
        return {
          ...current,
          course: {
            ...current.course,
            completedLessonCount: current.course.completedLessonCount + (alreadyComplete ? 0 : 1),
            sections: current.course.sections.map((section) => ({
              ...section,
              lessons: section.lessons.map((lesson) => lesson.id === lessonId ? { ...lesson, isCompleted: true } : lesson)
            }))
          }
        };
      });
    } catch (requestError: unknown) {
      setActionError(requestError instanceof Error ? requestError.message : 'Lesson progress could not be saved.');
    } finally {
      setCompletingLessonId(null);
    }
  }

  if (!currentLoad) return <div className="course-detail-state" role="status">Loading your lessons…</div>;
  if (!course) return (
    <section className="course-detail-state">
      <div className="eyebrow">Student learning</div>
      <h1>Course unavailable.</h1>
      <p>{currentLoad.error ?? 'This course could not be loaded.'}</p>
      <Link className="button button-primary" to="/student">Back to My learning</Link>
    </section>
  );

  const activeLesson = course.sections.flatMap((section) => section.lessons).find((lesson) => lesson.id === activeLessonId)
    ?? course.sections.flatMap((section) => section.lessons).find((lesson) => !lesson.isCompleted)
    ?? course.sections[0]?.lessons[0];
  const progressPercent = course.totalLessonCount === 0 ? 0 : Math.round(course.completedLessonCount / course.totalLessonCount * 100);
  const lessonOrder = course.sections.flatMap((section) => section.lessons);
  const activeLessonIndex = lessonOrder.findIndex((lesson) => lesson.id === activeLesson?.id);
  const previousLesson = activeLessonIndex > 0 ? lessonOrder[activeLessonIndex - 1] : null;
  const nextLesson = activeLessonIndex >= 0 && activeLessonIndex < lessonOrder.length - 1 ? lessonOrder[activeLessonIndex + 1] : null;

  return (
    <section className="learning-page">
      <Link className="back-link" to="/student"><ArrowLeft size={16} aria-hidden="true" /> My learning</Link>
      <header className="learning-header">
        <div className="eyebrow">Course workspace</div>
        <h1>{course.title}</h1>
        <div className="learning-progress-row"><span>{course.completedLessonCount} of {course.totalLessonCount} lessons complete</span><strong>{progressPercent}%</strong></div>
        <div className="learning-progress-track" role="progressbar" aria-label="Course progress" aria-valuemin={0} aria-valuemax={100} aria-valuenow={progressPercent}><span style={{ width: `${progressPercent}%` }} /></div>
        <Link className="button button-outline learning-discussion-link" to={`/student/courses/${course.id}/discussions`}>Join course discussions</Link>
      </header>
      <CertificatePanel courseId={course.id} key={`${course.id}-${certificateStatusVersion}`} />
      {actionError && <p className="catalog-error learning-action-error" role="alert">{actionError}</p>}
      <div className="learning-layout">
        <nav className="learning-outline" aria-label="Course lessons">
          <h2>Course outline</h2>
          {course.sections.length === 0 ? <p className="catalog-muted">Course lessons have not been added yet.</p> : course.sections.map((section) => (
            <section className="learning-section" key={section.id}>
              <h3>{section.title}</h3>
              {section.description && <p>{section.description}</p>}
              {section.lessons.map((lesson) => (
                <button aria-current={activeLesson?.id === lesson.id ? 'true' : undefined} className={`learning-lesson-link${activeLesson?.id === lesson.id ? ' is-active' : ''}`} key={lesson.id} onClick={() => setActiveLessonId(lesson.id)} type="button">
                  <span className={`lesson-check${lesson.isCompleted ? ' is-complete' : ''}`} aria-hidden="true">{lesson.isCompleted ? <Check size={15} /> : <Circle size={14} />}</span>
                  <span>{lesson.title}</span><small>{formatDuration(lesson.durationMinutes)}</small>
                </button>
              ))}
            </section>
          ))}
        </nav>
        <article className="learning-lesson-content">
          {activeLesson ? (
            <>
              <div className="eyebrow">Lesson</div>
              <h2>{activeLesson.title}</h2>
              {activeLesson.description && <p className="learning-lesson-description">{activeLesson.description}</p>}
              <PremiumVideoPlayer lessonId={activeLesson.id} onCompleted={() => setCertificateStatusVersion((version) => version + 1)} />
              {isSafeMediaUrl(activeLesson.videoUrl) && !activeLesson.videoUrl?.includes('/video') && <a className="learning-video-link" href={activeLesson.videoUrl} target="_blank" rel="noreferrer">Open external lesson video in a new tab <ArrowUpRight size={14} aria-hidden="true" /></a>}
              {activeLesson.content ? <div className="lesson-text-content">{activeLesson.content}</div> : !isSafeMediaUrl(activeLesson.videoUrl) && <div className="catalog-empty"><h3>Lesson material coming soon</h3><p>Your instructor has not added lesson content yet.</p></div>}
              <div className="lesson-navigation-row"><button className="button button-outline" disabled={!previousLesson} onClick={() => previousLesson && setActiveLessonId(previousLesson.id)} type="button"><ArrowLeft size={15} aria-hidden="true" /> Previous lesson</button><button className="button button-primary" disabled={!nextLesson} onClick={() => nextLesson && setActiveLessonId(nextLesson.id)} type="button">Next lesson <ArrowRight size={15} aria-hidden="true" /></button></div>
              <div className="lesson-completion-row">
                {activeLesson.isCompleted ? <span className="lesson-completed-label"><CheckCircle2 size={16} aria-hidden="true" /> Lesson completed</span> : <button className="button button-primary" disabled={completingLessonId === activeLesson.id} onClick={() => completeLesson(activeLesson.id)} type="button">{completingLessonId === activeLesson.id ? 'Saving progress…' : 'Mark lesson complete'}</button>}
              </div>
              <LessonAssessmentPanel key={activeLesson.id} lessonId={activeLesson.id} onAttemptSubmitted={() => setCertificateStatusVersion((version) => version + 1)} />
            </>
          ) : <div className="catalog-empty"><h3>Your course is ready</h3><p>Lessons will appear here as soon as the course author adds them.</p></div>}
        </article>
      </div>
      <CourseAssignmentsPanel courseId={course.id} />
    </section>
  );
}

function isSafeMediaUrl(value: string | null): value is string {
  if (!value) return false;
  try {
    const url = new URL(value);
    return url.protocol === 'https:' || url.protocol === 'http:';
  } catch {
    return false;
  }
}
