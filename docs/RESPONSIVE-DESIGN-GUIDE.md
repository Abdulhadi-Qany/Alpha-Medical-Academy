# Responsive Design Guide — Alpha Medical Academy

## Breakpoints

| Name | Min Width | Target Devices |
|---|---|---|
| sm | 480px | Large phones |
| md | 768px | Tablets |
| lg | 1024px | Small laptops |
| xl | 1280px | Standard desktops |
| 2xl | 1536px | Large monitors |

## Container Rules

- Max width: 1200px (`--container-max`)
- Padding: 1.5rem (`--container-padding`)
- Centered with auto margins

## Grid Behavior

- Mobile: 1 column
- Tablet: 2 columns
- Desktop: 3-4 columns (dashboard grids)
- Use CSS Grid with `gap: var(--space-6)`

## Sidebar Behavior

- Desktop: Fixed sidebar, 260px width
- Tablet: Collapsible sidebar
- Mobile: Hidden, toggle via hamburger menu
- Sidebar overlays content on mobile

## Mobile Navigation

- Hamburger menu in header
- Slide-in drawer from side (direction-aware for RTL)
- Full-screen overlay on mobile
- Close on navigation or overlay click

## Table Responsiveness

- Desktop: full table with all columns
- Tablet: hide non-essential columns
- Mobile: horizontal scroll with sticky first column
- Alternative: card layout for very small screens

## Form Responsiveness

- Mobile: single column
- Tablet: 2 columns where appropriate
- Desktop: 2-3 columns for complex forms
- Full-width inputs on mobile
- Touch-friendly input heights (min 44px)

## Dialog Responsiveness

- Desktop: centered, max-width 600px
- Tablet: 90% width
- Mobile: full-screen or bottom sheet
- Scrollable content area
- Fixed header and footer

## Dashboard Grids

- Mobile: stacked cards (1 column)
- Tablet: 2 columns
- Desktop: 3-4 columns
- Consistent gap: `--space-6`
- Cards should not stretch excessively on wide screens