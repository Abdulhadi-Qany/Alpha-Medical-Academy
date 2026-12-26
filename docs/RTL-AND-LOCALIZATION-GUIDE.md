# RTL and Localization Guide — Alpha Medical Academy

## Direction Handling

- Default: LTR (`dir="ltr"`)
- RTL activated via `html[dir='rtl']` or `:root[dir='rtl']`
- CSS variables: `--direction: rtl`, `--dir-start: right`, `--dir-end: left`

## Logical CSS Properties

Prefer logical properties for RTL compatibility:
- `margin-inline-start` / `margin-inline-end`
- `padding-inline-start` / `padding-inline-end`
- `border-inline-start` / `border-inline-end`
- `inset-inline-start` / `inset-inline-end`
- `text-align: start` / `text-align: end`

## RTL Component Behavior

- Sidebar moves to right side
- Navigation order reverses
- Breadcrumbs reverse direction
- Dropdowns open from right
- Modals centered (no change)
- Tables maintain column order but text aligns right
- Pagination reverses (next/prev swap)
- Icons with directional meaning rotate 180° (use `.rtl\:rotate-180`)

## Language Support

| Language | Code | Direction | Font |
|---|---|---|---|
| English | en | LTR | Plus Jakarta Sans |
| Dari | prs/fa | RTL | Vazirmatn, Noto Sans Arabic |
| Pashto | ps | RTL | Vazirmatn, Noto Sans Arabic |

## Typography Considerations

- Arabic/Dari/Pashto use `--font-family-sans-arabic`
- Font size adjustments for Arabic scripts (slightly larger)
- Line height increases for RTL text
- Number formatting: Western Arabic numerals (0-9) for consistency

## Translation Guidelines

- Use i18next for string management
- Keys stored in `public/locales/{lang}/`
- Component text uses `useTranslation()` hook
- Pluralization handled by i18next
- Date/number formatting via Intl API

## Date and Number Formatting

- Use `Intl.DateTimeFormat` with locale
- Use `Intl.NumberFormat` with locale
- Consistent date format: YYYY-MM-DD for API, localized for display

## Known Limitations

- RTL support is foundational but not fully audited across all pages
- Some components use physical properties (left/right) that need conversion
- Charts may need RTL-specific configuration
- Third-party components may not support RTL