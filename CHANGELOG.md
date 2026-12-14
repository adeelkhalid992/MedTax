# Changelog

All notable changes to MedTax.

## [Unreleased]

### Fixed

- **CI integration tests:** `MedTaxWebApplicationFactory` uses in-memory persistence (no SQL on startup); `Testing` env allows demo login; FluentValidation errors return HTTP 400; fiscal/outbox and revenue tests isolate shared in-memory state.

### Added
- **Invoice drafts** — save as `DRAFT-*`, edit with optimistic concurrency, finalize to `INV-*` and enqueue FBR/PRA (no fiscal submission while draft)
- Migration `015_billing_draft_lifecycle.sql` (`LifecycleStatus`, audit fields, `ROWVERSION`)
- Billing API: `POST/PUT/DELETE /api/v1/billings/{id}/draft`, `POST …/finalize`, `GET …/drafts/page`; ledger `includeDrafts` for lookup
- Operations dashboard landing page with KPIs, attention items, compliance progress
- 14-day revenue chart and invoice compliance table
- Request cancellation support in API hooks
- Migration `014_dashboard_sample_data.sql` (optional; dashboard demo data for `demo-medical`)
- API startup SQL migrator (`dbo.__MedTaxMigrations`, `Database:Migrations` config)
- Migration baseline probe for databases migrated before history table (record without re-running `001`)
- `BillingLedgerRow` compliance error messages for dashboard attention detail

### Changed
- Dashboard refactored into smaller components under `web/src/features/dashboard/`
- Dashboard layout to blend operations overview with invoice compliance view
- Shell title handling to avoid duplicate headers on dashboard

### Fixed
- Dropdown menu positioning in filter bar
- JSX syntax errors in dashboard page
- Retry handler ordering for attention items

## [0.1.0] - Dec-2026

### Added
- Initial MedTax release
- Patient registration and search
- Billing entry with service selection
- FBR fiscal posting via outbox
- PRA provincial tax calculation and submission
- Multi-tenant architecture with outlet support
- JWT authentication and role-based authorization
- Reports: ledger, compliance logs, outlet revenue

---

For detailed daily logs, see `ChangeLog/` folder.
Feature-level changelogs in `web/src/features/<name>/CHANGELOG.md`.
