import type { NavigateFunction } from 'react-router-dom';
import { useAuth } from '../features/auth/authContext';

export interface NavItem {
  to: string;
  label: string;
  icon?: React.ReactNode;
  roles?: string[];
  permissions?: string[];
  children?: NavItem[];
  divider?: boolean;
  disabled?: boolean;
  comingSoon?: boolean;
}

export interface NavSection {
  title: string;
  items: NavItem[];
}

export const STUDENT_NAV_SECTIONS: NavSection[] = [
  {
    title: 'Learning',
    items: [
      { to: '/student', label: 'Dashboard', icon: '📊' },
      { to: '/courses', label: 'Explore Courses', icon: '📚' },
      { to: '/student/enrollments', label: 'My Learning', icon: '🎓' },
      { to: '/student/calendar', label: 'Calendar', icon: '📅' },
      { to: '/student/assignments', label: 'Assignments', icon: '📝' },
      { to: '/student/exams', label: 'Assessments', icon: '📋' },
      { to: '/student/progress', label: 'Progress', icon: '📈' },
    ],
  },
  {
    title: 'Achievements',
    items: [
      { to: '/student/certificates', label: 'Certificates', icon: '🏆' },
      { to: '/student/achievements', label: 'Achievements', icon: '🌟' },
    ],
  },
  {
    title: 'Community',
    items: [
      { to: '/community', label: 'Discussions', icon: '💬' },
      { to: '/messages', label: 'Messages', icon: '✉️' },
      { to: '/live-classes', label: 'Live Classes', icon: '🎥' },
    ],
  },
  {
    title: 'Support',
    items: [
      { to: '/help', label: 'Help & Support', icon: '❓' },
      { to: '/student/account', label: 'Settings', icon: '⚙️' },
    ],
  },
];

export function filterNavItems(items: NavItem[], user: { roles: string[]; permissions: string[] } | null): NavItem[] {
  if (!user) return [];
  return items
    .filter((item) => {
      if (item.roles && item.roles.length > 0 && !item.roles.some((r) => user.roles.includes(r))) return false;
      if (item.permissions && item.permissions.length > 0 && !item.permissions.some((p) => user.permissions.includes(p))) return false;
      return true;
    })
    .map((item) => ({
      ...item,
      children: item.children ? filterNavItems(item.children, user) : undefined,
    }));
}

export function useFilteredNavigation(): NavSection[] {
  const { user } = useAuth();
  return STUDENT_NAV_SECTIONS.map((section) => ({
    ...section,
    items: filterNavItems(section.items, user ? { roles: user.roles, permissions: user.permissions } : null),
  }));
}

export function useNavigationHelpers(navigate: NavigateFunction) {
  const { user } = useAuth();

  const canAccess = (item: NavItem): boolean => {
    if (!user) return false;
    if (item.roles && item.roles.length > 0 && !item.roles.some((r) => user.roles.includes(r))) return false;
    if (item.permissions && item.permissions.length > 0 && !item.permissions.some((p) => user.permissions.includes(p))) return false;
    return true;
  };

  const handleNavClick = (item: NavItem) => {
    if (!canAccess(item)) return;
    if (item.disabled || item.comingSoon) return;
    navigate(item.to);
  };

  return { canAccess, handleNavClick };
}