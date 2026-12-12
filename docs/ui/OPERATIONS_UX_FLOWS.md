# MedTax operations UX flows

This document describes how the MedTax web app is organized for **billing clerks** and **tax submitters** (FBR/PRA compliance).

## Persona and daily loop

**Primary loop (most of the day):**

1. Open **Billing** (sidebar or Dashboard quick action).
2. Find patient (search) or **quick-register** a walk-in inline on the billing form.
3. Add service lines from the catalog.
4. **Create invoice** or **Create & print**.
5. Form resets (outlet stays selected; focus returns to patient search) for the next walk-in.

**Secondary tasks:**

- **Patients** — find someone, view history (sheet), register without billing (header action).
- **Reports → Billing ledger** — retry FBR/PRA, export CSV.
- **Reports → Compliance logs** — submission logs with FBR/PRA filter.
- **Dashboard** — today’s numbers, worker/FBR alerts, jump to failures.

## Screen map

| Tab | Purpose |
|-----|---------|
| Dashboard | Quick actions, alerts, today KPIs, period compliance |
| Billing | New invoice (primary), recent invoices, collapsed invoice lookup |
| Patients | Find & bill; register via responsive sheet |
| Reports | Tabs: Ledger (default), Compliance logs, Services |
| Admin | Catalog / Outlets / Users — list first, add/edit in dialog |

Sidebar order (Operations): Dashboard → Billing → Patients → Reports.

## Patterns

### Register patient

- **Patients page:** primary **Register patient** opens `PatientRegisterSheet` (dialog on desktop, bottom sheet on mobile).
- **Billing page:** no match → inline quick-register **or** header/sheet register; success auto-selects patient.

### Batch billing

After a successful create:

- Patient and lines clear.
- **Outlet is remembered** (`localStorage` via billing outlet helpers).
- Patient search receives focus.
- Optional **Create & print** opens the receipt modal.

### Reports tabs

- **Billing ledger** — operational table with retries (default when drilling from dashboard).
- **Compliance logs** — FBR and PRA submission logs; sub-filter All / FBR / PRA.
- **Services** — service-wise revenue (accounting view).

Drill-down navigation from Dashboard passes `reportsTab` and filters via `ReportsNavigation`.

## Keyboard shortcuts

| Shortcut | Action |
|----------|--------|
| `Ctrl+N` / `Cmd+N` | Go to Billing (new invoice) |
| `Ctrl+P` / `Cmd+P` | On Billing tab: open receipt modal if last invoice exists |
| `Escape` | Close dialogs/sheets (handled by Base UI primitives) |

Shortcuts are ignored while focus is in an input, textarea, or select.

## Shared components

- `PageHeader` — title, description, primary/secondary actions.
- `CollapsibleSection` — secondary panels (e.g. invoice lookup).
- `PatientSearchCombobox` — debounced search, inline quick-register.
- `PatientRegisterSheet` — responsive registration.
- `AppNavigationProvider` — `goToTab`, `billPatient`, `openReports` (optional hook: `useAppNavigation`).

See also [DESIGN_SYSTEM.md](./DESIGN_SYSTEM.md).