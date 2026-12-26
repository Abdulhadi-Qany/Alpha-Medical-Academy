# Frontend Architecture — Alpha Medical Academy

## Technology Stack

| Technology | Version | Purpose |
|---|---|---|
| React | 19.3.1 | UI framework |
| TypeScript | ~5.9.3 | Type safety |
| Vite | 8.3.6 | Build tool & dev server |
| Tailwind CSS | 3.4.19 | Utility-first CSS |
| React Router | 7.18.7 | Client-side routing |
| i18next | 23.11.5 | Internationalization |
| Vitest | 2.1.8 | Unit/component testing |
| Playwright | 1.49.1 | E2E testing |
| @testing-library/react | 16.1.0 | Component testing |
| @microsoft/signalr | 11.0.0 | Real-time communication |

## Directory Structure

```
src/
├── assets/          # Static assets (images, icons)
├── components/      # Shared UI components
│   ├── ui/         # Core design system components (Button, Card, Input, etc.)
│   └── ...         # Feature-agnostic shared components
├── features/        # Feature modules (auth, student, instructor, admin, etc.)
│   ├── auth/       # Authentication & authorization
│   ├── student/    # Student portal features
│   ├── instructor/ # Instructor portal features
│   ├── admin/      # Administration features
│   ├── learning/   # Learning progress & content
│   ├── assessments/ # Quizzes & exams
│   ├── payments/   # Payment processing
│   ├── certificates/ # Certificate management
│   └── ...         # Other feature modules
├── hooks/          # Shared custom React hooks
├── i18n/           # Internationalization config
├── layouts/        # Layout components (StudentLayout, InstructorLayout, AdminLayout, PublicLayout)
├── pages/          # Top-level page components
├── services/        # API client, auth, data services
│   └── api.ts      # Centralized HTTP client
├── test/           # Test setup and utilities
├── theme/          # Design tokens and theme configuration
│   └── tokens.css  # CSS custom properties (light + dark themes)
└── utils/          # Utility functions
```

## Application Entry

- **Entry point**: `src/main.tsx`
- **Root component**: `src/App.tsx`
- **Routing**: React Router v7 with nested layouts
- **State management**: React Context (AuthContext) + server state via fetch
- **HTTP client**: Centralized in `src/services/api.ts` using fetch with CSRF support

## Key Architectural Patterns

### 1. Feature-Based Organization
Features are organized by domain (auth, student, instructor, admin, etc.) with co-located components, hooks, and styles.

### 2. Shared UI Components
Reusable components in `src/components/ui/` with consistent prop interfaces, variants, and accessibility.

### 3. Centralized API Client
Single `api.ts` module handles:
- Base URL configuration via `VITE_API_BASE_URL`
- CSRF token management (fetch + cache)
- Bearer token injection
- Error normalization
- Request/response interceptors
- 401 → refresh token flow

### 4. Theme System
- CSS custom properties in `src/theme/tokens.css`
- Light theme: `:root` selector
- Dark theme: `:root[data-theme='dark']` selector
- Tailwind: `darkMode: 'class'` strategy
- RTL: `:root[dir='rtl']` with logical properties

### 5. Route Protection
- `ProtectedRoute` component checks authentication
- Role-based access via `useAuth()` hook
- Return URL handling for safe redirects

### 6. Internationalization
- i18next with lazy-loaded translations
- Language detection via browser
- RTL support via `dir` attribute
- Arabic/Dari/Pashto font families

## Data Flow

```
User Interaction → Component → API Client (api.ts) → Backend API
                                    ↓
Backend Response → API Client → Component State → UI Update
```

Server state is fetched on-demand via `apiRequest()`. No global server-state cache (React Query not used). Auth state is managed via `AuthContext`.

## Security

- CSRF tokens managed via `getCsrfToken()` (fetch + cache)
- Bearer tokens stored in memory (not localStorage)
- `credentials: 'include'` for cookie-based refresh tokens
- `SameSite=Strict` on refresh cookie
- No sensitive data in environment variables (Vite-exposed only)

## Performance

- Route-level code splitting via React.lazy (where used)
- Vite production build with tree-shaking
- PWA support with service worker caching
- Image lazy loading where implemented

## Testing

- **Unit/Component**: Vitest 2.1.8 + Testing Library
- **E2E**: Playwright 1.49.1
- **Type checking**: TypeScript 5.9.3 (strict mode)
- **Linting**: ESLint 10.14.0 with React hooks plugin

## Known Limitations

1. No React Query/TanStack Query for server-state caching
2. Some pages use direct fetch instead of centralized API client
3. 6 ESLint warnings (React hooks exhaustive-deps) in large feature pages
4. Some components are very large (InstructorProfilePage.tsx > 2000 lines)
5. No virtualization for large lists
6. PWA scope may need verification (`/client/` vs `/`)