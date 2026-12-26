# Frontend State Management — Alpha Medical Academy

## State Management Technologies

- **React Context**: Authentication state (`AuthContext`)
- **Component State**: `useState` for local UI state
- **Server State**: Direct fetch via centralized API client (no React Query)
- **URL State**: React Router search params for filters/pagination

## State Ownership

### Server State (Backend Data)
- Fetched on-demand via `apiRequest<T>(path, init)`
- No global cache — each component fetches independently
- Mutations trigger re-fetch via component state updates
- Auth state managed via `AuthContext`

### Application-Wide Client State
- **Theme**: `data-theme` attribute on `:root` (persisted to localStorage)
- **Locale**: i18next (persisted to localStorage)
- **Sidebar state**: Local component state in layout components
- **Access token**: In-memory variable in `api.ts` (not persisted)

### Feature-Level State
- Form state: component-local `useState`
- Filter/sort state: component-local or URL search params
- Modal/dialog state: component-local `useState`
- Tab state: component-local `useState`

### Component-Local State
- Loading states, error states, form inputs
- Toggle states (expand/collapse, show/hide)
- Pagination state

## Query Key Conventions

No React Query is used. Server data is fetched directly:
- `apiRequest<T>(path)` fetches on component mount
- Manual re-fetch on mutation success
- No cache invalidation (refetch on demand)

## Mutation Handling

1. Set loading state
2. Call `apiRequest()` with method + body
3. On success: update local state, show toast
4. On failure: show error message, don't update state
5. In `finally`: clear loading state

## Authentication Cache Cleanup

On logout:
1. `setAccessToken(null)` — clears in-memory token
2. `setUser(null)` — clears user state
3. `ClearRefreshCookie()` — server clears refresh cookie
4. Client-side `finally` block ensures cleanup even on server errors

## Recommended Patterns

- Keep state as close to where it's used as possible
- Avoid duplicating server data in client state
- Use `useState` for UI state, `useMemo` for derived values
- Use `useCallback` only for stable callback references passed to memoized children
- Prefer URL search params for shareable filter/sort state