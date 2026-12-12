# Pakistan province & district reference

Patient registration and FBR buyer fields use **canonical province and district names** aligned with PBS administrative districts (March 2023 baseline, with post-census updates).

## Source of truth (database)

| Artifact | Path |
|----------|------|
| **SQL schema + seed** | `database/migrations/013_pakistan_geo_reference.sql` |
| Tables | `ref.Provinces`, `ref.Districts` |

Apply with `scripts/apply-migrations.ps1` (or your usual SQL migration process). The API loads this data at startup via `SqlGeoReferenceRepository`.

**In-memory local dev** (no connection string): uses the same names from an embedded copy in `Pakistan.Fiscal.Core` only so `dotnet run` works without SQL. Production and Docker should use SQL + migration `013`.

To regenerate migration SQL after editing the embedded dev mirror (optional):

```bash
node scripts/generate-geo-migration.mjs
```

## API

- `GET /api/v1/reference/provinces` — all provinces/territories
- `GET /api/v1/reference/provinces/{province}/districts` — districts for the selected province

Both require an authenticated tenant user (Admin or Billing Clerk). Data is read from `ref.*` when SQL is configured.

## UI

`ProvinceDistrictFields` loads provinces on mount and districts when the province changes. Used on **Patient registration**; reuse anywhere province/district pairs are collected.

Validation on `RegisterPatient` uses `IGeoReferenceService`, backed by the same snapshot as the API.