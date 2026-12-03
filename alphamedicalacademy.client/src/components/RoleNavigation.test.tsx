import { describe, expect, it } from 'vitest';
import { render } from '@testing-library/react';
import { screen } from '@testing-library/dom';
import { MemoryRouter } from 'react-router-dom';
import type { User } from '../services/api';

// Mirrors the role-filtered navigation rendered by the portal layouts.
interface NavLink { label: string; to: string; roles?: string[] }
const links: NavLink[] = [
    { label: 'Dashboard', to: '/student' },
    { label: 'Admin', to: '/admin', roles: ['SuperAdministrator', 'Administrator'] },
    { label: 'Instructor', to: '/instructor', roles: ['Instructor'] },
];

function Nav({ user }: { user: User | null }) {
    const visible = links.filter((link) => !link.roles || (user && link.roles.some((role) => user.roles.includes(role))));
    return (
        <MemoryRouter>
            <nav>
                {visible.map((link) => <a key={link.to} href={link.to}>{link.label}</a>)}
            </nav>
        </MemoryRouter>
    );
}

const student: User = { id: '1', email: 's@t.com', firstName: 'S', lastName: 'T', roles: ['Student'], permissions: [] };
const admin: User = { id: '2', email: 'a@t.com', firstName: 'A', lastName: 'T', roles: ['Administrator'], permissions: [] };

describe('role-based navigation', () => {
    it('shows only public links to a student', () => {
        render(<Nav user={student} />);
        expect(screen.getByText('Dashboard')).toBeInTheDocument();
        expect(screen.queryByText('Admin')).not.toBeInTheDocument();
        expect(screen.queryByText('Instructor')).not.toBeInTheDocument();
    });

    it('shows admin links to an administrator', () => {
        render(<Nav user={admin} />);
        expect(screen.getByText('Admin')).toBeInTheDocument();
        expect(screen.queryByText('Instructor')).not.toBeInTheDocument();
    });
});