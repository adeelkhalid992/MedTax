# FBR and PRA retries

Fiscal posting is **asynchronous**. The API never calls FBR/PRA directly from HTTP handlers; it enqueues outbox messages consumed by **MedTax.Workers**.

**Draft invoices** are internal only: saving or editing a draft does **not** enqueue FBR/PRA. Outbox messages are created when a draft is **finalized** (Create invoice) or when a billing is created directly without a prior draft.

## Where to retry in the UI

| Symptom | Where | Action |
|--------|--------|--------|
| Invoice FBR failed | Reports → Billing ledger | **Retry FBR** |
| Credit note FBR failed | Reports → Billing ledger | **Retry credit FBR** |
| Punjab PRA invoice failed | Reports → Billing ledger or PRA log | **Retry PRA** |
| Punjab PRA credit failed | Reports → Billing ledger or PRA log | **Retry credit PRA** |

Credit-note PRA flow and `pra_original_not_posted`: see `docs/operations/PROVINCIAL_CREDIT_POST.md`.
| Invoice detail | Billing → open invoice | **Retry invoice FBR / PRA** (when applicable) |

Dashboard **FBR failed**, **PRA failed**, **FBR pending**, and **Outbox pending** cards jump to Reports with filters applied (same date/outlet as the dashboard).

## API endpoints (billing clerk+)

| Action | Method |
|--------|--------|
| Retry invoice FBR | `POST /api/v1/billings/{id}/retry-fbr` |
| Retry invoice PRA | `POST /api/v1/billings/{id}/retry-pra` |
| Retry credit FBR | `POST /api/v1/billings/{id}/credit-note/retry-fbr` |
| Retry credit PRA | `POST /api/v1/billings/{id}/credit-note/retry-pra` |

Each retry sets fiscal/provincial state back to **pending** where needed and enqueues:

- `FiscalPost` / `FiscalCreditPost`
- `ProvincialPost` / `ProvincialCreditPost`

## Checklist before retrying

1. **Workers running** — see `docs/operations/OUTBOX_AND_WORKERS.md`.
2. **FBR token valid** — dashboard token alert; admins renew under **Settings → FBR credentials**.
3. **PRA** — Punjab taxable invoices; mock client until `Pra:BaseUrl` / `PRA_EIMS_API_KEY` are configured for production-like runs.

## Logs and export

- **FBR submission log** and **PRA submission log** on Reports (filter **Failures only**, export failures CSV).
- Full-period CSV exports use the same date range as the Reports filter bar (submission date UTC for logs; invoice date for ledger).