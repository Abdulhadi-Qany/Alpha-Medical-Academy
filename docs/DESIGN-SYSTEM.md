# Alpha Medical Academy — Design System

## Brand Identity

- **Platform Name**: Alpha Medical Academy
- **Tagline**: Learn Medicine. Advance Knowledge. Transform Healthcare.
- **Dari Script**: الفاء میډیکل اکاډمی
- **Visual Direction**: Modern Clinical Elegance

## Design Principles

1. **Professional** — Medical education platform, not a hospital management system
2. **Modern** — Clean, contemporary aesthetic with controlled use of color and shadow
3. **Accessible** — WCAG 2.2 AA compliant, keyboard navigation, screen reader support
4. **Responsive** — Mobile-first, adaptive layouts across all screen sizes
5. **Consistent** — Shared tokens and components, no scattered hardcoded values
6. **Calm** — Low-glare dark theme, comfortable for extended learning sessions
7. **Trustworthy** — Clean typography, clear hierarchy, professional color palette

## Color Tokens

### Brand Colors
| Token | Value | Usage |
|---|---|---|
| `--color-brand-primary` | #0B6F6A | Primary actions, links, brand elements |
| `--color-brand-primary-hover` | #075653 | Primary action hover state |
| `--color-brand-primary-light` | #E4F1EE | Primary subtle background |
| `--color-brand-accent` | #D9A441 | Gold accent (secondary, not primary actions) |
| `--color-brand-accent-hover` | #E5B65A | Accent hover state |
| `--color-brand-accent-light` | #FBF3E2 | Accent subtle background |

### Semantic Colors (Light Theme)
| Token | Value | Usage |
|---|---|---|
| `--color-bg-primary` | #F5F8F7 | Main page background |
| `--color-bg-secondary` | #FFFFFF | Surface/card background |
| `--color-bg-tertiary` | #E4F1EE | Elevated/secondary surface |
| `--color-bg-elevated` | #E4F1EE | Elevated surface (menus, dropdowns) |
| `--color-text-primary` | #183331 | Main body text |
| `--color-text-secondary` | #637775 | Secondary/supporting text |
| `--color-text-tertiary` | #8A9B99 | Muted/disabled text |
| `--color-border-default` | #DCE7E4 | Default border color |
| `--color-border-subtle` | #ECF1F0 | Subtle borders |
| `--color-border-strong` | #C3D2CF | Strong emphasis borders |
| `--color-border-focus` | #0B6F6A | Focus ring color |

### Status Colors
| Token | Value | Usage |
|---|---|---|
| `--color-status-success` | #16845B | Success states |
| `--color-status-warning` | #B7791F | Warning states |
| `--color-status-error` | #C43D4B | Error states |
| `--color-status-info` | #0B6F6A | Information states |

### Dark Theme
Dark theme uses `:root[data-theme='dark']` selector with:
- Background: #0B1919 (deep dark teal)
- Surface: #112625
- Text: #F1F7F5 (near white)
- Primary: #45B8AA (lighter teal for dark mode)
- Borders: #294341 (subtle dark borders)

### Legacy Aliases
Existing component styles use legacy aliases (`--blue`, `--teal`, `--gold`, `--paper`, `--canvas`, `--ink`, `--muted`, `--red`, `--green`) that map to the semantic tokens for backward compatibility.

## Typography

### Font Families
| Token | Value |
|---|---|
| `--font-family-sans` | Plus Jakarta Sans, Segoe UI, Inter, system-ui, sans-serif |
| `--font-family-sans-arabic` | Vazirmatn, Noto Sans Arabic, Segoe UI, Tahoma, sans-serif |

### Font Sizes
| Token | Value | Pixels |
|---|---|---|
| `--font-size-xs` | 0.6875rem | 11px |
| `--font-size-sm` | 0.8125rem | 13px |
| `--font-size-base` | 0.9375rem | 15px |
| `--font-size-lg` | 1.0625rem | 17px |
| `--font-size-xl` | 1.25rem | 20px |
| `--font-size-2xl` | 1.5rem | 24px |
| `--font-size-3xl` | 2rem | 32px |
| `--font-size-4xl` | 2.5rem | 40px |
| `--font-size-5xl` | 3rem | 48px |

