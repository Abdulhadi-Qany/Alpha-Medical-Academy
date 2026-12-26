import { describe, expect, it } from 'vitest';
import { render } from '@testing-library/react';
import { screen } from '@testing-library/dom';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { AuthContext, type AuthContextValue } from '../features/auth/authContext';
import { ProtectedRoute } from './ProtectedRoute';
import type { User } from '../services/api';

const baseUser: User = {
    id: 'u1', email: 'a@b.com', firstName: 'A', lastName: 'B', roles: ['Student'], permissions: [],
};

function renderAt(path: string, user: User | null, isLoading = false, props: { roles?: string[]; permissions?: string[] } = {}) {
    const value: AuthContextValue = {
        user,
        isLoading,
        serviceError: null,
        signIn: async () => false,
        completeMfaLogin: async () => undefined,
        updateProfile: async () => undefined,
        changePassword: async () => undefined,
        register: async () => undefined,
        signOut: async () => undefined,
    };
    return render(
        <AuthContext.Provider value={value}>
            <MemoryRouter initialEntries={[path]}>
                <Routes>
                    <Route path="/login" element={<div>Login Page</div>} />
                    <Route path="/student" element={<div>Student Home</div>} />
                    <Route path="/secret" element={
                        <ProtectedRoute {...props}><div>Secret Content</div></ProtectedRoute>
                    } />
                </Routes>
            </MemoryRouter>
        </AuthContext.Provider>,
    );
}

describe('ProtectedRoute', () => {
    it('shows loading state while restoring the session', () => {
        renderAt('/secret', null, true);
        expect(screen.getByRole('status')).toBeInTheDocument();
    });

    it('redirects unauthenticated users to /login', () => {
        renderAt('/secret', null);
        expect(screen.getByText('Login Page')).toBeInTheDocument();
    });

    it('renders children for an authorized user', () => {
        renderAt('/secret', baseUser);
        expect(screen.getByText('Secret Content')).toBeInTheDocument();
    });

    it('redirects when the user lacks the required role', () => {
        renderAt('/secret', baseUser, false, { roles: ['SuperAdministrator'] });
        expect(screen.getByText('Student Home')).toBeInTheDocument();
    });

    it('redirects when the user lacks the required permission', () => {
        renderAt('/secret', baseUser, false, { permissions: ['courses.manage'] });
        expect(screen.getByText('Student Home')).toBeInTheDocument();
    });
});