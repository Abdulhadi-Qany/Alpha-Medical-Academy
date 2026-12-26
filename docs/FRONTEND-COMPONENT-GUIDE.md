# Frontend Component Guide — Alpha Medical Academy

## Shared UI Components

Location: `src/components/ui/`

### Core Components

| Component | Description |
|---|---|
| Button | Primary, secondary, outline, ghost, destructive variants |
| Card | Container with header, content, footer sections |
| Input | Text, email, password, number, search inputs |
| Textarea | Multi-line text input |
| Select | Dropdown selection |
| Checkbox | Boolean toggle |
| Radio | Single selection from group |
| Badge | Status indicators |
| Avatar | User profile image |
| Modal | Dialog overlay |
| Dropdown | Menu/dropdown |
| Tooltip | Hover information |
| Tabs | Tab navigation |
| Table | Data table with sorting |
| Pagination | Page navigation |
| Breadcrumbs | Page hierarchy (page header only) |
| Alert | Inline notifications |
| Toast | Transient notifications |
| Skeleton | Loading placeholder |
| Spinner | Loading indicator |
| EmptyState | No data display |
| ErrorState | Error display |

## Component Naming

- PascalCase for component names
- kebab-case for file names
- Props interface: `ComponentNameProps`
- Variants via enum/union type

## Component Props

- Use explicit prop interfaces
- Prefer composition over configuration
- Use `React.ForwardRef` for form elements
- Include `className` prop for style overrides
- Include `children` for wrapper components

## Reuse Guidelines

1. Place genuinely reusable components in `src/components/ui/`
2. Place feature-specific components in their feature directory
3. Don't create shared components for single-use markup
4. Consolidate only when it improves maintainability
5. Verify import paths against actual filesystem

## Import Conventions

- Use relative imports (no path aliases configured for components)
- Shared UI: `../../components/ui` (from features)
- Shared UI: `../components/ui` (from pages)
- Hooks: `../../hooks` or `../hooks`

## Styling Conventions

- Tailwind utility classes for layout and spacing
- CSS custom properties for colors and design tokens
- Component-specific CSS files for complex styles
- No inline styles except for dynamic values
- Dark mode via `data-theme` attribute on root

## Accessibility Requirements

- Semantic HTML elements (button, nav, main, etc.)
- ARIA labels on interactive elements
- Focus visible styles
- Keyboard navigation support
- Screen reader announcements for dynamic content
- Color contrast WCAG AA (4.5:1 for text)

## Page and Feature Component Responsibilities

- **Pages**: Route-level components, data fetching, layout composition
- **Features**: Domain-specific components, business logic
- **Shared UI**: Reusable presentation components
- **Layouts**: Application shell (header, sidebar, footer)
- **Hooks**: Reusable stateful logic