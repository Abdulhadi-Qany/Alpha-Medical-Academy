import { describe, expect, it } from 'vitest';
import { getHomePathForRoles, getReturnPathForRoles } from './roleHome';

describe('role home paths', () => {
    it('gives each role its own dashboard', () => {
        expect(getHomePathForRoles(['SuperAdministrator'])).toBe('/admin/dashboard');
        expect(getHomePathForRoles(['Instructor'])).toBe('/instructor/dashboard');
        expect(getHomePathForRoles(['Student'])).toBe('/student');
        expect(getHomePathForRoles(null)).toBe('/student');
    });

    it('uses workspace precedence for users with several roles', () => {
        expect(getHomePathForRoles(['Student', 'Instructor', 'SuperAdministrator'])).toBe('/admin/dashboard');
        expect(getHomePathForRoles(['Student', 'Instructor'])).toBe('/instructor/dashboard');
    });
});

describe('role-based login redirects', () => {
    it('uses the role home page when no return path exists', () => {
        expect(getReturnPathForRoles(['SuperAdministrator'], undefined)).toBe('/admin/dashboard');
        expect(getReturnPathForRoles(['Instructor'], null)).toBe('/instructor/dashboard');
        expect(getReturnPathForRoles(['Student'], '')).toBe('/student');
    });

    it.each([
        ['SuperAdministrator', '/admin/dashboard'],
        ['Instructor', '/instructor/dashboard'],
        ['Student', '/student'],
    ])('ignores the /student return path for %s and uses the role home page', (role, home) => {
        expect(getReturnPathForRoles([role], '/student')).toBe(home);
    });

    it('keeps a return path inside the same workspace', () => {
        expect(getReturnPathForRoles(['SuperAdministrator'], '/admin/users?filter=active')).toBe('/admin/users?filter=active');
        expect(getReturnPathForRoles(['Instructor'], '/instructor/courses?page=2')).toBe('/instructor/courses?page=2');
        expect(getReturnPathForRoles(['Student'], '/student/account?tab=profile')).toBe('/student/account?tab=profile');
    });

    it('rejects a return path from another workspace', () => {
        expect(getReturnPathForRoles(['SuperAdministrator'], '/instructor/courses')).toBe('/admin/dashboard');
        expect(getReturnPathForRoles(['Instructor'], '/admin/users')).toBe('/instructor/dashboard');
        expect(getReturnPathForRoles(['Instructor'], '/student/account')).toBe('/instructor/dashboard');
        expect(getReturnPathForRoles(['Student'], '/admin/users')).toBe('/student');
        expect(getReturnPathForRoles(['Student'], '/instructor/courses')).toBe('/student');
    });

    it('reads a saved location object and still applies the role rule', () => {
        expect(getReturnPathForRoles(['Instructor'], { pathname: '/student' })).toBe('/instructor/dashboard');
        expect(getReturnPathForRoles(['Student'], { pathname: '/student', search: '?tab=1' })).toBe('/student?tab=1');
    });

    it('rejects login pages and external addresses', () => {
        expect(getReturnPathForRoles(['Student'], '/login')).toBe('/student');
        expect(getReturnPathForRoles(['Student'], '/register')).toBe('/student');
        expect(getReturnPathForRoles(['SuperAdministrator'], 'https://evil.example/admin')).toBe('/admin/dashboard');
        expect(getReturnPathForRoles(['SuperAdministrator'], '//evil.example/admin')).toBe('/admin/dashboard');
    });
});
