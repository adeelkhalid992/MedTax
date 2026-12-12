# MedTax security audit checklist

## Authentication / authorization
- [x] Tenant context via `X-Tenant-Id` middleware (`TenantMiddleware`)
- [x] JWT Bearer auth; `Admin` and `BillingClerk` roles; clerks: patients/billing/reports + catalog read; `Admin` only: users, settings, catalog write; anonymous login + health only
- [x] Service-layer tenant guard (`tenant_required`)

## PHI protection
- [x] Serilog `PhiDestructuringPolicy` masks 13-digit CNIC in logs
- [x] Column encryption for CNIC at rest (`CnicEncrypted` VARBINARY, AES-256-GCM via `ICnicProtector`; migration `004_cnic_encryption.sql`)

## Tenant isolation
- [x] RLS script `database/migrations/002_row_level_security.sql`
- [x] In-memory repositories scoped by `TenantId`
- [x] `SqlRlsIsolationTests` against Docker SQL (`14335` / `MedTax_TEST_SQL`)

## API security
- [x] FluentValidation on patient/billing commands
- [x] Parameterized Dapper when SQL repos enabled
- [x] CORS allowlist in `appsettings.json`
- [x] Production startup guard (JWT + CNIC + CORS); demo login disabled outside Development
- [x] Login rate limiting (fixed window per instance)

## Credential storage
- [x] FBR tokens via environment `FBR_SANDBOX_TOKEN` (not in repo)
- [x] AES-256-GCM at rest for `tenant.Tenants.FbrBearerTokenSandbox` (PUT `api/v1/settings/fbr-sandbox-token`; env fallback when unset)

## OWASP Top 10
- [x] A03 Injection — Dapper parameterized queries
- [x] A05 Misconfiguration — CORS restricted
- [x] A09 Logging — Serilog + PHI mask