### Font Weights
| Token | Value |
|---|---|
| `--font-weight-normal` | 400 |
| `--font-weight-medium` | 500 |
| `--font-weight-semibold` | 600 |
| `--font-weight-bold` | 700 |

### Line Heights
| Token | Value |
|---|---|
| `--line-height-tight` | 1.2 |
| `--line-height-normal` | 1.5 |
| `--line-height-relaxed` | 1.75 |

## Spacing (8px rhythm)

| Token | Value | Pixels |
|---|---|---|
| `--space-0` | 0 | 0px |
| `--space-1` | 0.25rem | 4px |
| `--space-2` | 0.5rem | 8px |
| `--space-3` | 0.75rem | 12px |
| `--space-4` | 1rem | 16px |
| `--space-5` | 1.25rem | 20px |
| `--space-6` | 1.5rem | 24px |
| `--space-8` | 2rem | 32px |
| `--space-10` | 2.5rem | 40px |
| `--space-12` | 3rem | 48px |
| `--space-16` | 4rem | 64px |

## Border Radius

| Token | Value |
|---|---|
| `--radius-sm` | 4px |
| `--radius-md` | 8px |
| `--radius-lg` | 12px |
| `--radius-xl` | 16px |
| `--radius-full` | 9999px |

## Shadows

| Token | Value |
|---|---|
| `--shadow-xs` | 0 1px 2px rgba(24, 51, 49, 0.04) |
| `--shadow-sm` | 0 2px 4px rgba(24, 51, 49, 0.06) |
| `--shadow-md` | 0 4px 12px rgba(24, 51, 49, 0.08) |
| `--shadow-lg` | 0 8px 24px rgba(24, 51, 49, 0.10) |
| `--shadow-xl` | 0 16px 48px rgba(24, 51, 49, 0.12) |

## Transitions

| Token | Value |
|---|---|
| `--transition-fast` | 120ms ease |
| `--transition-base` | 200ms ease |
| `--transition-slow` | 300ms ease |

## Z-Index Scale

| Token | Value |
|---|---|
| `--z-dropdown` | 100 |
| `--z-sticky` | 200 |
| `--z-modal-backdrop` | 1000 |
| `--z-modal` | 1010 |
| `--z-toast` | 1100 |
| `--z-tooltip` | 1200 |

## Breakpoints

| Token | Value |
|---|---|
| `--breakpoint-sm` | 480px |
| `--breakpoint-md` | 768px |
| `--breakpoint-lg` | 1024px |
| `--breakpoint-xl` | 1280px |
| `--breakpoint-2xl` | 1536px |

## Layout Constants

| Token | Value |
|---|---|
| `--header-height` | 76px |
| `--sidebar-width` | 260px |
| `--container-max` | 1200px |
| `--container-padding` | 1.5rem |

## RTL Support

- CSS logical properties used where possible
- `:root[dir='rtl']` sets `--direction: rtl`, `--dir-start: right`, `--dir-end: left`
- Arabic/Dari/Pashto font family: Vazirmatn, Noto Sans Arabic, Segoe UI, Tahoma
- Language attribute switching: `html[lang='fa']`, `html[lang='ps']`, `html[lang='prs']`

## Accessibility

- `:focus-visible` outline with 2px solid focus color
- `prefers-reduced-motion` media query disables animations
- `.sr-only` and `.visually-hidden` utility classes
- Semantic HTML structure
- ARIA labels on interactive elements
- Color contrast meeting WCAG 2.2 AA

## Tailwind Integration

Tailwind CSS is configured with custom color palette mapped to CSS variables:
- `brand.*` → brand colors
- `bg.*` → background colors
- `text.*` → text colors
- `border.*` → border colors
- `status.*` → status colors
- Dark mode: `class` strategy

## Files

- **Tokens**: `src/theme/tokens.css`
- **Global styles**: `src/index.css`
- **Tailwind config**: `tailwind.config.js`
- **Vite config**: `vite.config.ts`