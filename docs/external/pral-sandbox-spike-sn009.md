# PRAL sandbox spike — hospital service line (SN009+)

**Goal:** Record payload shape for clinic/hospital **service** invoice before MedTax mapper hardening.

## Prerequisites

- IRIS sandbox Bearer token (5-year)
- Static IP whitelisted on FBR gateway
- Assign **scenarioId** SN009–SN025 per FBR sandbox PDF (services)

## Spike steps

1. `GET https://gw.fbr.gov.pk/pdi/v2/HS_UOM` — confirm service HS/UOM for test code.
2. Build minimal **Sale Invoice** JSON (DI v1.12):
   - `sellerNTNCNIC`, `sellerBusinessName`, `sellerProvince`, `sellerAddress`
   - `buyerNTNCNIC` = patient CNIC (13 digits) or empty pattern for walk-in
   - `buyerRegistrationType` = `Unregistered` (sandbox: match buyer profile — error 0053)
   - Single line: `hsCode`, `productDescription`, `quantity`, `rate`, `salesTaxApplicable`, `saleType`
3. `POST https://gw.fbr.gov.pk/di_data/v1/di/postinvoicedata_sb`
4. Log full request/response in `docs/external/spike-logs/` (gitignored secrets).

## MedTax mapper

`Pakistan.Fiscal.Core.Mapping.MedicalDiMapper` maps `FiscalDocument` → DI payload for service lines (no carton/UOM retail fields).

## Goods line (hospital B2B)

Reuse DI goods shape from InvoiceHub `FbrDiV112PayloadMapper` when `LineType = Goods` (extend `MedicalDiMapper` as needed).

## Open questions (track in compliance decision log)

- Combined goods + services in one PRAL post vs split posts
- Minimum buyer fields when patient CNIC withheld for privacy