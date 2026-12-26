import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, ArrowUpRight } from 'lucide-react';
import { apiRequest } from '../../../services/api';
import type { CourseCategory, Department } from '../../catalog/types';
import { StateSection } from '../components';
import { errorMessage } from '../utils';
import { useSeo } from '../useSeo';

export function DepartmentsPage() {
  const [departments, setDepartments] = useState<Department[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    apiRequest<Department[]>('/departments')
      .then((result) => {
        if (!active) return;
        setDepartments(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Departments could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  const retryDepartments = () => {
    setState('loading');
    setReloadKey((key) => key + 1);
  };

  useSeo({
    title: 'Medical Departments — Alpha Medical Academy',
    description: 'Explore the medical departments and specialty areas taught at Alpha Medical Academy, from medicine and nursing to radiology and public health.',
    canonicalPath: '/departments',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Medical departments</div>
        <h1>Find your field.</h1>
        <p className="pub-page-lead">Every department brings together specialist educators and evidence-based courses for that area of practice.</p>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && <StateSection state="error" message={error ?? undefined} onRetry={retryDepartments} />}
        {state === 'ready' && departments.length === 0 && (
          <StateSection state="empty">
            <p>Departments will appear here once they are configured by the academy.</p>
          </StateSection>
        )}
        {state === 'ready' && departments.length > 0 && (
          <div className="pub-department-grid">
            {departments.map((department) => (
              <Link
                className="pub-department-card"
                key={department.id}
                to={`/courses?departmentId=${encodeURIComponent(department.id)}`}
              >
                <div className="pub-department-card-head">
                  <h2>{department.name}</h2>
                  <span className="pub-department-count">{department.publishedCourseCount} courses</span>
                </div>
                {department.description && <p>{department.description}</p>}
                <span className="text-link">
                  View courses <span aria-hidden="true"><ArrowRight size={16} /></span>
                </span>
              </Link>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

export function CourseCategoriesPage() {
  const [categories, setCategories] = useState<CourseCategory[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [error, setError] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;
    apiRequest<CourseCategory[]>('/categories')
      .then((result) => {
        if (!active) return;
        setCategories(result);
        setState('ready');
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(errorMessage(requestError, 'Categories could not be loaded.'));
        setState('error');
      });
    return () => {
      active = false;
    };
  }, [reloadKey]);

  const retryCategories = () => {
    setState('loading');
    setReloadKey((key) => key + 1);
  };

  useSeo({
    title: 'Course Categories — Alpha Medical Academy',
    description: 'Browse course categories at Alpha Medical Academy and find learning that matches your goals.',
    canonicalPath: '/categories',
  });

  return (
    <div className="pub-page">
      <section className="pub-page-hero">
        <div className="eyebrow">Course categories</div>
        <h1>Browse by category.</h1>
        <p className="pub-page-lead">Categories group courses by theme so you can move through a subject in a deliberate order.</p>
      </section>
      <div className="pub-page-body">
        {state === 'loading' && <StateSection state="loading" />}
        {state === 'error' && <StateSection state="error" message={error ?? undefined} onRetry={retryCategories} />}
        {state === 'ready' && categories.length === 0 && (
          <StateSection state="empty">
            <p>Course categories will appear here once they are configured.</p>
          </StateSection>
        )}
        {state === 'ready' && categories.length > 0 && (
          <div className="pub-category-list">
            {categories.map((category, index) => (
              <Link
                className="pub-category-item"
                key={category.id}
                to={`/courses?categoryId=${encodeURIComponent(category.id)}`}
              >
                <span className="department-index">{String(index + 1).padStart(2, '0')}</span>
                <div>
                  <h2>{category.name}</h2>
                  {category.description && <p>{category.description}</p>}
                </div>
                <span className="pub-category-count">{category.publishedCourseCount} courses</span>
                <span className="department-arrow" aria-hidden="true"><ArrowUpRight size={18} /></span>
              </Link>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}