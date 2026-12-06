# PRA eIMS (Punjab) — registration and API notes

**Portal:** https://eims.pra.punjab.gov.pk  
**Status:** Client stub in `MedTax.Infrastructure.Provincial.PraEimsClient` — **mock mode default** (`Pra:UseMockClient`). Set `Pra:BaseUrl` + env `PRA_EIMS_API_KEY` after live registration.

## Operator checklist

1. Register the hospital/clinic NTN on PRA eIMS (business profile, turnover declaration).
2. If turnover > Rs 10M, eIMS integration is mandatory for taxable services.
3. Obtain API / integration credentials from PRA support (shape varies; confirm JSON vs XML).
4. Whitelist outbound IP if required (same concern as FBR PRAL).

## Expected integration shape (to confirm with PRA)

Document field names after first sandbox post. Placeholder mapping:

| MedTax field | PRA eIMS (TBD) |
|--------------------|----------------|
| Seller NTN | `sellerRegistrationNo` |
| Invoice number | `invoiceNo` |
| Invoice date | `invoiceDate` |
| Service description | `serviceDescription` |
| Taxable amount | `taxableAmount` |
| Tax rate (16%) | `taxRate` |
| Tax amount | `taxAmount` |

## MedTax configuration

Per-tenant `ProvincialRail` = `PRA` stores encrypted credentials in `fiscal.TenantProvincialSettings` (see migration `002_core_schema.sql`).

## Runtime

- Outbox message `ProvincialPost` when Punjab provincial tax &gt; 0 (`SubmitToProvincial` on billing).
- Audit: `fiscal.ProvincialSubmissions` (migration `005`), report `GET /api/v1/reports/provincial-log`.
- Live HTTP: `POST {BaseUrl}/api/v1/invoices` with Bearer `PRA_EIMS_API_KEY` (field names placeholder — confirm with PRA).