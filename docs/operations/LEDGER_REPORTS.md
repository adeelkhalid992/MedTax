# Billing ledger reports

## API

`GET /api/v1/reports/billing-ledger` and `GET /api/v1/reports/billing-ledger/export` accept:

| Query | Purpose |
|-------|---------|
| `from`, `to` | Invoice date range (`DateOnly`) |
| `outletId` | Limit to one hospital branch |
| `patientId` | Exact patient GUID (tenant-scoped) |
| `search` | Min 2 characters; matches **invoice number**, **patient name**, or **MR#** (SQL join on `patient.Patients`) |

Failure-status filters (FBR failed, PRA failed, etc.) are applied in the **web UI** after the server returns rows, because they depend on credit-note and PRA submission state assembled in the application layer.

## Web

- **Reports → Search ledger** debounces input and refetches from the API (not client-only filtering).
- **Reset filters** clears date, outlet, search, and patient filter.
- **Export CSV** uses server export with the same date/outlet/search/patient parameters unless a **failure filter** is active (then export is client-side for the visible subset).

## Deep links

`ReportsNavigation` supports `patientId` and `ledgerSearch` when opening Reports from Dashboard or future patient flows.