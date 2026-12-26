import type { NavigateFunction } from 'react-router-dom';
import { createElement, type ReactNode } from 'react';
import { Award, BarChart3, BookOpen, Calendar, ClipboardList, GraduationCap, HelpCircle, LayoutDashboard, Mail, MessageSquare, PlayCircle, Settings, Star } from 'lucide-react';

const h = createElement;
import { useAuth } from '../features/auth/authContext';

export interface NavItem {
  to: string;
  label: string;
  icon?: ReactNode;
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
      { to: '/student', label: 'Dashboard', icon: h(LayoutDashboard, { size: 18 }) },
      { to: '/courses', label: 'Explore Courses', icon: h(BookOpen, { size: 18 }) },
      { to: '/student/enrollments', label: 'My Learning', icon: h(GraduationCap, { size: 18 }) },
      { to: '/student/calendar', label: 'Calendar', icon: h(Calendar, { size: 18 }) },
      { to: '/student/assignments', label: 'Assignments', icon: h(ClipboardList, { size: 18 }) },
      { to: '/student/exams', label: 'Assessments', icon: h(ClipboardList, { size: 18 }) },
      { to: '/student/progress', label: 'Progress', icon: h(BarChart3, { size: 18 }) },
    ],
  },
  {
    title: 'Achievements',
    items: [
      { to: '/student/certificates', label: 'Certificates', icon: h(Award, { size: 18 }) },
      { to: '/student/achievements', label: 'Achievements', icon: h(Star, { size: 18 }) },
    ],
  },
  {
    title: 'Community',
    items: [
      { to: '/community', label: 'Discussions', icon: h(MessageSquare, { size: 18 }) },
      { to: '/messages', label: 'Messages', icon: h(Mail, { size: 18 }) },
      { to: '/live-classes', label: 'Live Classes', icon: h(PlayCircle, { size: 18 }) },
    ],
  },
  {
    title: 'Support',
    items: [
      { to: '/help', label: 'Help & Support', icon: h(HelpCircle, { size: 18 }) },
      { to: '/student/account', label: 'Settings', icon: h(Settings, { size: 18 }) },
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