# MedTax Web Design System

MedTax uses **shadcn/ui** components (copied into the repo) with **Tailwind CSS v4** and CSS variables for theming. No runtime UI library is loaded.

## Theme

- Storage key: `medtax-theme` (`light` | `dark` | `system`)
- Provider: `next-themes` on `document.documentElement` with `class` strategy
- Flash prevention: inline script in `web/index.html` before React loads

### Changing colors globally

Edit `web/src/styles/globals.css`:

- `--primary`, `--background`, semantic tokens (`--success`, `--warning`, `--destructive`)
- FBR / PRA section surfaces: `--fbr`, `--fbr-border`, `--pra`, `--pra-border`

### Changing border radius globally

Edit `--radius` in `globals.css`. Derived tokens:

- `--radius-sm`, `--radius-md`, `--radius-lg`, `--radius-xl`

All shadcn controls and cards consume these via Tailwind theme mapping (`@theme inline`).

## Layout

- **Authenticated:** `AppShell` + fixed sidebar (desktop), `Sheet` drawer (mobile `< lg`)
- **Login:** centered `Card` on `bg-muted/40`
- **Content width:** `max-w-7xl` main column; **Dashboard** and **Billing** use `max-w-screen-2xl`; feature pages are full width inside that column (no extra `max-w-*` wrapper unless readability requires it)

## UI label title case

Short labels (buttons, fields, column headers, step titles) use Chicago-style title case via `toUiLabel()` (`web/src/lib/text/uiLabelCase.ts`). Applied automatically on `Button`, `Label`, and `TableHead` string children. See repo rule `.cursor/rules/ui-label-case.mdc`.

## Components (source)

| Area | Path |
|------|------|
| shadcn primitives | `web/src/components/ui/` |
| App shell | `web/src/components/layout/` |
| Confirm dialogs | `web/src/components/ConfirmDialog.tsx` |
| Loading skeletons | `web/src/components/skeletons/` |
| Empty states | `web/src/components/EmptyState.tsx` |
| FBR badge mapping | `web/src/lib/fiscalStatus.ts` |

## Label copy

- **Title case** for field labels, table headers, section titles, and short control text (see `.cursor/rules/ui-label-copy.mdc`).
- `Label` and `TableHead` auto-format string children via `web/src/lib/text/uiLabelCase.ts` (`toUiLabel`).
- Minor words stay lowercase unless first/last in the phrase (`of`, `to`, `in`, etc.). Preserve acronyms (FBR, PRA, CNIC, MR#, UTC).

## Patterns

- **Confirmations:** `ConfirmDialog` (never `window.confirm`)
- **Async feedback:** `sonner` toasts (`toast.success` / `toast.error`)
- **Grid loading:** page-specific skeletons (`DashboardSkeleton`, `TableSkeleton`, etc.)
- **Print:** `.invoice-print` inside invoice dialog; global print rules in `globals.css`
- **Page chrome:** `web/src/components/PageHeader.tsx` — title, description, primary/secondary action slots
- **Progressive disclosure:** `web/src/components/CollapsibleSection.tsx` — collapsed-by-default secondary panels
- **Patient pick / register:** `PatientSearchCombobox`, `PatientRegisterSheet`, `PatientRegisterFormFields` under `web/src/features/patients/components/`
- **Admin CRUD:** data table on page; **Add** / **Edit** in `Dialog`; focus returns to trigger after close
- **Responsive registration:** `PatientRegisterSheet` uses `Dialog` (lg+) and `Sheet` side=bottom on smaller viewports
- **Operations flows:** [OPERATIONS_UX_FLOWS.md](./OPERATIONS_UX_FLOWS.md)

## Verification checklist

- `npm run build` in `web/`
- Theme toggle: light / dark / system, reload without flash
- Sidebar navigation and mobile drawer
- Dashboard, Reports, Billing, Patients flows
- Invoice print preview (only receipt content)
- FBR production switch uses confirmation dialog (Settings)