import { describe, expect, it, vi, beforeEach } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { StudentLayout } from './StudentLayout';
import { AuthContext, type AuthContextValue } from '../features/auth/authContext';
import { ThemeContext, type ThemeContextValue } from '../theme/themeContext';
import type { User } from '../services/api';

const mocks = vi.hoisted(() => ({
    apiRequest: vi.fn(),
    setLanguage: vi.fn(),
    signOut: vi.fn(async () => undefined),
}));

vi.mock('../features/notifications/NotificationLink', () => ({
    NotificationLink: () => <span>Notifications</span>,
}));

vi.mock('../services/api', () => ({
    apiRequest: mocks.apiRequest,
}));

vi.mock('../i18n/LanguageContext', async () => {
    const en = (await import('../i18n/locales/en.json')).default as Record<string, unknown>;
    const lookup = (key: string): string => {
        const value = key.split('.').reduce<unknown>((current, part) => (current && typeof current === 'object' ? (current as Record<string, unknown>)[part] : undefined), en);
        return typeof value === 'string' ? value : key;
    };
    const t = (key: string, options?: Record<string, unknown>) => {
        let value = lookup(key);
        if (options) {
            for (const [name, replacement] of Object.entries(options)) {
                value = value.replaceAll(`{{${name}}}`, String(replacement));
            }
        }
        return value;
    };
    return {
        useTranslation: () => ({ t, language: 'en', dir: 'ltr', ready: true, setLanguage: mocks.setLanguage }),
    };
});

vi.mock('../i18n', () => ({
    SUPPORTED_LOCALES: ['en', 'fa', 'ps'],
    LOCALE_INFO: {
        en: { name: 'English', nativeName: 'English', dir: 'ltr' },
        fa: { name: 'Dari', nativeName: 'دری', dir: 'rtl' },
        ps: { name: 'Pashto', nativeName: 'پښتو', dir: 'rtl' },
    },
    setLanguage: vi.fn(),
    getCurrentLanguage: () => 'en',
}));

function user(roles: string[]): User {
    return {
        id: 'user-1',
        email: 'user@test.com',
        firstName: 'Demo',
        lastName: 'User',
        roles,
        permissions: [],
        profileImageUrl: 'data:image/gif;base64,R0lGODlhAQABAAAAACw=',
    };
}

function authValue(currentUser: User | null): AuthContextValue {
    return {
        user: currentUser,
        isLoading: false,
        serviceError: null,
        signIn: async () => false,
        completeMfaLogin: async () => undefined,
        updateProfile: async () => undefined,
        changePassword: async () => undefined,
        register: async () => undefined,
        signOut: mocks.signOut,
    };
}

const themeValue: ThemeContextValue = {
    mode: 'light',
    effectiveTheme: 'light',
    setMode: vi.fn(),
};

function renderStudentPortal(currentUser: User | null) {
    return render(
        <AuthContext.Provider value={authValue(currentUser)}>
            <ThemeContext.Provider value={themeValue}>
                <MemoryRouter initialEntries={['/student']}>
                    <Routes>
                        <Route path="/login" element={<div>Login Page</div>} />
                        <Route path="/admin/dashboard" element={<div>Admin Home</div>} />
                        <Route path="/instructor/dashboard" element={<div>Instructor Home</div>} />
                        <Route element={<StudentLayout />}>
                            <Route path="student" element={<div>Student Content</div>} />
                        </Route>
                    </Routes>
                </MemoryRouter>
            </ThemeContext.Provider>
        </AuthContext.Provider>,
    );
}

describe('StudentLayout role guard', () => {
    it('redirects an Admin to the admin dashboard', () => {
        renderStudentPortal(user(['SuperAdministrator']));

        expect(screen.getByText('Admin Home')).toBeInTheDocument();
        expect(screen.queryByText('Student Content')).not.toBeInTheDocument();
    });

    it('redirects an Instructor to the instructor dashboard', () => {
        renderStudentPortal(user(['Instructor']));

        expect(screen.getByText('Instructor Home')).toBeInTheDocument();
        expect(screen.queryByText('Student Content')).not.toBeInTheDocument();
    });

    it('redirects a signed-out visitor to the login page', () => {
        renderStudentPortal(null);

        expect(screen.getByText('Login Page')).toBeInTheDocument();
    });

    it('allows a Student to open the student portal', () => {
        renderStudentPortal(user(['Student']));

        expect(screen.getByText('Student Content')).toBeInTheDocument();
        expect(screen.getByRole('complementary', { name: 'Student portal navigation' })).toBeInTheDocument();
    });
});

