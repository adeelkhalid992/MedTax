# Changelog

## [Unreleased]

### Added
- Billing create API client
- Billing entry form with patient search, Punjab tax preview, FBR queue option
- Client-side totals aligned with `BillingCalculations`
- Invoice detail: issue full credit note; **Retry credit FBR** when credit note FBR status is Failed
- **Partial credit note** — per-line credit quantity on invoice detail; API `lines[]` on `POST …/credit-note`
- Punjab **PRA credit reversal** queued as `ProvincialCreditPost` when credited tax & original PRA was posted
- **Retry credit PRA** on invoice detail and PRA log (`PRA-CREDIT` rows)
- Invoice detail shows **credit note amount** (partial/full) and PRA credit status hint
- **Multiple credit notes** per invoice — sequential partial credits until each line is fully credited; UI uses remaining qty per line
- **Recent invoices (7 days)** on Billing tab — open receipt / credit note without leaving Billing
- **Invoice lookup by number** — `GET /api/v1/billings/by-invoice/{invoiceNumber}` + Open bar on Billing
- **Patient prefill** — from Patients tab **Bill** / **Bill now** (App-level navigation)
- **Bill** on recent invoices panel (re-bill same patient from last 7 days)
- Invoice detail **Retry invoice FBR / PRA** (same as Reports ledger) + `invoicePraFailed` on billing detail API