# Frontend Assessment

## Current frontend

The React application is a Vite SPA with TypeScript and feature folders. It uses React Router, a shared auth context, a protected-route wrapper, and a public layout. The most important routes include public catalog, student learning, assignments, wishlist, notifications, discussions, instructor studio/analytics, academic review, and administration.

## Strengths

- Feature-oriented folders for auth, catalog, learning, certificates, admin, and notifications.
- Shared API transport handles access tokens and refresh-token retry behavior.
- Protected routes restore sessions before rendering secure pages.
- Loading, empty, error, and retry states exist in many pages.
- Responsive CSS breakpoints are present.
- React 19 strict mode is enabled.
- Lazy loading is only necessary for later bundle splitting, but no route-level splitting is present.
- The premium video player uses HLS.js and tus-js-client for HLS and resumable uploads.

## Main findings

### High priority

- No frontend test framework or test files are visibly configured despite the Visual Studio ES project declaring Vitest.
- `App.css` is a large shared stylesheet. Feature styling should be split before additional modules materially increase it.
- Bundle build emits a warning over 500 KB, primarily due to HLS/provider client dependencies being in the shared initial bundle.
- Some components are very large, notably `CourseContentManagerPage.tsx`, and combine list editing, assessment editing, and now video management.
- Notes are not persistently stored: the video player currently describes notes as browser-session-only.
- Error handling varies between pages and is mostly component-local.

### Medium priority

- Role/permission checks are not represented through a dedicated reusable authorization component; ProtectedRoute is authentication-only.
- Route-level loading and global error fallback patterns could be standardized.
- Accessibility needs a dedicated pass for dialogs, keyboard controls, fields, status announcements, focus management, and contrast.
- The video quality UI depends on HLS manifest initialization and is best verified on real provider streams.
- The player has native keyboard shortcuts but has no visible shortcut/help dialog.
- Playback progress retry is one-time per timer; a robust offline/retry queue can improve reliability.

## Design system

`App.css` defines the existing primary visual tokens and uses `#123B63`, `#16A6A1`, and warm serif typography. The requested palette is close to the existing interface, though a formal token file and dark-theme implementation are not present.

## Build evidence

- `npm run lint`: passes.
- `npm run build`: passes.
- Production bundle is generated into `AlphaMedicalAcademy.Server/wwwroot/client`.
- Bundle warning: main JS chunk is approximately 1.05 MB (310 KB gzip) in the latest build.

## Recommended frontend tasks

1. Establish Vitest/React Testing Library and test auth refresh, protected routes, progress save, transcript search, and video resume state.
2. Split or lazy-load video dependencies and route bundles.
3. Introduce typed feature API modules and central query/loading patterns.
4. Split `CourseContentManagerPage` and `App.css` into feature-owned modules.
5. Add permission-based UI controls without replacing server authorization.
6. Implement persistent learner notes and bookmarking after backend endpoints are approved.
7. Add standardized confirmation dialogs and user-facing status/toast behavior.
8. Complete accessibility and mobile navigation tests.