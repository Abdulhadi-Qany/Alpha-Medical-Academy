import { beforeEach, describe, expect, it, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { AuthPage } from './AuthPages';
import { AuthContext, type AuthContextValue } from './authContext';
import { apiRequest, type User } from '../../services/api';

vi.mock('../../services/api', async (importOriginal) => {
    const actual = await importOriginal<typeof import('../../services/api')>();
    return { ...actual, apiRequest: vi.fn() };
});

const mockedApiRequest = vi.mocked(apiRequest);

function authValue(user: User | null = null): AuthContextValue {
    return {
        user,
        isLoading: false,
        serviceError: null,
        signIn: vi.fn().mockResolvedValue(false),
        completeMfaLogin: vi.fn().mockResolvedValue(undefined),
        updateProfile: vi.fn().mockResolvedValue(undefined),
        changePassword: vi.fn().mockResolvedValue(undefined),
        register: vi.fn().mockResolvedValue(undefined),
        signOut: vi.fn().mockResolvedValue(undefined),
    };
}

function renderLogin(roles: string[], from?: unknown) {
    mockedApiRequest.mockResolvedValueOnce({
        id: 'user-1',
        email: 'user@test.com',
        firstName: 'Test',
        lastName: 'User',
        roles,
        permissions: [],
    } satisfies User);

    return render(
        <AuthContext.Provider value={authValue()}>
            <MemoryRouter initialEntries={[{ pathname: '/login', state: from === undefined ? null : { from } }]}>
                <Routes>
                    <Route path="/login" element={<AuthPage mode="login" />} />
                    <Route path="/admin/dashboard" element={<div>Admin Home</div>} />
                    <Route path="/admin/users" element={<div>Admin Users</div>} />
                    <Route path="/instructor/dashboard" element={<div>Instructor Home</div>} />
                    <Route path="/instructor/courses" element={<div>Instructor Courses</div>} />
                    <Route path="/student" element={<div>Student Home</div>} />
                    <Route path="/student/account" element={<div>Student Account</div>} />
                </Routes>
            </MemoryRouter>
        </AuthContext.Provider>,
    );
}

async function submitLogin(container: HTMLElement) {
    const email = container.querySelector('.auth-form input[type="email"]') as HTMLInputElement;
    const password = container.querySelector('.auth-form input[type="password"]') as HTMLInputElement;
    await userEvent.type(email, 'admin@test.com');
    await userEvent.type(password, 'Password123!');
    await userEvent.click(container.querySelector('.auth-form button[type="submit"]') as HTMLButtonElement);
}

describe('AuthPage role-based login redirects', () => {
    beforeEach(() => {
        mockedApiRequest.mockReset();
    });

    it.each([
        ['SuperAdministrator', 'Admin Home'],
        ['Instructor', 'Instructor Home'],
        ['Student', 'Student Home'],
    ])('sends %s users to their workspace after login from /student', async (role, home) => {
        const { container } = renderLogin([role], '/student');

        await submitLogin(container);

        expect(await screen.findByText(home)).toBeInTheDocument();
        expect(screen.queryByText('Student Content')).not.toBeInTheDocument();
    });

    it.each([
        ['SuperAdministrator', '/admin/users', 'Admin Users'],
        ['Instructor', '/instructor/courses', 'Instructor Courses'],
        ['Student', '/student/account', 'Student Account'],
    ])('keeps a matching return path for %s users', async (role, from, page) => {
        const { container } = renderLogin([role], from);

        await submitLogin(container);

        expect(await screen.findByText(page)).toBeInTheDocument();
    });

    it('sends a Student to the student home page when login starts from an admin page', async () => {
        const { container } = renderLogin(['Student'], '/admin/users');

        await submitLogin(container);

        expect(await screen.findByText('Student Home')).toBeInTheDocument();
    });

    it('redirects a signed-in Instructor away from a student return path', () => {
        const instructor: User = {
            id: 'user-2',
            email: 'instructor@test.com',
            firstName: 'Demo',
            lastName: 'Instructor',
            roles: ['Instructor'],
            permissions: [],
        };
        render(
            <AuthContext.Provider value={authValue(instructor)}>
                <MemoryRouter initialEntries={[{ pathname: '/login', state: { from: '/student' } }]}>
                    <Routes>
                        <Route path="/login" element={<AuthPage mode="login" />} />
                        <Route path="/instructor/dashboard" element={<div>Instructor Home</div>} />
                        <Route path="/student" element={<div>Student Home</div>} />
                    </Routes>
                </MemoryRouter>
            </AuthContext.Provider>,
        );

        expect(screen.getByText('Instructor Home')).toBeInTheDocument();
    });
});
