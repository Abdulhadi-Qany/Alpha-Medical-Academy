import { useEffect, useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ApiError, apiRequest } from '../../services/api';
import { useAuth } from '../auth/authContext';
import { useSeo } from '../public/useSeo';
import { CourseCard } from './CourseCard';
import type { CourseCategory, Department } from './types';
import {
  getDiscoveryFacets,
  getDiscoveryPage,
  getSpecialties,
  searchCourses,
  type DiscoveryFacets,
  type DiscoverySort,
  type DiscoveryTab,
  type PagedCourses,
  type PagedRecommendations,
  type RecommendedCourse,
  type Specialty,
} from './discoveryApi';
import { formatDuration, formatPrice } from './formatters';
import './discovery.css';

const PAGE_SIZE = 12;

const TABS: { value: DiscoveryTab; label: string }[] = [
  { value: 'all', label: 'All courses' },
  { value: 'featured', label: 'Featured' },
  { value: 'popular', label: 'Most popular' },
  { value: 'recent', label: 'Recently published' },
  { value: 'free', label: 'Free courses' },
  { value: 'specialties', label: 'Medical specialties' },
  { value: 'recommended', label: 'Recommended' },
];

const SORT_OPTIONS: { value: DiscoverySort; label: string }[] = [
  { value: 'newest', label: 'Newest' },
  { value: 'popular', label: 'Most popular' },
  { value: 'highest-rated', label: 'Highest rated' },
  { value: 'most-enrolled', label: 'Most enrolled' },
  { value: 'price-low', label: 'Price: low to high' },
  { value: 'price-high', label: 'Price: high to low' },
  { value: 'shortest-duration', label: 'Shortest duration' },
  { value: 'title', label: 'Course title' },
];

const DIFFICULTIES = ['Beginner', 'Intermediate', 'Advanced'];
const RATINGS = [
  { value: '', label: 'Any rating' },
  { value: '3', label: '3.0+' },
  { value: '4', label: '4.0+' },
  { value: '4.5', label: '4.5+' },
];

type LoadState = { key: string; data?: PagedCourses | PagedRecommendations; error?: string } | null;

