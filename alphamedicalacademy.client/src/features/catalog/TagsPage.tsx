import { useEffect, useState } from 'react';
import { Link, useSearchParams, useParams, useNavigate } from 'react-router-dom';
import { ArrowUpRight } from 'lucide-react';
import { getTags, getTagDetail, getTagTypes, type PublicTagDetail, type TagTypeOption } from './publicCatalogApi';
import { errorMessage } from '../public/utils';
import { useSeo } from '../public/useSeo';
import { StateSection } from '../public/components';

export function TagsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const [tags, setTags] = useState<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; type: 'Topic' | 'Level' | 'Language' | 'Audience' | 'LearningFormat' | 'Specialty'; color: string; isActive: boolean; displayOrder: number; publishedCourseCount: number }[]>([]);
  const [tagTypes, setTagTypes] = useState<TagTypeOption[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  const typeFilter = searchParams.get('type') ?? '';

  useEffect(() => {
    let active = true;
    Promise.all([getTags(typeFilter || undefined), getTagTypes()])
      .then(([tagsResult, typesResult]) => {
        if (!active) return;
        setTags(tagsResult);
        setTagTypes(typesResult);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Tags could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [typeFilter, reloadKey]);

  const handleTypeChange = (e: React.ChangeEvent<HTMLSelectElement>) => {
    const newParams = new URLSearchParams(searchParams);
    if (e.target.value) {
      newParams.set('type', e.target.value);
    } else {
      newParams.delete('type');
    }
    setSearchParams(newParams);
  };

  const retryTags = () => {
    setState('loading');
    setReloadKey((key) => key + 1);
  };

  useSeo({
    title: 'Course Tags — Alpha Medical Academy',
    description: 'Browse course tags at Alpha Medical Academy to find courses by topic, level, language, audience, learning format, or specialty.',
    canonicalPath: '/tags',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Course tags</div>
        <h1>Filter courses by tags.</h1>
        <p className="pub-page-lead">Tags help you find courses by topic, difficulty, language, audience, format, or specialty.</p>
        <div className="pub-filters">
          <label htmlFor="tag-type-filter" className="visually-hidden">Filter by tag type</label>
          <select
            id="tag-type-filter"
            value={typeFilter}
            onChange={handleTypeChange}
            className="input input-select"
          >
            <option value="">All tag types</option>
            {tagTypes.map((t) => (
              <option key={t.value} value={t.value}>{t.label}</option>
            ))}
          </select>
        </div>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && <StateSection state="error" message={error ?? undefined} onRetry={retryTags} />}
        {state === 'ready' && tags.length === 0 && (
          <StateSection state="empty">
            <p>No tags match the current filter.</p>
            {!typeFilter && <p>Tags will appear here once they are configured.</p>}
          </StateSection>
        )}
        {state === 'ready' && tags.length > 0 && (
          <div className="pub-tag-list">
            {tags.map((tag) => (
              <Link
                className="pub-tag-item"
                key={tag.id}
                to={`/tags/${tag.id}`}
              >
                <span
                  className="pub-tag-color"
                  style={{ backgroundColor: tag.color }}
                  aria-hidden="true"
                />
                <div>
                  <h2>{tag.name}</h2>
                  <p className="pub-page-muted">
                    <span className="pub-tag-type-badge" style={{ backgroundColor: tag.color }}>
                      {tag.type}
                    </span>
                    {tag.description && ` — ${tag.description}`}
                  </p>
                </div>
                <span className="pub-category-count">{tag.publishedCourseCount} courses</span>
                <span className="department-arrow" aria-hidden="true"><ArrowUpRight size={18} /></span>
              </Link>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

export function TagDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [tag, setTag] = useState<PublicTagDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useSeo({
    title: tag ? `${tag.name} — Alpha Medical Academy` : 'Tag — Alpha Medical Academy',
    description: tag ? (tag.description || `Courses tagged with ${tag.name}.`) : 'Tag details',
    canonicalPath: tag ? `/tags/${tag.id}` : (id ? `/tags/${id}` : '/tags'),
  });

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const data = await getTagDetail(id);
        if (active) {
          setTag(data);
        }
      } catch (err: unknown) {
        if (active) setError(errorMessage(err, 'Tag could not be loaded.'));
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [id]);

  if (loading) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Tag</div>
        <h1>Loading tag…</h1>
      </section>
    );
  }

  if (error || !tag) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Tag</div>
        <h1>Tag not found</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error ?? 'The requested tag does not exist.'}</div>
        <button className="button button-primary" onClick={() => navigate('/tags')}>Back to tags</button>
      </section>
    );
  }

  return (
    <section className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">{tag.type} tag</div>
        <h1>
          {tag.name}
          <span
            className="pub-tag-type-badge"
            style={{ backgroundColor: tag.color }}
          >
            {tag.type}
          </span>
        </h1>
        <p className="pub-page-lead">{tag.description || 'No description available.'}</p>
      </section>

      <div className="pub-page-body">
        {tag.courses.length > 0 && (
          <>
            <h2>Courses ({tag.courses.length})</h2>
            <div className="pub-department-grid">
              {tag.courses.map((course) => (
                <div key={course.id} className="pub-department-card">
                  <Link to={`/courses/${course.slug}`} className="pub-department-card-link">
                    <h3>{course.title}</h3>
                    <span className="pub-department-count">{course.department}</span>
                    <span className="pub-department-count">{course.difficulty}</span>
                  </Link>
                </div>
              ))}
            </div>
          </>
        )}

        {!tag.courses.length && (
          <p>No courses are currently tagged with this tag.</p>
        )}

        <div className="pub-page-actions">
          <Link className="button button-primary" to="/tags">Back to tags</Link>
          <Link className="button button-outline" to="/courses">Browse all courses</Link>
        </div>
      </div>
    </section>
  );
}