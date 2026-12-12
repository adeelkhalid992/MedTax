# Changelog

## [Unreleased]

### Added
- Dashboard split into focused components (`hooks/useDashboardPage`, KPI, attention, compliance, invoices sections)
- `lib/businessCalendar.ts` for Pakistan date-only defaults and revenue chart
- Ledger API fields `latestFiscalErrorMessage` / `latestProvincialErrorMessage` for attention-card detail text

### Changed
- Operations dashboard styling aligned to shared typography and 8px spacing scale
- Dashboard **date range** and **outlet** filters (aligned with Reports); period metrics and outlet revenue honor `from` / `to` / `outletId`
- Dashboard **worker health** via `GET /api/v1/ops/worker-health` — warns when outbox is pending but workers are down or stale
- **Drill-down to Reports** for FBR/PRA failures (matching date/outlet filters, ledger + PRA log)
- **FBR pending** card → billing ledger filtered to queued FBR (invoice + credit note)
- **Outbox pending** → ledger **action-needed** filter; worker alert when FBR queue + unhealthy workers
- FBR token alert → **Open FBR settings** (admin); worker alert points to `docs/operations/OUTBOX_AND_WORKERS.md`
- Non-admin FBR token alert → ask tenant admin to renew in Settings
- **FBR failed** → **Open FBR log** (failures filter); **FBR compliance** panel on dashboard
- **PRA failed** card → **Open PRA log**; worker alert points to **Help** tab