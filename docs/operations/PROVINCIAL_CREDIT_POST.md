# Punjab PRA credit notes (`ProvincialCreditPost`)

When a **credit note** reverses part or all of a Punjab taxable invoice, the workers may enqueue **`ProvincialCreditPost`** so PRA eIMS receives a matching credit.

## When it runs

- Credit note **`TaxAmount` > 0** and patient province is **Punjab**.
- Original invoice had a **successful** `PRA` submission (latest rail `PRA` on the original billing). If the original was never posted, the worker records a failed `PRA-CREDIT` row with error `pra_original_not_posted`.

## Outbox payload

```json
{ "CreditNoteId": "<guid>", "TenantId": "<guid>" }
```

## UI and retries

- **Reports → Billing ledger**: **Cr:** PRA line and **Retry credit PRA** when the latest credit failed.
- **Reports → PRA log**: rail **`PRA-CREDIT`**; use **Retry PRA** (targets `retryBillingId` on the log row).
- **Invoice detail**: credit-note PRA status when applicable.

API: `POST /api/v1/billings/{originalBillingId}/credit-note/retry-pra`

## Configuration

Same worker and mock/live client as invoice PRA (`ProcessProvincialPostHandler`). Environment:

- `PRA_EIMS_API_KEY` (optional in dev; mock client when PRA base URL is not configured)
- `Pra:BaseUrl` in Workers configuration for live PRA

See `docs/operations/FBR_PRA_RETRIES.md` and `docs/operations/OUTBOX_AND_WORKERS.md`.