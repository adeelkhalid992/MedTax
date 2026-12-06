# Changelog

## [Unreleased]

### Added
- Report API clients (billing ledger planned in UI)
- Billing ledger **outlet** filter + CSV export respects `outletId`
- Service-wise revenue **outlet** filter + CSV export respects `outletId`
- Unified **date + outlet** filter bar for ledger and service revenue (CSV exports included)
- Billing ledger **credit summary** (`creditNoteCount`, credited total, partial flag) in UI and CSV export
- Billing ledger **PRA** column (`invoicePraFailed`) with **Retry PRA** in Actions; CSV `PraInvoiceStatus`
- Billing ledger **credit PRA** (`creditNotePraFailed`, **Retry credit PRA**); CSV `PraCreditStatus`; horizontal scroll on ledger table
- Billing ledger **credit FBR** (`latestCreditNoteFiscalStatus`, **Retry credit FBR**); CSV `CreditNoteFiscalStatus`; FBR column shows Inv/Cr
- **Dashboard navigation**: failure filters on billing ledger and PRA log (`reportsNavigation.ts`)
- Billing ledger **MR#** + **Bill** → Patients-style prefill on Billing tab (`patientId` on ledger rows)
- Billing ledger **search** (invoice / patient / MR#) and **FBR pending** filter from dashboard
- **Export filtered CSV** (client-side) when search or ledger filter is active; **action-needed** filter for outbox drill-down
- **Export failures CSV** for PRA log when **Failures only** is checked
- FBR submission log **Failures only** + **Export failures CSV**
- Dashboard navigation → **fiscal-log** with `fiscalLogFailuresOnly`
- Billing ledger **server-side** search (`search` query: invoice, patient name, MR#) and **`patientId`** filter; CSV export uses the same query params; dashboard navigation can pass `patientId` / `ledgerSearch`