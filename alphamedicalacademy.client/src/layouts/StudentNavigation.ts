import type { NavigateFunction } from 'react-router-dom';
import { createElement, type ReactNode } from 'react';
import {
  Award, BarChart3, Bell, BookOpen, Calendar, ClipboardList, Compass, GraduationCap, Heart, HelpCircle,
  LayoutDashboard, ListChecks, Mail, Megaphone, MessageSquare, Settings, UserRound,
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

export const STUDENT_NAV_SECTIONS: NavSection[] = [
  {
    titleKey: 'studentNav.groups.learning',
    items: [
      { to: '/student', labelKey: 'studentNav.items.dashboard', icon: h(LayoutDashboard, { size: 18 }), end: true },
      { to: '/student/enrollments', labelKey: 'studentNav.items.myCourses', icon: h(GraduationCap, { size: 18 }) },
      { to: '/courses', labelKey: 'studentNav.items.browseCourses', icon: h(Compass, { size: 18 }) },
      { to: '/student/calendar', labelKey: 'studentNav.items.learningCalendar', icon: h(Calendar, { size: 18 }) },
      { to: '/learning-pathways', labelKey: 'studentNav.items.learningPathways', icon: h(BookOpen, { size: 18 }) },
      { to: '/student/wishlist', labelKey: 'studentNav.items.myWishlist', icon: h(Heart, { size: 18 }) },
    ],
  },
  {
    titleKey: 'studentNav.groups.academic',
    items: [
      { to: '/student/assignments', labelKey: 'studentNav.items.assignments', icon: h(ClipboardList, { size: 18 }) },
      { to: '/student/quizzes', labelKey: 'studentNav.items.quizzes', icon: h(ListChecks, { size: 18 }) },
      { to: '/student/exams', labelKey: 'studentNav.items.exams', icon: h(GraduationCap, { size: 18 }) },
      { to: '/student/progress', labelKey: 'studentNav.items.gradesResults', icon: h(BarChart3, { size: 18 }) },
      { to: '/student/certificates', labelKey: 'studentNav.items.certificates', icon: h(Award, { size: 18 }) },
    ],
  },
  {
    titleKey: 'studentNav.groups.communication',
    items: [
      { to: '/messages', labelKey: 'studentNav.items.messages', icon: h(Mail, { size: 18 }) },
      { to: '/student/notifications', labelKey: 'studentNav.items.notifications', icon: h(Bell, { size: 18 }) },
      { to: '/community', labelKey: 'studentNav.items.discussions', icon: h(MessageSquare, { size: 18 }) },
      { to: '/student/announcements', labelKey: 'studentNav.items.announcements', icon: h(Megaphone, { size: 18 }) },
    ],
  },
  {
    titleKey: 'studentNav.groups.account',
    items: [
      { to: '/student/account', labelKey: 'studentNav.items.profile', icon: h(UserRound, { size: 18 }), end: true },
      { to: '/student/account#profile-preferences-heading', labelKey: 'studentNav.items.accountSettings', icon: h(Settings, { size: 18 }) },
      { to: '/faq', labelKey: 'studentNav.items.helpSupport', icon: h(HelpCircle, { size: 18 }) },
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
    navigate(item.to);
  };

  return { canAccess, handleNavClick };
}