export function DiscoveryPage() {
  useSeo({
    title: 'Course Discovery \u2014 Alpha Medical Academy',
    description:
      'Search and discover published medical courses by title, instructor, department, category, rating, price, duration, and more. Explore featured, popular, free, and recommended courses.',
    canonicalPath: '/courses/discover',
  });

  const [searchParams, setSearchParams] = useSearchParams();
  const { user } = useAuth();

  const [departments, setDepartments] = useState<Department[]>([]);
  const [categories, setCategories] = useState<CourseCategory[]>([]);
  const [facets, setFacets] = useState<DiscoveryFacets | null>(null);
  const [lookupsLoading, setLookupsLoading] = useState(true);
  const [lookupError, setLookupError] = useState<string | null>(null);

  const [specialties, setSpecialties] = useState<Specialty[] | null>(null);
  const [specialtyError, setSpecialtyError] = useState<string | null>(null);

  const [load, setLoad] = useState<LoadState>(null);
  const [retry, setRetry] = useState(0);

  const rawTab = searchParams.get('tab');
  const tab: DiscoveryTab = rawTab && TABS.some((entry) => entry.value === rawTab) ? (rawTab as DiscoveryTab) : 'all';
  const page = Math.max(1, Number(searchParams.get('page')) || 1);

  const param = (key: string) => searchParams.get(key) ?? '';
  const sort = (param('sort') || 'newest') as DiscoverySort;
  const categoryId = param('categoryId');
  const subcategories = facets?.subcategories.filter((option) => !categoryId || option.categoryId === categoryId) ?? [];

  useEffect(() => {
    let active = true;
    Promise.all([
      apiRequest<Department[]>('/departments'),
      apiRequest<CourseCategory[]>('/categories'),
      getDiscoveryFacets(),
    ])
      .then(([departmentData, categoryData, facetData]) => {
        if (!active) return;
        setDepartments(departmentData);
        setCategories(categoryData);
        setFacets(facetData);
        setLookupError(null);
      })
      .catch((error: unknown) => {
        if (active) setLookupError(messageFor(error));
      })
      .finally(() => {
        if (active) setLookupsLoading(false);
      });
    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    if (tab !== 'specialties') return;
    let active = true;
    getSpecialties()
      .then((data) => {
        if (active) setSpecialties(data);
      })
      .catch((error: unknown) => {
        if (active) setSpecialtyError(messageFor(error));
      });
    return () => {
      active = false;
    };
  }, [tab, retry]);

  const requestKey = buildRequestKey(tab, searchParams, page, retry);

  useEffect(() => {
    if (tab === 'specialties') return;
    if (tab === 'recommended' && !user) return;
    let active = true;
    const loader =
      tab === 'all'
        ? searchCourses({
            search: param('search') || undefined,
            departmentId: param('departmentId') || undefined,
            categoryId: param('categoryId') || undefined,
            subcategoryId: param('subcategoryId') || undefined,
            instructorId: param('instructorId') || undefined,
            difficulty: param('difficulty') || undefined,
            language: param('language') || undefined,
            minimumPrice: param('minimumPrice') || undefined,
            maximumPrice: param('maximumPrice') || undefined,
            freeOnly: param('freeOnly') === 'true',
            minimumRating: param('minimumRating') || undefined,
            minimumDurationMinutes: param('minimumDurationMinutes') || undefined,
            maximumDurationMinutes: param('maximumDurationMinutes') || undefined,
            publishedFrom: param('publishedFrom') || undefined,
            publishedTo: param('publishedTo') || undefined,
            certificateAvailable: param('certificateAvailable') || undefined,
            sort,
            page,
            pageSize: PAGE_SIZE,
          })
        : getDiscoveryPage(tab, page, PAGE_SIZE);

    loader
      .then((data) => {
        if (active) setLoad({ key: requestKey, data });
      })
      .catch((error: unknown) => {
        if (active) setLoad({ key: requestKey, error: messageFor(error) });
      });
    return () => {
      active = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [requestKey, tab, user]);

  function updateFilter(key: string, value: string) {
    const next = new URLSearchParams(searchParams);
    if (value) next.set(key, value);
    else next.delete(key);
    if (key !== 'page') next.delete('page');
    if (key === 'categoryId') next.delete('subcategoryId');
    setSearchParams(next);
  }

  function selectTab(value: DiscoveryTab) {
    const next = new URLSearchParams();
    if (value !== 'all') next.set('tab', value);
    setSpecialtyError(null);
    setSearchParams(next);
  }

  function handleSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);
    const next = new URLSearchParams(searchParams);
    const term = String(formData.get('search') ?? '').trim();
    if (term) next.set('search', term);
    else next.delete('search');
    next.delete('page');
    if (next.get('tab') !== 'all') {
      next.delete('tab');
    }
    setSearchParams(next);
  }

  const loaded = load && load.key === requestKey ? load : null;
  const courses = loaded?.data ?? null;
  const courseError = loaded?.error ?? null;
  const isLoading = tab !== 'specialties' && !(tab === 'recommended' && !user) && loaded === null;

  return (
    <section className="discovery-page">
      <div className="catalog-hero discovery-hero">
        <div className="eyebrow">Course discovery</div>
        <h1>
          Discover your next <em>course.</em>
        </h1>
        <p>Search the full published catalogue and explore curated collections tailored to your learning.</p>
        <form className="catalog-search" onSubmit={handleSearch}>
          <label className="sr-only" htmlFor="discovery-search">
            Search courses
          </label>
          <span aria-hidden="true">\u2315</span>
          <input defaultValue={param('search')} id="discovery-search" name="search" placeholder="Search titles, descriptions, instructors, objectives..." />
          <button className="button button-primary" type="submit">
            Search
          </button>
        </form>
        <nav className="discovery-tabs" aria-label="Discovery collections">
          {TABS.map((entry) => (
            <button
              aria-current={tab === entry.value ? 'page' : undefined}
              className={tab === entry.value ? 'discovery-tab is-active' : 'discovery-tab'}
              key={entry.value}
              onClick={() => selectTab(entry.value)}
              type="button"
            >
              {entry.label}
            </button>
          ))}
        </nav>
      </div>

      {tab === 'specialties' ? (
        <SpecialtiesView error={specialtyError} specialties={specialties} />
      ) : tab === 'recommended' && !user ? (
        <div className="discovery-empty discovery-prompt">
          <span className="empty-icon" aria-hidden="true">\u2726</span>
          <h2>Sign in for tailored recommendations</h2>
          <p>Recommended courses are generated from your interests and previous enrollments.</p>
          <Link className="button button-primary" to="/login">
            Sign in
          </Link>
        </div>
      ) : (
        <div className={tab === 'all' ? 'catalog-content discovery-content' : 'discovery-curated'}>
          {tab === 'all' && (
            <aside className="catalog-filters discovery-filters" aria-label="Course filters">
              <div className="catalog-filter-heading">
                <h2>Refine your search</h2>
                <button className="filter-clear" onClick={() => setSearchParams(new URLSearchParams())} type="button">
                  Clear all
                </button>
              </div>
              {lookupsLoading ? (
                <p className="catalog-muted" role="status">
                  Loading filters...
                </p>
              ) : lookupError ? (
                <p className="catalog-error" role="alert">
                  {lookupError}
                </p>
              ) : (
                <>
                  <FilterSelect label="Department" onChange={(value) => updateFilter('departmentId', value)} options={departments.map((item) => ({ value: item.id, label: item.name }))} placeholder="All departments" value={param('departmentId')} />
                  <FilterSelect label="Category" onChange={(value) => updateFilter('categoryId', value)} options={categories.map((item) => ({ value: item.id, label: item.name }))} placeholder="All categories" value={categoryId} />
                  {subcategories.length > 0 && (
                    <FilterSelect label="Subcategory" onChange={(value) => updateFilter('subcategoryId', value)} options={subcategories.map((item) => ({ value: item.id, label: item.name }))} placeholder="All subcategories" value={param('subcategoryId')} />
                  )}
                  {facets && facets.instructors.length > 0 && (
                    <FilterSelect label="Instructor" onChange={(value) => updateFilter('instructorId', value)} options={facets.instructors.map((item) => ({ value: item.id, label: item.name }))} placeholder="All instructors" value={param('instructorId')} />
                  )}
                  <FilterSelect label="Difficulty" onChange={(value) => updateFilter('difficulty', value)} options={DIFFICULTIES.map((value) => ({ value, label: value }))} placeholder="Any level" value={param('difficulty')} />
                  {facets && facets.languages.length > 0 && (
                    <FilterSelect label="Language" onChange={(value) => updateFilter('language', value)} options={facets.languages.map((value) => ({ value, label: value.toUpperCase() }))} placeholder="Any language" value={param('language')} />
                  )}
                  <label className="filter-control">
                    <span>Minimum price (USD)</span>
                    <input min="0" onChange={(event) => updateFilter('minimumPrice', event.target.value)} placeholder="No minimum" step="0.01" type="number" value={param('minimumPrice')} />
                  </label>
                  <label className="filter-control">
                    <span>Maximum price (USD)</span>
                    <input min="0" onChange={(event) => updateFilter('maximumPrice', event.target.value)} placeholder="No maximum" step="0.01" type="number" value={param('maximumPrice')} />
                  </label>
                  <label className="filter-checkbox">
                    <input checked={param('freeOnly') === 'true'} onChange={(event) => updateFilter('freeOnly', event.target.checked ? 'true' : '')} type="checkbox" />
                    <span>Free courses only</span>
                  </label>
                  <label className="filter-control">
                    <span>Certificate</span>
                    <select onChange={(event) => updateFilter('certificateAvailable', event.target.value)} value={param('certificateAvailable')}>
                      <option value="">Any</option>
                      <option value="true">Certificate available</option>
                      <option value="false">No certificate</option>
                    </select>
                  </label>
                  <FilterSelect label="Minimum rating" onChange={(value) => updateFilter('minimumRating', value)} options={RATINGS} placeholder="" value={param('minimumRating')} />
                  <label className="filter-control">
                    <span>Min duration (minutes)</span>
                    <input min="0" onChange={(event) => updateFilter('minimumDurationMinutes', event.target.value)} placeholder="No minimum" type="number" value={param('minimumDurationMinutes')} />
                  </label>
                  <label className="filter-control">
                    <span>Max duration (minutes)</span>
                    <input min="0" onChange={(event) => updateFilter('maximumDurationMinutes', event.target.value)} placeholder="No maximum" type="number" value={param('maximumDurationMinutes')} />
                  </label>
                  <label className="filter-control">
                    <span>Published from</span>
                    <input onChange={(event) => updateFilter('publishedFrom', event.target.value)} type="date" value={param('publishedFrom')} />
                  </label>
                  <label className="filter-control">
                    <span>Published to</span>
                    <input onChange={(event) => updateFilter('publishedTo', event.target.value)} type="date" value={param('publishedTo')} />
                  </label>
                </>
              )}
            </aside>
          )}

          <div className={tab === 'all' ? 'catalog-results' : 'discovery-curated-results'}>
            <div className="catalog-results-heading">
              <div>
                <div className="eyebrow">{tab === 'all' ? 'The course collection' : TABS.find((entry) => entry.value === tab)?.label}</div>
                <h2>{tab === 'all' ? 'Learn at your pace.' : curatedHeading(tab)}</h2>
              </div>
              {courses && (
                <span>
                  {courses.totalCount} {courses.totalCount === 1 ? 'course' : 'courses'}
                </span>
              )}
            </div>

            {tab === 'all' && (
              <label className="discovery-sort">
                <span>Sort by</span>
                <select onChange={(event) => updateFilter('sort', event.target.value === 'newest' ? '' : event.target.value)} value={sort === 'newest' ? '' : sort}>
                  {SORT_OPTIONS.map((option) => (
                    <option key={option.value} value={option.value === 'newest' ? '' : option.value}>
                      {option.label}
                    </option>
                  ))}
                </select>
              </label>
            )}

            {courseError && (
              <div className="catalog-error catalog-error-panel" role="alert">
                <strong>Courses couldn\u2019t be loaded.</strong>
                <span>{courseError}</span>
                <button className="text-link" onClick={() => setRetry((count) => count + 1)} type="button">
                  Try again \u2192
                </button>
              </div>
            )}

            {isLoading ? (
              <div className="catalog-loading" role="status">
                Loading courses...
              </div>
            ) : !courseError && courses?.items.length === 0 ? (
              <div className="catalog-empty discovery-empty">
                <span className="empty-icon" aria-hidden="true">\u2726</span>
                <h3>No courses match this view.</h3>
                <ActiveFiltersDisplay params={searchParams} onClear={() => setSearchParams(new URLSearchParams())} />
                <p className="discovery-empty-hint">Try adjusting your filters, broadening your search terms, or exploring a different collection.</p>
              </div>
            ) : (
              !courseError &&
              courses && (
                <>
                  <ActiveFiltersDisplay params={searchParams} onClear={() => setSearchParams(new URLSearchParams())} />
                  <div className="course-grid">
                    {courses.items.map((course) => {
                      if (tab === 'recommended' && 'score' in course && 'reasons' in course) {
                        return <RecommendedCourseCard course={course as RecommendedCourse} key={course.id} />;
                      }
                      return <CourseCard course={course} key={course.id} />;
                    })}
                  </div>
                  {courses.totalCount > PAGE_SIZE && (
                    <nav className="catalog-pagination" aria-label="Course pages">
                      <button className="button button-outline" disabled={page <= 1} onClick={() => updateFilter('page', String(page - 1))} type="button">
                        \u2190 Previous
                      </button>
                      <span>
                        Page {page} of {Math.ceil(courses.totalCount / PAGE_SIZE)}
                      </span>
                      <button className="button button-outline" disabled={page * PAGE_SIZE >= courses.totalCount} onClick={() => updateFilter('page', String(page + 1))} type="button">
                        Next \u2192
                      </button>
                    </nav>
                  )}
                </>
              )
            )}
          </div>
        </div>
      )}
    </section>
  );
}

