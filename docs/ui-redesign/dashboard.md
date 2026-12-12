# Dashboard UI (Operations)

## Layout

The Operations tab composes focused components under `web/src/features/dashboard/`:

| Component | Role |
|-----------|------|
| `DashboardPage.tsx` | Page shell and section order |
| `hooks/useDashboardPage.ts` | Data load, filters, derived KPIs |
| `DashboardHeader` | Title, period subtitle, actions |
| `DashboardAttentionBanner` | Period close warning |
| `DashboardFilters` | Date range + outlet |
| `DashboardOperationalAlerts` | Worker health, FBR token |
| `DashboardKpiRow` | Four headline metrics |
| `DashboardNeedsAttentionCard` | Failures, outbox, FBR queue |
| `DashboardComplianceCard` | FBR/PRA progress bars |
| `DashboardInvoicesSection` | Revenue chart, period summary, ledger table |

## Typography and spacing

Uses design tokens from `web/src/styles/globals.css`:

- Page titles: `text-2xl font-semibold tracking-tight`
- KPI values: `text-2xl font-semibold tracking-tight`; labels `text-xs font-medium text-muted-foreground`
- Section titles: `text-base font-medium`
- Vertical rhythm: `space-y-6`; cards `gap-3` / `gap-4`

## Sample data

**SQL (local / staging):** migration `014_dashboard_sample_data.sql` runs automatically when the API starts (`Database:Migrations:IncludeOptionalSeeds=true`).

**Production:** skip optional seeds:

```powershell
.\scripts\apply-migrations.ps1 -IncludeOptionalSeeds:$false
```

```bash
INCLUDE_OPTIONAL_SEEDS=0 ./scripts/apply-migrations.sh
```

**In-memory API (no SQL):** demo billings seed automatically on startup via `InMemoryDashboardDemoSeedHostedService`.

Data is scoped to demo tenant `11111111-1111-1111-1111-111111111111` (`demo-medical`).

## Business dates

Dashboard filter defaults and the 14-day revenue chart use Pakistan calendar days via `web/src/lib/businessCalendar.ts` (`Asia/Karachi`).