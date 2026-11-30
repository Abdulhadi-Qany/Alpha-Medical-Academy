import { CatalogPage } from '../../catalog/CatalogPage';
import { useSeo } from '../useSeo';

export function BrowseCoursesPage() {
  useSeo({
    title: 'Browse Courses — Alpha Medical Academy',
    description: 'Search and filter the full Alpha Medical Academy course catalogue by department, category, level, language, and price.',
    canonicalPath: '/courses',
  });

  return <CatalogPage />;
}