function RecommendedCourseCard({ course }: { course: RecommendedCourse }) {
  const coursePath = `/courses/${encodeURIComponent(course.slug)}`;
  const price = course.discountPrice ?? course.price;
  return (
    <article className="course-card recommended-course-card">
      <Link className="course-image" to={coursePath} aria-label={`View ${course.title}`}>
        {course.thumbnailUrl ? <img src={course.thumbnailUrl} alt="" loading="lazy" /> : <span className="course-image-placeholder" aria-hidden="true">+</span>}
        <span className="course-category">{course.category}</span>
      </Link>
      <div className="course-card-body">
        <div className="course-card-meta"><span>{course.department}</span><span>{course.difficulty}</span></div>
        <h3><Link to={coursePath}>{course.title}</Link></h3>
        <p>{course.shortDescription}</p>
        <div className="course-card-footer">
          <span>{formatDuration(course.durationMinutes)} \u00b7 {course.language.toUpperCase()}</span>
          <span className="course-price">{course.discountPrice !== null && <del>{formatPrice(course.price)}</del>}{price === 0 ? 'Free' : formatPrice(price)}</span>
        </div>
        {course.enrollmentCount > 0 && (
          <p className="course-card-enrollment">{course.enrollmentCount.toLocaleString()} {course.enrollmentCount === 1 ? 'learner' : 'learners'} enrolled</p>
        )}
        {course.reasons && course.reasons.length > 0 && (
          <div className="recommendation-reasons">
            <span className="recommendation-badge" aria-hidden="true">\u2726</span>
            <span>Why this course:</span>
            <ul className="reasons-list">
              {course.reasons.slice(0, 3).map((reason, index) => (
                <li key={index}><span aria-hidden="true">\u2022</span>{reason}</li>
              ))}
            </ul>
          </div>
        )}
      </div>
    </article>
  );
}

