# Component Design Guide — Alpha Medical Academy

## Buttons

### Variants
- **Primary**: `--color-brand-primary` background, white text, 8px radius
- **Secondary**: `--color-bg-tertiary` background, `--color-text-primary` text
- **Outline**: transparent background, `--color-border-default` border
- **Ghost**: transparent background, no border, hover shows `--color-bg-tertiary`
- **Destructive**: `--color-status-error` background, white text
- **Icon**: square padding, no text, icon only
- **Link**: no background, underline on hover

### States
- Default, Hover, Active, Focus-visible, Disabled, Loading
- Focus: 2px solid `--color-border-focus` outline, 2px offset
- Disabled: `--color-disabled` text, reduced opacity
- Loading: spinner replacing text, disabled interaction

### Sizing
- Small: 32px height, 12px horizontal padding
- Medium: 40px height, 16px horizontal padding (default)
- Large: 48px height, 20px horizontal padding

## Cards

### Structure
1. Header (optional title + action)
2. Content area
3. Footer (optional metadata + actions)

### Variants
- **Stat card**: compact, number + label
- **Course card**: image + title + metadata + action
- **Info card**: title + description + optional icon
- **Settings card**: section header + form content
- **Empty state card**: icon + message + action

### Visual Rules
- Border: 1px solid `--color-border-default`
- Radius: `--radius-lg` (12px)
- Padding: `--space-6` (24px)
- Shadow: `--shadow-sm` (light), `--shadow-md` (dark)
- Hover: slight elevation increase on interactive cards

## Inputs

### Types
- Text, Email, Password, Number, Search, Textarea, Select, Date, Checkbox, Radio, Switch, File Upload

### States
- Default, Focus, Error, Disabled, Read-only
- Focus: 2px solid `--color-border-focus` outline
- Error: `--color-border-error` border + error message below
- Disabled: `--color-disabled` text, `--color-bg-tertiary` background

### Rules
- Always use labels (not just placeholders)
- Helper text below input
- Error messages in `--color-status-error`
- Consistent 40px height for single-line inputs

## Tables

### Structure
- Header row: `--color-bg-tertiary` background, `--font-weight-semibold`
- Body rows: alternating `--color-bg-primary` / `--color-bg-secondary`
- Hover: `--color-bg-hover`
- Borders: `--color-border-subtle`

### Responsive
- Horizontal scroll on small screens
- Hidden columns on mobile where needed
- Sticky header on scroll
- Action buttons in last column

## Modals & Dialogs

### Structure
- Backdrop: `--color-overlay`
- Modal: `--color-bg-secondary`, `--radius-lg`, `--shadow-xl`
- Header: title + close button
- Body: scrollable content
- Footer: action buttons (right-aligned LTR, left-aligned RTL)

### Behavior
- Focus trap inside modal
- Escape key closes
- Click outside closes (configurable)
- `z-index: --z-modal`

## Badges & Status

### Variants
- Success: `--color-status-success` on `--color-status-success-bg`
- Warning: `--color-status-warning` on `--color-status-warning-bg`
- Error: `--color-status-error` on `--color-status-error-bg`
- Info: `--color-status-info` on `--color-status-info-bg`

### Rules
- Pill shape (`--radius-full`)
- Small font size (`--font-size-xs`)
- Bold font weight
- 4px 8px padding

## Loading States

- Skeleton loaders for content placeholders
- Spinner for button loading and inline actions
- Progress bars for file uploads
- Pulse animation (respects `prefers-reduced-motion`)

## Empty States

- Icon (muted)
- Title (semibold)
- Description (secondary text)
- Action button (optional)

## Toast Notifications

- Position: top-right (LTR), top-left (RTL)
- Auto-dismiss: 5 seconds
- Variants: success, warning, error, info
- `z-index: --z-toast`
- Dismissible via close button