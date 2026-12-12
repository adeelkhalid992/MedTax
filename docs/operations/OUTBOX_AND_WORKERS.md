# Outbox and workers

MedTax posts to **FBR (PRAL)** and **Punjab PRA** asynchronously. The API enqueues messages on save; **MedTax.Workers** processes the outbox.

## Local development

| Service | Port | Launch |
|--------|------|--------|
| API | 5080 | `dotnet run --project src/MedTax.API --launch-profile Docker` |
| Workers | 5081 | `dotnet run --project src/MedTax.Workers` |

- SQL (Docker): `127.0.0.1,14335` when using the API Docker profile.
- Dashboard **Outbox pending** and **worker health** (`GET /api/v1/ops/worker-health`) show whether messages are waiting and workers are reachable.

## Message types

| Outbox type | Purpose |
|-------------|---------|
| `FiscalPost` | Invoice FBR submission |
| `FiscalCreditPost` | Credit note FBR submission |
| `ProvincialPost` | Punjab PRA invoice |
| `ProvincialCreditPost` | Punjab PRA credit note |

## When posting stalls

1. Confirm **Workers** are running on **5081** and `/health` is healthy.
2. On **Dashboard**, use **Outbox pending → View in ledger** or **FBR pending** to find invoices needing action.
3. On **Reports**, use **Retry FBR / PRA** on failed rows after fixing tokens or configuration.
4. Renew **FBR bearer tokens** under **Settings** when the dashboard shows a token expiry alert.

See `docs/operations/FBR_PRA_RETRIES.md` for retry endpoints and UI flows.