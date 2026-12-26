import { useEffect, useState } from 'react';
import { Link, useSearchParams, useParams, useNavigate } from 'react-router-dom';
import { ArrowUpRight } from 'lucide-react';
import { getSubcategories, getSubcategoryDetail, type PublicSubcategoryDetail } from './publicCatalogApi';
import { errorMessage } from '../public/utils';
import { useSeo } from '../public/useSeo';
import { StateSection } from '../public/components';

export function SubcategoriesPage() {
  const [searchParams] = useSearchParams();
  const [subcategories, setSubcategories] = useState<{ id: string; name: string; nameFa: string; namePs: string; slug: string; description: string; descriptionFa: string; descriptionPs: string; categoryId: string; categoryName: string; isActive: boolean; displayOrder: number; publishedCourseCount: number }[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  const categoryId = searchParams.get('categoryId') ?? '';

  useEffect(() => {
    let active = true;
    getSubcategories(categoryId || undefined)
      .then((result) => {
        if (!active) return;
        setSubcategories(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Subcategories could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [categoryId, reloadKey]);

  const retrySubcategories = () => {
    setState('loading');
    setReloadKey((key) => key + 1);
  };

  useSeo({
    title: 'Course Subcategories — Alpha Medical Academy',
    description: 'Browse course subcategories at Alpha Medical Academy and find focused learning topics.',
    canonicalPath: '/subcategories',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Course subcategories</div>
        <h1>Explore specific topics.</h1>
        <p className="pub-page-lead">Subcategories group courses by focused subject areas within a category.</p>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && <StateSection state="error" message={error ?? undefined} onRetry={retrySubcategories} />}
        {state === 'ready' && subcategories.length === 0 && (
          <StateSection state="empty">
            <p>Subcategories will appear here once they are configured.</p>
          </StateSection>
        )}
        {state === 'ready' && subcategories.length > 0 && (
          <div className="pub-category-list">
            {subcategories.map((subcategory, index) => (
              <Link
                className="pub-category-item"
                key={subcategory.id}
                to={`/subcategories/${subcategory.id}`}
              >
                <span className="department-index">{String(index + 1).padStart(2, '0')}</span>
                <div>
                  <h2>{subcategory.name}</h2>
                  {subcategory.description && <p>{subcategory.description}</p>}
                  <p className="pub-page-muted">Category: {subcategory.categoryName}</p>
                </div>
                <span className="pub-category-count">{subcategory.publishedCourseCount} courses</span>
                <span className="department-arrow" aria-hidden="true"><ArrowUpRight size={18} /></span>
              </Link>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

export function SubcategoryDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [subcategory, setSubcategory] = useState<PublicSubcategoryDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useSeo({
    title: subcategory ? `${subcategory.name} — Alpha Medical Academy` : 'Subcategory — Alpha Medical Academy',
    description: subcategory ? (subcategory.description || `Courses in the ${subcategory.name} subcategory.`) : 'Subcategory details',
    canonicalPath: subcategory ? `/subcategories/${subcategory.id}` : (id ? `/subcategories/${id}` : '/subcategories'),
  });

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const data = await getSubcategoryDetail(id);
        if (active) {
          setSubcategory(data);
        }
      } catch (err: unknown) {
        if (active) setError(errorMessage(err, 'Subcategory could not be loaded.'));
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [id]);

  if (loading) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Subcategory</div>
        <h1>Loading subcategory…</h1>
      </section>
    );
  }

  if (error || !subcategory) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Subcategory</div>
        <h1>Subcategory not found</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error ?? 'The requested subcategory does not exist.'}</div>
        <button className="button button-primary" onClick={() => navigate('/subcategories')}>Back to subcategories</button>
      </section>
    );
  }

  return (
    <section className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Subcategory of {subcategory.categoryName}</div>
        <h1>{subcategory.name}</h1>
        <p className="pub-page-lead">{subcategory.description || 'No description available.'}</p>
        <div className="category-breadcrumb">
          <Link to={`/categories/${subcategory.categoryId}`}>{subcategory.categoryName}</Link>
          <span aria-hidden="true"> › </span>
          {subcategory.name}
        </div>
      </section>

      <div className="pub-page-body">
        {subcategory.courses.length > 0 && (
          <>
            <h2>Courses ({subcategory.courses.length})</h2>
            <div className="pub-department-grid">
              {subcategory.courses.map((course) => (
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

        {!subcategory.courses.length && (
          <p>No courses are currently available in this subcategory.</p>
        )}

        <div className="pub-page-actions">
          <Link className="button button-primary" to="/subcategories">Back to subcategories</Link>
          <Link className="button button-outline" to="/courses">Browse all courses</Link>
        </div>
      </div>
    </section>
  );
}