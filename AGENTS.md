# MedTax — Agent Guide

## What is MedTax?

**Tax-compliant medical billing SaaS** for Pakistan clinics and diagnostic labs. Handles patient registration, service billing, FBR fiscal posting, and PRA (Punjab Revenue Authority) provincial tax submission.

## Business Domain

| Concept | Description |
|---------|-------------|
| Tenant | Clinic/lab organization (multi-outlet supported) |
| Outlet | Physical location within tenant |
| Patient | CNIC-identified individual receiving services |
| Invoice | Bill for services rendered; must post to FBR if ≥threshold |
| FBR | Federal Board of Revenue — real-time fiscal submission |
| PRA | Punjab Revenue Authority — provincial tax (15% on services) |

## Key Business Rules

1. **FBR posting required** when invoice total ≥ Rs 50,000
2. **PRA tax** = 15% of taxable services; posted async via outbox
3. **CNIC** is 13 digits, stored without dashes, validated on submit
4. **Invoice numbers** are sequential per outlet per day
5. **Void/cancel** requires admin role; original FBR record persists

## Solution Layout

| Layer | Path | Purpose |
|-------|------|---------|
| Domain | `src/MedTax.Domain/` | Entities, enums |
| Application | `src/MedTax.Application/` | Handlers, validators, DTOs |
| Infrastructure | `src/MedTax.Infrastructure/` | Dapper repos, SQL |
| API | `src/MedTax.API/` | HTTP endpoints, JWT auth |
| Workers | `src/MedTax.Workers/` | Outbox consumer for FBR/PRA |
| Web | `web/` | React SPA for operations |

## Commands

```powershell
# Backend
dotnet build
dotnet test
dotnet run --project src/MedTax.API

# Frontend
cd web && npm install && npm run dev
npm run build
npm run lint
```

## Non-Negotiables

1. **Tenant isolation**: Every query filters by `TenantId`
2. **FBR async**: Never post FBR synchronously from API; use outbox
3. **Money precision**: Use `BillingCalculations` for all tax/total math
4. **DateTime**: Follow `datetime-timezone.mdc` — Pakistan business day
5. **Field limits**: Sync `FieldLimits.cs` ↔ `fieldLimits.ts`

## Feature Areas

- **Dashboard**: KPIs, compliance status, attention items
- **Billing**: Invoice creation, service selection, FBR queue
- **Patients**: Registration, search, billing history
- **Reports**: Ledger, compliance logs, outlet revenue
- **Settings**: Outlets, users, FBR token management

## Docs

- `docs/operations/datetime-and-timezones.md` — timezone handling
- `docs/ui/OPERATIONS_UX_FLOWS.md` — UI patterns and flows
- `docs/ui/DESIGN_SYSTEM.md` — component guidelines