function SpecialtiesView({ specialties, error }: { specialties: Specialty[] | null; error: string | null }) {
  if (error) {
    return (
      <div className="catalog-error catalog-error-panel discovery-curated" role="alert">
        <strong>Specialties couldn\u2019t be loaded.</strong>
        <span>{error}</span>
      </div>
    );
  }
  if (!specialties) {
    return (
      <div className="catalog-loading discovery-curated" role="status">
        Loading specialties...
      </div>
    );
  }
  if (specialties.length === 0) {
    return (
      <div className="catalog-empty discovery-curated">
        <span className="empty-icon" aria-hidden="true">\u2726</span>
        <h3>No specialties published yet.</h3>
      </div>
    );
  }
  return (
    <div className="discovery-curated">
      <div className="catalog-results-heading">
        <div>
          <div className="eyebrow">Medical specialties</div>
          <h2>Explore by specialty.</h2>
        </div>
      </div>
      <div className="discovery-specialty-grid">
        {specialties.map((specialty) => (
          <Link className="discovery-specialty-card" key={specialty.id} to={`/courses/discover?tab=all&departmentId=${specialty.id}`}>
            <h3>{specialty.name}</h3>
            <span>
              {specialty.publishedCourseCount} {specialty.publishedCourseCount === 1 ? 'course' : 'courses'}
            </span>
          </Link>
        ))}
      </div>
    </div>
  );
}