describe('StudentLayout navigation and topbar', () => {
    beforeEach(() => {
        mocks.apiRequest.mockReset();
        mocks.setLanguage.mockReset();
        mocks.signOut.mockClear();
    });

    it('shows the grouped sidebar, student footer and required topbar shortcuts', () => {
        renderStudentPortal(user(['Student']));

        const sidebar = screen.getByRole('complementary', { name: 'Student portal navigation' });
        for (const group of ['Learning', 'Academic activities', 'Communication', 'Account']) {
            expect(screen.getByText(group)).toBeInTheDocument();
        }
        const expectedLinks: [string, string][] = [
            ['My courses', '/student/enrollments'],
            ['Browse courses', '/courses'],
            ['Learning calendar', '/student/calendar'],
            ['Learning pathways', '/learning-pathways'],
            ['My wishlist', '/student/wishlist'],
            ['Assignments', '/student/assignments'],
            ['Quizzes', '/student/quizzes'],
            ['Examinations', '/student/exams'],
            ['Grades & results', '/student/progress'],
            ['Certificates', '/student/certificates'],
            ['Messages', '/messages'],
            ['Notifications', '/student/notifications'],
            ['Course discussions', '/community'],
            ['Announcements', '/student/announcements'],
            ['My profile', '/student/account'],
            ['Help & support', '/faq'],
        ];
        for (const [label, href] of expectedLinks) {
            const link = screen.getAllByRole('link', { name: label }).find((item) => item.getAttribute('href') === href);
            expect(link, `${label} -> ${href}`).toBeTruthy();
        }
        expect(sidebar).toHaveTextContent('Demo User');
        expect(sidebar).toHaveTextContent('Student');

        expect(screen.getByRole('link', { name: 'Open messages' })).toHaveAttribute('href', '/messages');
        expect(screen.getByRole('link', { name: 'Open help and support' })).toHaveAttribute('href', '/faq');
        expect(screen.getByLabelText('Theme preference')).toBeInTheDocument();

        const trigger = screen.getByRole('button', { name: 'Open profile menu' });
        fireEvent.click(trigger);
        expect(screen.getByRole('menuitem', { name: 'View profile' })).toHaveAttribute('href', '/student/account');
        expect(screen.getByRole('menuitem', { name: 'Account settings' })).toHaveAttribute('href', '/student/account#profile-general-heading');
        expect(screen.getByRole('menuitem', { name: 'Preferences' })).toHaveAttribute('href', '/student/account#profile-preferences-heading');
        expect(screen.getByRole('menuitem', { name: 'Sign out' })).toBeInTheDocument();
    });

    it('uses localized breadcrumbs and language switching', async () => {
        renderStudentPortal(user(['Student']));

        const breadcrumbs = screen.getByRole('navigation', { name: 'Breadcrumb' });
        expect(breadcrumbs).toHaveTextContent('Dashboard');

        fireEvent.click(screen.getByRole('button', { name: 'Select language' }));
        fireEvent.click(screen.getByRole('menuitem', { name: /دری/ }));
        await waitFor(() => expect(mocks.setLanguage).toHaveBeenCalledWith('fa'));
    });

    it('signs out from the sidebar footer', async () => {
        renderStudentPortal(user(['Student']));

        fireEvent.click(screen.getByRole('button', { name: 'Sign out' }));
        await waitFor(() => expect(mocks.signOut).toHaveBeenCalledTimes(1));
        expect(screen.getByText('Login Page')).toBeInTheDocument();
    });

    it('searches with the API helper and follows backend result links', async () => {
        mocks.apiRequest.mockImplementation((path: string) => {
            if (path.startsWith('/search?')) {
                return Promise.resolve({
                    items: [{
                        id: 'course-1',
                        title: 'Anatomy Basics',
                        category: 'Course',
                        slug: 'anatomy-basics',
                        imageUrl: null,
                        link: '/student/courses/course-1',
                    }],
                });
            }
            return Promise.reject(new Error(`Unexpected request: ${path}`));
        });
        renderStudentPortal(user(['Student']));

        const input = screen.getByLabelText('Search courses, lessons, assignments, and resources');
        await userEvent.type(input, 'anatomy');

        const result = await screen.findByRole('link', { name: /Anatomy Basics/ }, { timeout: 2000 });
        expect(result).toHaveAttribute('href', '/student/courses/course-1');
        expect(result).toHaveTextContent('Course');
        expect(mocks.apiRequest).toHaveBeenCalledWith('/search?q=anatomy&limit=8');
        expect(screen.queryByText(/View all results/i)).not.toBeInTheDocument();
        expect(input).toHaveAttribute('placeholder', 'Search your courses and learning resources…');
    });

    it('shows an empty search state without a dead search page link', async () => {
        mocks.apiRequest.mockResolvedValue({ items: [] });
        renderStudentPortal(user(['Student']));

        const input = screen.getByLabelText('Search courses, lessons, assignments, and resources');
        await userEvent.type(input, 'zz');

        expect(await screen.findByText('No results found.', {}, { timeout: 2000 })).toBeInTheDocument();
    });
});
