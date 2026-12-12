# Production deployment checklist

Full project close-out and test commands: [WRAP_UP.md](../WRAP_UP.md).

## Required configuration

Set via environment variables (double underscore nesting). **`appsettings.Staging.json`** and **`appsettings.Production.json`** keep SQL empty in repo — staging/production hosts must inject `ConnectionStrings__Default` (e.g. `deploy/docker-compose.prod.yml` → `SQL_CONNECTION`). See [configuration/connection-strings.md](../configuration/connection-strings.md).

| Setting | Example env var | Notes |
|---------|-----------------|-------|
| SQL connection | `ConnectionStrings__Default` | Non-empty; RLS enabled |
| JWT signing key | `Jwt__SigningKey` | Min 32 random chars; **not** the dev key containing `Dev_Signing_Key` |
| CNIC encryption | `Security__CnicEncryption__KeyBase64` | 32-byte key, base64; rotate with re-encryption plan |
| CORS | `Cors__AllowedOrigins__0` | Your HTTPS web origin only |
| FBR tokens | Settings API or `FBR_SANDBOX_TOKEN` | Production token + `UseSandbox: false` when live |
| PRA | `Pra__BaseUrl`, `PRA_EIMS_API_KEY` | Set `Pra:UseMockClient` false |

## Startup guards

When `ASPNETCORE_ENVIRONMENT` is **not** `Development` or local **`Docker`** (SQL compose profile), the API refuses to start if JWT/CNIC keys are missing or still dev defaults, or if CORS origins are empty.

## Authentication

- Create **`tenant.Users`** rows (migration `008_tenant_users.sql`) with PBKDF2 password hashes — use the API/bootstrap tooling or insert via controlled ops scripts (never commit passwords).
- `admin` / `admin` is **blocked** outside Development/Docker (`403 demo_login_disabled`). Local SQL Docker auto-seeds `admin` only in Development/Docker hosts.
- Login body: `{ "username", "password", "tenantSlug" }` — resolves tenant by slug, issues JWT with `tenant_id`, `outlet_id`, and role claims.
- Login is rate-limited (20 requests / minute / instance).

## Database migrations

The **API applies pending SQL migrations on startup** when `ConnectionStrings:Default` is set (`database/migrations/*.sql` copied next to the published assembly). Applied scripts are recorded in `dbo.__MedTaxMigrations`.

Production (`appsettings.Production.json`): `Database:Migrations:IncludeOptionalSeeds` is **false** (skips `014_dashboard_sample_data.sql`). Staging and local dev default to **true**.

Override via environment:

- `Database__Migrations__ApplyOnStartup=false` — emergency bypass only
- `Database__Migrations__IncludeOptionalSeeds=false` — no demo dashboard seed on any host

You can still run `scripts/apply-migrations.ps1` for CI or DBA workflows; it updates the same history table.

## Workers

Run `MedTax.Workers` with the **same** connection string and secrets as the API.

Expose `GET /health` on the worker HTTP port (default **5081** in dev) for process/orchestrator checks. A **503** with `outbox_loop_stale` means the dispatch loop has not completed a cycle in 30 seconds.

## Observability

Point `SEQ_SERVER_URL` at your Seq or compatible sink; verify PHI masking in log stream before enabling verbose request logging in prod.