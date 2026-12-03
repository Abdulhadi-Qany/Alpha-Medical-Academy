import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { ThemeToggle } from '../theme/ThemeToggle';

export type PortalKind = 'student' | 'instructor' | 'administrator';

export function PortalLayout({ kind, title, children }: { kind: PortalKind; title: string; children: ReactNode }) {
  const links = kind === 'student'
    ? [{ to: '/student', label: 'Dashboard' }, { to: '/student/assignments', label: 'Assignments' }, { to: '/community', label: 'Community' }, { to: '/messages', label: 'Messages' }, { to: '/student/wishlist', label: 'Wishlist' }, { to: '/student/notifications', label: 'Notifications' }]
    : kind === 'instructor'
      ? [{ to: '/instructor/courses', label: 'Course studio' }, { to: '/instructor/co-instructors', label: 'Co-Instructors' }, { to: '/community', label: 'Community' }, { to: '/messages', label: 'Messages' }]
      : [{ to: '/admin/users', label: 'Users' }, { to: '/admin/community/moderation', label: 'Moderation' }, { to: '/admin/messaging', label: 'Messaging' }];

  return (
    <section className="portal-shell portal-shell-responsive">
      <aside className="portal-sidebar" aria-label={`${kind} portal navigation`}>
        <Link className="portal-brand" to={kind === 'student' ? '/student' : kind === 'instructor' ? '/instructor/courses' : '/admin/users'}>{title}</Link>
        <nav>{links.map((link) => <Link key={link.to} to={link.to}>{link.label}</Link>)}</nav>
        <ThemeToggle />
      </aside>
      <main className="portal-content">{children}</main>
    </section>
  );
}
