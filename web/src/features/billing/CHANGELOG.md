# Changelog

## [Unreleased]

### Changed
- **Invoice lookup** — debounced search with request cancellation, paged API (`billing-ledger/page`), infinite scroll (10 per page), match count summary
- **Recent + lookup** — side-by-side collapsible panels on Billing; both collapsed by default
- **Invoice preview** — right column spans patient + services height; create actions below line grid
- **Service lines footer** — sticky totals (items, quantity, amount) when at least one valid line exists
- **Billing layout** — full content width on Billing tab; service lines table scrolls after five rows
- **Outlet/catalog selects** — show outlet/service name in trigger (not raw id)
- **New invoice UI** — three-step layout (patient, services table, sticky review panel) aligned with operations mockup; split into `NewInvoicePage`, step components, and `useNewInvoicePage`
- **Recent invoices** — compact list rows; date range uses Pakistan business calendar (`todayInPakistan`)

### Added
- **Save draft** — persist invoice as `DRAFT-*`, edit later, **Create invoice** finalizes and queues FBR/PRA
- **Draft invoices** side panel + **Draft** badge in invoice lookup; resume edit from list or `#billing?draft={id}`
- Draft API: `POST/PUT/DELETE /api/v1/billings/.../draft`, `POST …/finalize`, `GET …/drafts/page`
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