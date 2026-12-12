# MedTax

Multi-tenant hospital/clinic billing with Pakistan FBR (SRO 428) and provincial tax hooks.

**Project status:** MVP feature-complete. Go-live steps → [docs/WRAP_UP.md](docs/WRAP_UP.md).

## Run API

```powershell
docker compose up -d
.\scripts\apply-migrations.ps1 -UseDockerExec
dotnet run --project src/MedTax.API
# default profile: Development → SQL on localhost:14335 (see appsettings.Development.json)
```

For in-memory only (no Docker SQL): `$env:ConnectionStrings__Default=""` then `dotnet run`. Staging/Production use env vars — [docs/configuration/connection-strings.md](docs/configuration/connection-strings.md).

The web app uses **JWT** after `POST /api/v1/auth/login`. For scripted API calls without login, Development may still accept **`X-Tenant-Id`** / **`X-Outlet-Id`** (see `TenantMiddleware`).

## Run workers (FBR + PRA outbox)

Processes `FiscalPost`, `FiscalCreditPost`, `ProvincialPost`, and `ProvincialCreditPost` messages every ~5s. Failed handlers increment `Attempts` and leave the message **pending** for retry (max 5 attempts on SQL).

```powershell
dotnet run --project src/MedTax.Workers --environment Docker
# or
.\scripts\run-workers.ps1 -Environment Docker
```

**Dashboard** shows **Outbox pending** for the current tenant — if it stays &gt; 0, start the Workers project (match API SQL vs in-memory mode).

**Health**

| URL | Role |
|-----|------|
| `GET http://localhost:5081/health` | Worker process (anonymous); **503** if outbox loop stale (&gt;30s) |
| `GET http://localhost:5080/api/v1/ops/worker-health` | API proxy for dashboard (JWT); configure `Workers:HealthUrl` |

## Frontend

```powershell
cd web
npm install
npm run dev
```

Vite dev server (default `http://localhost:5173`) talks to the API at `http://localhost:5080`. After login (`demo-medical` tenant, `admin` / `admin` in dev — see [PRODUCTION_DEPLOYMENT.md](docs/security/PRODUCTION_DEPLOYMENT.md) for production users):