function FilterSelect({
  label,
  options,
  placeholder,
  value,
  onChange,
}: {
  label: string;
  options: { value: string; label: string }[];
  placeholder: string;
  value: string;
  onChange: (value: string) => void;
}) {
  return (
    <label className="filter-control">
      <span>{label}</span>
      <select onChange={(event) => onChange(event.target.value)} value={value}>
        {placeholder && <option value="">{placeholder}</option>}
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
    </label>
  );
}

function curatedHeading(tab: DiscoveryTab): string {
  switch (tab) {
    case 'featured':
      return 'Handpicked for you.';
    case 'popular':
      return 'What learners love.';
    case 'recent':
      return 'Fresh from the academy.';
    case 'free':
      return 'Learn without limits.';
    default:
      return 'Explore the collection.';
  }
}

function buildActiveFilters(params: URLSearchParams): { key: string; label: string; value: string }[] {
  const filters: { key: string; label: string; value: string }[] = [];
  const filterMap: Record<string, string> = {
    search: 'Search term',
    departmentId: 'Department',
    categoryId: 'Category',
    subcategoryId: 'Subcategory',
    instructorId: 'Instructor',
    difficulty: 'Difficulty',
    language: 'Language',
    minimumPrice: 'Min price',
    maximumPrice: 'Max price',
    freeOnly: 'Free only',
    certificateAvailable: 'Certificate',
    minimumRating: 'Min rating',
    minimumDurationMinutes: 'Min duration',
    maximumDurationMinutes: 'Max duration',
    publishedFrom: 'Published from',
    publishedTo: 'Published to',
    sort: 'Sort',
  };
  
  for (const [key, label] of Object.entries(filterMap)) {
    const value = params.get(key);
    if (value && (key !== 'sort' || value !== 'newest')) {
      let displayValue = value;
      if (key === 'freeOnly' && value === 'true') displayValue = 'Yes';
      if (key === 'certificateAvailable') displayValue = value === 'true' ? 'Yes' : 'No';
      if (key === 'sort') displayValue = SORT_OPTIONS.find((o) => o.value === value)?.label ?? value;
      filters.push({ key, label, value: displayValue });
    }
  }
  return filters;
}

function ActiveFiltersDisplay({ params, onClear }: { params: URLSearchParams; onClear: () => void }) {
  const activeFilters = buildActiveFilters(params);
  if (activeFilters.length === 0) return null;
  
  return (
    <div className="active-filters" role="status" aria-live="polite">
      <span className="active-filters-label">Active filters:</span>
      <div className="active-filters-list">
        {activeFilters.map((filter) => (
          <span key={filter.key} className="active-filter-chip">
            {filter.label}: {filter.value}
          </span>
        ))}
        <button className="active-filters-clear" onClick={onClear} type="button">
          Clear all
        </button>
      </div>
    </div>
  );
}

function buildRequestKey(tab: DiscoveryTab, params: URLSearchParams, page: number, retry: number): string {
  if (tab === 'specialties') return `specialties#${retry}`;
  if (tab === 'all') {
    const query = new URLSearchParams(params);
    query.delete('tab');
    query.set('page', String(page));
    return `all?${query.toString()}#${retry}`;
  }
  return `${tab}?page=${page}#${retry}`;
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'The course catalog could not be loaded.';
}