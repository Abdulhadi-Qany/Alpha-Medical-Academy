import type { NavigateFunction } from 'react-router-dom';
import { createElement, type ReactNode } from 'react';
import {
  BookOpen, Calendar, ClipboardList, GraduationCap, HelpCircle, LayoutDashboard,
  MessageSquare, Settings, User, UserCheck, Users, Wallet, Wrench,
} from 'lucide-react';
import { useAuth } from '../features/auth/authContext';

const h = createElement;

export interface NavItem {
  to: string;
  labelKey: string;
  icon?: ReactNode;
  roles?: string[];
  permissions?: string[];
  end?: boolean;
}

export interface NavSection {
  titleKey: string;
  items: NavItem[];
}

export const INSTRUCTOR_NAV_SECTIONS: NavSection[] = [
  {
    titleKey: 'instructorNav.groups.overview',
    items: [
      { to: '/instructor/dashboard', labelKey: 'instructorNav.items.dashboard', icon: h(LayoutDashboard, { size: 18 }), end: true },
      { to: '/instructor/notifications', labelKey: 'instructorNav.items.notifications', icon: h(Calendar, { size: 18 }) },
    ],
  },
  {
    titleKey: 'instructorNav.groups.teaching',
    items: [
      { to: '/instructor/courses', labelKey: 'instructorNav.items.courses', icon: h(BookOpen, { size: 18 }) },
      { to: '/instructor/students', labelKey: 'instructorNav.items.students', icon: h(Users, { size: 18 }) },
      { to: '/instructor/tools', labelKey: 'instructorNav.items.teachingTools', icon: h(Wrench, { size: 18 }) },
      { to: '/instructor/quizzes', labelKey: 'instructorNav.items.quizzes', icon: h(ClipboardList, { size: 18 }) },
      { to: '/instructor/question-bank', labelKey: 'instructorNav.items.questionBank', icon: h(HelpCircle, { size: 18 }) },
      { to: '/instructor/exams', labelKey: 'instructorNav.items.exams', icon: h(GraduationCap, { size: 18 }) },
      { to: '/instructor/discussions', labelKey: 'instructorNav.items.discussions', icon: h(MessageSquare, { size: 18 }) },
      { to: '/instructor/co-instructors', labelKey: 'instructorNav.items.coInstructors', icon: h(UserCheck, { size: 18 }) },
    ],
  },
  {
    titleKey: 'instructorNav.groups.career',
    items: [
      { to: '/instructor/profile', labelKey: 'instructorNav.items.profile', icon: h(User, { size: 18 }) },
      { to: '/instructor/earnings', labelKey: 'instructorNav.items.earnings', icon: h(Wallet, { size: 18 }) },
    ],
  },
  {
    titleKey: 'instructorNav.groups.account',
    items: [
      { to: '/instructor/settings', labelKey: 'instructorNav.items.settings', icon: h(Settings, { size: 18 }) },
      { to: '/instructor/settings/help', labelKey: 'instructorNav.items.helpSupport', icon: h(HelpCircle, { size: 18 }) },
    ],
  },
];

export function filterNavItems(items: NavItem[], user: { roles: string[]; permissions: string[] } | null): NavItem[] {
  if (!user) return [];
  return items.filter((item) => {
    if (item.roles && item.roles.length > 0 && !item.roles.some((r) => user.roles.includes(r))) return false;
    if (item.permissions && item.permissions.length > 0 && !item.permissions.some((p) => user.permissions.includes(p))) return false;
    return true;
  });
}

export function useFilteredNavigation(): NavSection[] {
  const { user } = useAuth();
  return INSTRUCTOR_NAV_SECTIONS.map((section) => ({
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
    navigate(item.to);
  };
  return { canAccess, handleNavClick };
}
