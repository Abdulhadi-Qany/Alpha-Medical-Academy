import { useEffect, useState } from 'react';
import { Link, useParams, useNavigate } from 'react-router-dom';
import { getCategoryDetail, type PublicCategoryDetail } from './publicCatalogApi';
import { errorMessage } from '../public/utils';
import { useSeo } from '../public/useSeo';

export function CategoryDetailsPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [category, setCategory] = useState<PublicCategoryDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useSeo({
    title: category ? `${category.name} — Alpha Medical Academy` : 'Category — Alpha Medical Academy',
    description: category ? (category.description || `Courses in the ${category.name} category.`) : 'Category details',
    canonicalPath: category ? `/categories/${category.id}` : (id ? `/categories/${id}` : '/categories'),
  });

  useEffect(() => {
    if (!id) return;
    let active = true;
    (async () => {
      setLoading(true);
      setError(null);
      try {
        const data = await getCategoryDetail(id);
        if (active) {
          setCategory(data);
        }
      } catch (err: unknown) {
        if (active) setError(errorMessage(err, 'Category could not be loaded.'));
      } finally {
        if (active) setLoading(false);
      }
    })();
    return () => { active = false; };
  }, [id]);

  if (loading) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Category</div>
        <h1>Loading category…</h1>
      </section>
    );
  }

  if (error || !category) {
    return (
      <section className="pub-page">
        <div className="eyebrow">Category</div>
        <h1>Category not found</h1>
        <div className="catalog-error catalog-error-panel" role="alert">{error ?? 'The requested category does not exist.'}</div>
        <button className="button button-primary" onClick={() => navigate('/categories')}>Back to categories</button>
      </section>
    );
  }

  return (
    <section className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">{category.parentCategoryName ? `Subcategory of ${category.parentCategoryName}` : 'Category'}</div>
        <h1>{category.name}</h1>
        <p className="pub-page-lead">{category.description || 'No description available.'}</p>
        {category.parentCategoryName && (
          <div className="category-breadcrumb">
            <Link to={`/categories/${category.parentCategoryId}`}>{category.parentCategoryName}</Link>
            <span aria-hidden="true"> › </span>
            {category.name}
          </div>
        )}
      </section>

      <div className="pub-page-body">
        {category.childCategories.length > 0 && (
          <>
            <h2>Child Categories ({category.childCategories.length})</h2>
            <div className="pub-category-list">
              {category.childCategories.map((child) => (
                <div key={child.id} className="pub-category-item">
                  <Link to={`/categories/${child.id}`}>
                    <h3>{child.name}</h3>
                    {child.description && <p>{child.description}</p>}
                  </Link>
                </div>
              ))}
            </div>
          </>
        )}

        {category.subcategories.length > 0 && (
          <>
            <h2>Subcategories ({category.subcategories.length})</h2>
            <div className="pub-category-list">
              {category.subcategories.map((sub) => (
                <div key={sub.id} className="pub-category-item">
                  <Link to={`/subcategories/${sub.id}`}>
                    <h3>{sub.name}</h3>
                    {sub.description && <p>{sub.description}</p>}
                  </Link>
                </div>
              ))}
            </div>
          </>
        )}

        {category.courses.length > 0 && (
          <>
            <h2>Courses ({category.courses.length})</h2>
            <div className="pub-department-grid">
              {category.courses.map((course) => (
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

        {!category.childCategories.length && !category.subcategories.length && !category.courses.length && (
          <p>No subcategories or courses are currently available in this category.</p>
        )}

        <div className="pub-page-actions">
          <Link className="button button-primary" to="/categories">Back to categories</Link>
          <Link className="button button-outline" to="/courses">Browse all courses</Link>
        </div>
      </div>
    </section>
  );
}