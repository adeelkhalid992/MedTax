# Production deployment checklist

Full project close-out and test commands: [WRAP_UP.md](../WRAP_UP.md).

## Required configuration

Set via environment variables (double underscore nesting) or `appsettings.Production.json` overrides:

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

## Workers

Run `MedTax.Workers` with the **same** connection string and secrets as the API.

Expose `GET /health` on the worker HTTP port (default **5081** in dev) for process/orchestrator checks. A **503** with `outbox_loop_stale` means the dispatch loop has not completed a cycle in 30 seconds.

## Observability

Point `SEQ_SERVER_URL` at your Seq or compatible sink; verify PHI masking in log stream before enabling verbose request logging in prod.