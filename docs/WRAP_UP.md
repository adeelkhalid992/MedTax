# MedTax — project wrap-up

**Status:** MVP **feature-complete** for hospital/clinic billing with Pakistan **FBR (PRAL)** and **Punjab PRA** hooks. Remaining work is verification, deployment configuration, and optional hygiene—not new product modules.

**Branding:** Product name **MedTax**; .NET assemblies/namespaces **`MedTax.*`**; solution **`MedTax.slnx`**. Existing SQL databases named `MedTax` continue to work—new installs use `Database=MedTax` in connection strings. Apply migration **012** if the demo tenant still uses slug `demo-hospital`.

## What is delivered

| Area | Capability |
|------|------------|
| **Tenancy & security** | JWT login, Admin / BillingClerk roles, SQL **RLS** (`tenant_id`), CNIC encryption, PHI-safe logging |
| **Patients** | Register, search, recent list, **billing history**, Bill → Billing prefill |
| **Billing** | Catalog lines, Punjab tax rules, FBR/PRA queue, receipt, **invoice lookup**, recent invoices (7d), **credit notes** (partial / multiple), detail + retries |
| **Fiscal** | Async **outbox** + **Workers** (`FiscalPost`, `FiscalCreditPost`, `ProvincialPost`, `ProvincialCreditPost`) |
| **Dashboard** | Period + outlet filters, revenue chart, FBR/PRA compliance, outbox pending, **worker health** (via API proxy), token expiry alerts → Settings |
| **Reports** | Ledger (server **search** + `patientId`), service revenue, FBR/PRA logs, retries, filtered CSV export |
| **Admin** | Catalog, outlets, users, FBR tokens (sandbox/production + expiry) |
| **Help** | In-app **Markdown** runbooks from `docs/operations/` |
| **Quality** | Unit + integration tests (in-memory); SQL/RLS tests behind `Category=SqlServer`; CI workflow |

### Solution layout

| Project | Role |
|---------|------|
| `Pakistan.Fiscal.Core` | FBR/PRAL mappers, field limits—no hospital entities |
| `MedTax.Domain` | Entities and enums |
| `MedTax.Application` | Handlers, validation, billing calculations |
| `MedTax.Infrastructure` | Dapper + RLS, provincial/FBR clients, in-memory dev stores |
| `MedTax.API` | HTTP + JWT + tenant middleware |
| `MedTax.Workers` | Outbox consumer |
| `web/` | Vite + React (feature folders, `api.ts` per area) |

---

## Go-live checklist

Use this in order before production. Detailed env vars: [security/PRODUCTION_DEPLOYMENT.md](security/PRODUCTION_DEPLOYMENT.md).

### P0 — Must do

- [ ] **SQL Server** provisioned; run migrations `database/migrations/001`–`012` (`scripts/apply-migrations.ps1` or `.sh`).
- [ ] Set **`ConnectionStrings__Default`** on API and Workers (same string).
- [ ] Set **`Jwt__SigningKey`** (≥32 chars, not dev default).
- [ ] Set **`Security__CnicEncryption__KeyBase64`** (32-byte key, base64).
- [ ] Set **`Cors__AllowedOrigins__*`** to your HTTPS web origin only.
- [ ] Create real users (`008_tenant_users.sql` / Users API); confirm **`admin`/`admin` is disabled** outside Development/Docker.
- [ ] Run **`MedTax.Workers`** as a separate process/service; set API **`Workers__HealthUrl`** to worker `GET /health` (default dev: `http://localhost:5081/health`).
- [ ] Store **FBR** production token via Settings; set sandbox off when live.
- [ ] Run full test pass locally (see [Tests](#tests) below).

### P1 — Strongly recommended

- [ ] **Seq** or log sink + verify CNIC/PHI not logged verbatim.
- [ ] **Punjab PRA live:** `Pra__BaseUrl`, `PRA_EIMS_API_KEY`, `Pra:UseMockClient` = false.
- [ ] Push to GitHub; confirm **CI** green (`.github/workflows/ci.yml`).
- [ ] Smoke: register patient → bill → worker posts → ledger + dashboard counts update.

### P2 — Hygiene / optional

- [ ] Bump **`System.Security.Cryptography.Pkcs`** (address NU1902/NU1903 advisories).
- [ ] Schedule FBR token rotation before **90-day** dashboard warning.
- [ ] Read [security/SECURITY_AUDIT.md](security/SECURITY_AUDIT.md) for control narrative.

---

## Local development (quick)

```powershell
# SQL (optional; empty connection => in-memory)
docker compose up -d
.\scripts\apply-migrations.ps1 -UseDockerExec

# API (Docker SQL profile)
dotnet run --project src/MedTax.API --launch-profile Docker

# Workers (second terminal)
dotnet run --project src/MedTax.Workers --environment Docker

# Web
cd web
npm install
npm run dev
```

Login: tenant slug **`demo-medical`**, **`admin` / `admin`** (Development/Docker only).

| Endpoint | Purpose |
|----------|---------|
| `http://localhost:5080/health` | API liveness |
| `http://localhost:5081/health` | Worker outbox loop |
| `GET /api/v1/ops/worker-health` | Dashboard worker status (JWT) |

---

## Tests

```powershell
# Default CI parity (no Docker SQL)
dotnet test MedTax.slnx --filter "Category!=SqlServer"
cd web
npm ci
npm run lint
npm run build
```

```powershell
# RLS + SQL persistence (Docker on 127.0.0.1,14335)
docker compose up -d
.\scripts\apply-migrations.ps1 -UseDockerExec
dotnet test MedTax.slnx --filter "Category=SqlServer"
```

---

## Documentation index

| Document | Purpose |
|----------|---------|
| [WRAP_UP.md](WRAP_UP.md) | This checklist |
| [security/PRODUCTION_DEPLOYMENT.md](security/PRODUCTION_DEPLOYMENT.md) | Production env vars and guards |
| [security/SECURITY_AUDIT.md](security/SECURITY_AUDIT.md) | Security review summary |
| [operations/OUTBOX_AND_WORKERS.md](operations/OUTBOX_AND_WORKERS.md) | Outbox and worker ops |
| [operations/FBR_PRA_RETRIES.md](operations/FBR_PRA_RETRIES.md) | Retry flows from Reports |
| [operations/LEDGER_REPORTS.md](operations/LEDGER_REPORTS.md) | Ledger API filters |
| [operations/PROVINCIAL_CREDIT_POST.md](operations/PROVINCIAL_CREDIT_POST.md) | PRA credit messages |
| [operations/GITHUB_CI.md](operations/GITHUB_CI.md) | CI jobs |
| [domain/pakistan-compliance/fbr-multi-sector-matrix.md](domain/pakistan-compliance/fbr-multi-sector-matrix.md) | Compliance matrix |
| [external/pra-eims-registration.md](external/pra-eims-registration.md) | PRA registration notes |
| [external/pral-sandbox-spike-sn009.md](external/pral-sandbox-spike-sn009.md) | PRAL sandbox spike |

---

## Out of scope (unless product expands)

- Other provinces beyond Punjab PRA integration path.
- Appointments, inventory, HR, or non-billing modules.
- Synchronous FBR post from API (by design—outbox only).

---

## Feature polish completed in wrap-up phase

1. Server-side **billing ledger** `search` + `patientId` (API, SQL, UI, tests).
2. **Help** tab Markdown rendering (`react-markdown` + GFM).
3. This **WRAP_UP** doc and README alignment.