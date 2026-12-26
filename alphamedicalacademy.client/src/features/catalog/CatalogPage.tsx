import { useEffect, useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ArrowLeft, ArrowRight, Search, Sparkles } from 'lucide-react';
import { ApiError, apiRequest } from '../../services/api';
import { CourseCard } from './CourseCard';
import type { CourseCategory, CourseSummary, Department, PagedResult } from './types';

const pageSize = 9;

export function CatalogPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [departments, setDepartments] = useState<Department[]>([]);
  const [categories, setCategories] = useState<CourseCategory[]>([]);
  const [courseLoad, setCourseLoad] = useState<{ requestKey: string; courses?: PagedResult<CourseSummary>; error?: string } | null>(null);
  const [lookupError, setLookupError] = useState<string | null>(null);
  const [isLoadingLookups, setIsLoadingLookups] = useState(true);
  const [retryCount, setRetryCount] = useState(0);

  const page = Math.max(1, Number(searchParams.get('page')) || 1);
  const departmentId = searchParams.get('departmentId') ?? '';
  const categoryId = searchParams.get('categoryId') ?? '';
  const difficulty = searchParams.get('difficulty') ?? '';
  const sort = searchParams.get('sort') ?? 'newest';
  const language = searchParams.get('language') ?? '';
  const minimumPrice = searchParams.get('minimumPrice') ?? '';
  const maximumPrice = searchParams.get('maximumPrice') ?? '';
  const query = new URLSearchParams(searchParams);
  query.set('page', String(page));
  query.set('pageSize', String(pageSize));
  const requestUrl = `/courses?${query.toString()}`;
  const requestKey = `${requestUrl}#${retryCount}`;
  const loadedCourseRequest = courseLoad?.requestKey === requestKey ? courseLoad : null;
  const courses = loadedCourseRequest?.courses ?? null;
  const courseError = loadedCourseRequest?.error ?? null;
  const isLoadingCourses = loadedCourseRequest === null;

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<Department[]>('/departments'),
      apiRequest<CourseCategory[]>('/categories'),
    ]).then(([departmentData, categoryData]) => {
      if (!active) return;
      setDepartments(departmentData);
      setCategories(categoryData);
      setLookupError(null);
    }).catch((error: unknown) => {
      if (active) setLookupError(messageFor(error));
    }).finally(() => {
      if (active) setIsLoadingLookups(false);
    });
    return () => { active = false; };
  }, []);

  useEffect(() => {
    let active = true;
    apiRequest<PagedResult<CourseSummary>>(requestUrl)
      .then((result) => { if (active) setCourseLoad({ requestKey, courses: result }); })
      .catch((error: unknown) => { if (active) setCourseLoad({ requestKey, error: messageFor(error) }); });
    return () => { active = false; };
  }, [requestKey, requestUrl]);

  function updateFilter(key: string, value: string) {
    const next = new URLSearchParams(searchParams);
    if (value) next.set(key, value);
    else next.delete(key);
    if (key !== 'page') next.delete('page');
    setSearchParams(next);
  }

  function handleSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);
    updateFilter('search', String(formData.get('search') ?? '').trim());
  }

  return (
    <section className="catalog-page">
      <div className="catalog-hero">
        <div className="eyebrow">A considered education in healthcare</div>
        <h1>Find your next <em>course.</em></h1>
        <p>Explore learning opportunities shared by the Alpha Medical Academy community.</p>
        <Link className="text-link catalog-discover-link" to="/courses/discover">Explore discovery collections <ArrowRight size={14} aria-hidden="true" /></Link>
        <form className="catalog-search" key={searchParams.get('search') ?? ''} onSubmit={handleSearch}>
          <label className="sr-only" htmlFor="course-search">Search courses</label>
          <span aria-hidden="true"><Search size={16} /></span>
          <input defaultValue={searchParams.get('search') ?? ''} id="course-search" name="search" placeholder="Search topics, courses, and skills" />
          <button className="button button-primary" type="submit">Search</button>
        </form>
      </div>
      <div className="catalog-content">
        <aside className="catalog-filters" aria-label="Course filters">
          <div className="catalog-filter-heading"><h2>Refine your search</h2><button className="filter-clear" onClick={() => setSearchParams({})} type="button">Clear all</button></div>
          {isLoadingLookups ? <p className="catalog-muted" role="status">Loading filters…</p> : lookupError ? <p className="catalog-error" role="alert">{lookupError}</p> : (
            <>
              <label className="filter-control"><span>Department</span><select onChange={(event) => updateFilter('departmentId', event.target.value)} value={departmentId}><option value="">All departments</option>{departments.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
              <label className="filter-control"><span>Course category</span><select onChange={(event) => updateFilter('categoryId', event.target.value)} value={categoryId}><option value="">All categories</option>{categories.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
            </>
          )}
          <label className="filter-control"><span>Difficulty</span><select onChange={(event) => updateFilter('difficulty', event.target.value)} value={difficulty}><option value="">Any level</option><option value="Beginner">Beginner</option><option value="Intermediate">Intermediate</option><option value="Advanced">Advanced</option></select></label>
          <label className="filter-control"><span>Language</span><input aria-label="Course language" maxLength={10} onChange={(event) => updateFilter('language', event.target.value.trim().toLowerCase())} placeholder="Any language" value={language} /></label>
          <label className="filter-control"><span>Minimum price (USD)</span><input min="0" onChange={(event) => updateFilter('minimumPrice', event.target.value)} placeholder="No minimum" step="0.01" type="number" value={minimumPrice} /></label>
          <label className="filter-control"><span>Maximum price (USD)</span><input min="0" onChange={(event) => updateFilter('maximumPrice', event.target.value)} placeholder="No maximum" step="0.01" type="number" value={maximumPrice} /></label>
          <label className="filter-control"><span>Sort by</span><select onChange={(event) => updateFilter('sort', event.target.value)} value={sort}><option value="newest">Recently added</option><option value="popular">Most popular</option><option value="title">Course title</option><option value="price-low">Price: low to high</option><option value="price-high">Price: high to low</option></select></label>
        </aside>
        <div className="catalog-results">
          <div className="catalog-results-heading"><div><div className="eyebrow">The course collection</div><h2>Learn at your pace.</h2></div>{courses && <span>{courses.totalCount} {courses.totalCount === 1 ? 'course' : 'courses'}</span>}</div>
          {courseError && <div className="catalog-error catalog-error-panel" role="alert"><strong>Courses couldn’t be loaded.</strong><span>{courseError}</span><button className="text-link" onClick={() => setRetryCount((count) => count + 1)} type="button">Try again <ArrowRight size={14} aria-hidden="true" /></button></div>}
          {isLoadingCourses ? <div className="catalog-loading" role="status">Loading courses…</div> : !courseError && courses?.items.length === 0 ? (
            <div className="catalog-empty"><span className="empty-icon" aria-hidden="true"><Sparkles size={28} /></span><h3>No courses published yet.</h3><p>Published courses will be listed here once they pass academic review.</p><Link className="text-link" to="/">Back to the academy homepage <ArrowRight size={14} aria-hidden="true" /></Link></div>
          ) : !courseError && courses && (
            <>
              <div className="course-grid">{courses.items.map((course) => <CourseCard course={course} key={course.id} />)}</div>
              {courses.totalCount > pageSize && <nav className="catalog-pagination" aria-label="Course pages"><button className="button button-outline" disabled={page <= 1} onClick={() => updateFilter('page', String(page - 1))} type="button"><ArrowLeft size={15} aria-hidden="true" /> Previous</button><span>Page {page} of {Math.ceil(courses.totalCount / pageSize)}</span><button className="button button-outline" disabled={page * pageSize >= courses.totalCount} onClick={() => updateFilter('page', String(page + 1))} type="button">Next <ArrowRight size={15} aria-hidden="true" /></button></nav>}
            </>
          )}
        </div>
      </div>
    </section>
  );
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The course catalog could not be loaded.';
}