| Tab | Purpose |
|-----|---------|
| Dashboard | Period + **outlet** filters, revenue chart, FBR/PRA compliance, drill-down to Reports, **outbox** + **worker health**, FBR token alerts → Settings |
| Patients | Search, **recent**, **billing history**, register (CNIC validation), **Bill** → Billing |
| Billing | Patient search, **invoice lookup**, **recent invoices (7d)**, outlet picker, catalog, tax preview, queue FBR/PRA, receipt, **credit notes** (partial / multiple), detail + retries |
| Catalog | Admin CRUD for billable services |
| Outlets | Admin CRUD for branches (billing outlet picker) |
| Users | Tenant accounts (**Admin** or **Billing clerk**) — create, deactivate, reset password |
| Reports | Ledger **server-side search** (invoice / patient / MR#) & **`patientId`**, date/outlet filters, failure drill-downs, FBR/PRA logs, retries, CSV export |
| Help | **Operations runbooks** (`docs/operations/`) rendered as **Markdown** |
| Settings | Account password, sandbox/production FBR tokens + **expiry**, PRAL environment toggle |

## Database (SQL Server + Docker)

**Local container (recommended):**

```bash
docker compose up -d
dotnet run --project src/MedTax.API   # applies pending SQL migrations on startup when ConnectionStrings:Default is set
```

Optional: `.\scripts\apply-migrations.ps1 -UseDockerExec` (CI and local without starting the API).

- SQL Server image: `MedTax-sql` on **host port 14335** (SA password `YourStrong!Passw0rd`)
- Migrations: `database/migrations/001`–`014` (see `scripts/apply-migrations.ps1` or `apply-migrations.sh`); **012** renames demo tenant slug to `demo-medical`; **014** optional dashboard sample data (skip on production with `-IncludeOptionalSeeds:$false`)

## Observability (optional Seq)

With Docker Compose, Seq UI is at **http://localhost:5341** (`docker compose up -d seq`). Set in API `appsettings` or environment:

```json
"SEQ_SERVER_URL": "http://localhost:5341"
```

Structured logs use PHI masking via `PhiDestructuringPolicy` (CNIC and similar fields are not logged verbatim).

## Docker SQL (local)

```bash
dotnet run --project src/MedTax.API --launch-profile Docker
dotnet run --project src/MedTax.Workers --environment Docker
```

`Development` and `Docker` profiles use local Docker SQL (`127.0.0.1,14335`). Empty `ConnectionStrings:Default` ⇒ in-memory stores (used by tests when env is not Development).

**SQL integration tests** (RLS + API persistence) auto-connect to `127.0.0.1,14335` or override with env `MedTax_TEST_SQL`.

## Billing → FBR (end-to-end)

1. Register a patient (web **Patients** tab or API).
2. **Billing** tab: search patient, add service lines (default consultation Rs 2,000 triggers Punjab 16% tax when ≥ Rs 1,500/line).
3. Enable **Queue FBR submission** for invoices ≥ Rs 500.
4. Run the outbox worker in a second terminal:

```bash
dotnet run --project src/MedTax.Workers --environment Docker
```

5. **Punjab PRA eIMS:** default **mock** (`Pra:UseMockClient`). Set `Pra:BaseUrl` + `PRA_EIMS_API_KEY` for live posts. Worker handles `ProvincialPost` and `ProvincialCreditPost` outbox messages.

6. FBR tokens (web **Settings** or API):
   - Sandbox: `PUT /api/v1/settings/fbr-sandbox-token` with `{ "token", "expiresAt": "yyyy-MM-dd" }`
   - Production: `PUT /api/v1/settings/fbr-production-token` + `PUT /api/v1/settings/fbr-environment` `{ "useSandbox": false }`
   - **Dashboard** warns when the active token expires within **90 days** (migration `007_fbr_token_expiry.sql` on SQL).
   - Dev fallback: `FBR_SANDBOX_TOKEN` when nothing is stored in DB.
   Without a token the worker marks the invoice **Failed** with `fbr_token_missing` (retry from **Reports**).

## Production

See [docs/security/PRODUCTION_DEPLOYMENT.md](docs/security/PRODUCTION_DEPLOYMENT.md) and the checklist in [docs/WRAP_UP.md](docs/WRAP_UP.md). Run with `ASPNETCORE_ENVIRONMENT=Production` and override JWT, CNIC encryption, CORS, and SQL via environment. Demo `admin` login is disabled outside Development/Docker.

## Auth (JWT)

- `POST /api/v1/auth/login` with `{ "username", "password", "tenantSlug" }` (dev: `demo-medical` / `admin` / `admin`)
- Web app stores Bearer token; routes require JWT. **Admin**: full access. **BillingClerk**: patients, billing, reports, read-only catalog (no Users/Settings/FBR tokens).

## Tests

```powershell
dotnet test MedTax.slnx --filter "Category!=SqlServer"
cd web
npm run lint
npm run build
```

SQL-backed tests (`Category=SqlServer`): start Docker SQL, apply migrations, set `MedTax_TEST_SQL` or use the default `127.0.0.1,14335` connection from `SqlServerFixture`.

## CI (GitHub Actions)

On push/PR to `main` or `master`, [`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs:

1. **`dotnet-and-web`** — build, unit tests, in-memory integration tests (`Category!=SqlServer`), then `web` lint + build.
2. **`sql-server`** — SQL Server 2022 service container, `scripts/apply-migrations.sh`, then `Category=SqlServer` integration tests.

Requires **.NET 10** SDK on the runner (`Directory.Build.props`).

## Documentation

| Doc | Description |
|-----|-------------|
| [docs/WRAP_UP.md](docs/WRAP_UP.md) | Go-live checklist and doc index |
| [docs/security/PRODUCTION_DEPLOYMENT.md](docs/security/PRODUCTION_DEPLOYMENT.md) | Production configuration |
| [docs/operations/](docs/operations/) | Ops runbooks (also in **Help** tab) |
| [docs/domain/pakistan-compliance/](docs/domain/pakistan-compliance/) | FBR / sector compliance notes |