import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import type { CourseCategory, Department, PagedResult } from '../catalog/types';

interface ManagedCourse {
  id: string;
  title: string;
  slug: string;
  status: string;
  department: string;
  category: string;
  updatedAtUtc: string;
}

export function InstructorCoursesPage() {
  const [lookups, setLookups] = useState<{ departments: Department[]; categories: CourseCategory[] } | null>(null);
  const [lookupError, setLookupError] = useState<string | null>(null);
  const [courseLoad, setCourseLoad] = useState<{ courses?: ManagedCourse[]; error?: string } | null>(null);
  const [refresh, setRefresh] = useState(0);
  const [formError, setFormError] = useState<string | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const [submittingCourseId, setSubmittingCourseId] = useState<string | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    Promise.all([apiRequest<Department[]>('/departments'), apiRequest<CourseCategory[]>('/categories')])
      .then(([departments, categories]) => { if (active) setLookups({ departments, categories }); })
      .catch((error: unknown) => { if (active) setLookupError(messageFor(error)); });
    return () => { active = false; };
  }, []);

  useEffect(() => {
    let active = true;
    apiRequest<PagedResult<ManagedCourse>>('/admin/catalog/courses?page=1&pageSize=100')
      .then((result) => { if (active) setCourseLoad({ courses: result.items }); })
      .catch((error: unknown) => { if (active) setCourseLoad({ error: messageFor(error) }); });
    return () => { active = false; };
  }, [refresh]);

  async function createCourse(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    const learningObjectives = String(data.get('learningObjectives') ?? '').split('\n').map((item) => item.trim()).filter(Boolean);
    if (learningObjectives.length === 0) {
      setFormError('Add at least one learning objective, one per line.');
      return;
    }

    setIsSaving(true);
    setFormError(null);
    try {
      await apiRequest<unknown>('/admin/catalog/courses', {
        method: 'POST',
        body: JSON.stringify({
          title: String(data.get('title') ?? ''),
          slug: String(data.get('slug') ?? ''),
          shortDescription: String(data.get('shortDescription') ?? ''),
          fullDescription: String(data.get('fullDescription') ?? ''),
          thumbnailUrl: String(data.get('thumbnailUrl') ?? '') || null,
          promotionalVideoUrl: String(data.get('promotionalVideoUrl') ?? '') || null,
          departmentId: String(data.get('departmentId') ?? ''),
          categoryId: String(data.get('categoryId') ?? ''),
          difficulty: String(data.get('difficulty') ?? 'Beginner'),
          language: String(data.get('language') ?? 'en'),
          durationMinutes: Number(data.get('durationMinutes')),
          price: Number(data.get('price')),
          discountPrice: String(data.get('discountPrice') ?? '') ? Number(data.get('discountPrice')) : null,
          certificateAvailable: data.get('certificateAvailable') === 'on',
          learningObjectives
        })
      });
      form.reset();
      setRefresh((count) => count + 1);
    } catch (error: unknown) {
      setFormError(messageFor(error));
    } finally {
      setIsSaving(false);
    }
  }

  async function submitForReview(courseId: string) {
    setSubmittingCourseId(courseId);
    setActionError(null);
    try {
      await apiRequest<unknown>(`/admin/catalog/courses/${courseId}/submit`, { method: 'POST' });
      setRefresh((count) => count + 1);
    } catch (error: unknown) {
      setActionError(messageFor(error));
    } finally {
      setSubmittingCourseId(null);
    }
  }

  return (
    <section className="instructor-courses-page">
      <div className="eyebrow">Instructor workspace</div>
      <h1>Course studio</h1>
      <p className="content-manager-intro">Create a course draft, add its learning content, then submit it for academic review. Only approved courses can be published.</p>
      {courseLoad === null ? <div className="catalog-loading" role="status">Loading your courses…</div> : courseLoad.error ? <div className="catalog-error catalog-error-panel" role="alert"><strong>Your courses couldn’t be loaded.</strong><span>{courseLoad.error}</span></div> : (
        <section className="instructor-course-list" aria-label="Your courses">
          <h2>Your courses <span>{courseLoad.courses?.length ?? 0}</span></h2>
          {actionError && <p className="catalog-error" role="alert">{actionError}</p>}
          {courseLoad.courses?.length ? courseLoad.courses.map((course) => (
            <article className="instructor-course-row" key={course.id}>
              <div><h3>{course.title}</h3><p>{course.department} · {course.category}</p><span className={`course-status course-status-${course.status.toLowerCase()}`}>{course.status}</span></div>
              <div className="instructor-course-actions">
                <Link className="text-link" to={`/instructor/courses/${course.id}/analytics`}>View analytics <ArrowRight size={14} aria-hidden="true" /></Link>
                {course.status === 'Draft' || course.status === 'Rejected' ? <Link className="text-link" to={`/instructor/courses/${course.id}/content`}>Manage lessons <ArrowRight size={14} aria-hidden="true" /></Link> : null}
                {course.status === 'Draft' || course.status === 'Rejected' ? <button className="button button-outline" disabled={submittingCourseId === course.id} onClick={() => submitForReview(course.id)} type="button">{submittingCourseId === course.id ? 'Submitting…' : 'Submit for review'}</button> : null}
              </div>
            </article>
          )) : <p className="catalog-muted">You have not created any courses yet.</p>}
        </section>
      )}
      <section className="content-manager-form instructor-create-form">
        <div className="eyebrow">Course setup</div><h2>Create a course draft</h2>
        {lookupError ? <p className="catalog-error" role="alert">Course categories and departments could not be loaded: {lookupError}</p> : !lookups ? <p className="catalog-muted" role="status">Loading departments and categories…</p> : lookups.categories.length === 0 ? <p className="catalog-muted">An academic manager must add a course category before you can create a course.</p> : (
          <form onSubmit={createCourse}>
            {formError && <p className="catalog-error" role="alert">{formError}</p>}
            <label className="filter-control"><span>Course title</span><input maxLength={180} minLength={5} name="title" required /></label>
            <label className="filter-control"><span>URL slug (lowercase words separated by hyphens)</span><input maxLength={180} name="slug" pattern="[a-z0-9]+(-[a-z0-9]+)*" required /></label>
            <label className="filter-control"><span>Short description</span><textarea maxLength={500} minLength={20} name="shortDescription" required rows={3} /></label>
            <label className="filter-control"><span>Course description</span><textarea maxLength={10000} minLength={30} name="fullDescription" required rows={6} /></label>
            <label className="filter-control"><span>Department</span><select name="departmentId" required><option value="">Select a department</option>{lookups.departments.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
            <label className="filter-control"><span>Category</span><select name="categoryId" required><option value="">Select a category</option>{lookups.categories.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
            <label className="filter-control"><span>Difficulty</span><select defaultValue="Beginner" name="difficulty"><option value="Beginner">Beginner</option><option value="Intermediate">Intermediate</option><option value="Advanced">Advanced</option></select></label>
            <label className="filter-control"><span>Language code</span><input defaultValue="en" maxLength={10} minLength={2} name="language" required /></label>
            <label className="filter-control"><span>Estimated duration (minutes)</span><input defaultValue={60} max={100000} min={0} name="durationMinutes" required type="number" /></label>
            <label className="filter-control"><span>Price (USD)</span><input defaultValue={0} max={1000000} min={0} name="price" required step="0.01" type="number" /></label>
            <label className="filter-control"><span>Discount price (optional)</span><input max={1000000} min={0} name="discountPrice" step="0.01" type="number" /></label>
            <label className="filter-control"><span>Thumbnail URL (optional)</span><input maxLength={2048} name="thumbnailUrl" type="url" /></label>
            <label className="filter-control"><span>Promotional video URL (optional)</span><input maxLength={2048} name="promotionalVideoUrl" type="url" /></label>
            <label className="filter-control"><span>Learning objectives (one per line)</span><textarea maxLength={10000} name="learningObjectives" required rows={4} /></label>
            <label className="instructor-checkbox"><input name="certificateAvailable" type="checkbox" /> Certificate available</label>
            <button className="button button-primary" disabled={isSaving} type="submit">{isSaving ? 'Creating draft…' : 'Create draft'}</button>
          </form>
        )}
      </section>
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The course studio request failed.';
}
