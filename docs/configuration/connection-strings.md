# Connection strings by environment

ASP.NET loads `appsettings.json`, then `appsettings.{Environment}.json`, then **environment variables** (highest priority).

## Local (`ASPNETCORE_ENVIRONMENT=Development`)

Used when you run from VS Code / `dotnet run` with the default **MedTax.API** profile.

| Source | Value |
|--------|--------|
| `appsettings.Development.json` | SQL Server on **Docker** (`127.0.0.1,14335`, database `MedTax`, SA password matches root `docker-compose.yml`) |

**Before first run:**

```powershell
docker compose up -d
dotnet run --project src/MedTax.API
```

The API applies pending scripts from `database/migrations` on startup when `ConnectionStrings:Default` is set (see `Database:Migrations` in appsettings).

The base `appsettings.json` keeps `"Default": ""` so tests and tools that do not set `Development` can still use in-memory stores.

**`Docker` environment** (`appsettings.Docker.json`) uses the same host SQL string when you run with `--launch-profile Docker`.

## Staging (`ASPNETCORE_ENVIRONMENT=Staging`)

| Source | Connection string |
|--------|-------------------|
| `appsettings.Staging.json` | **Empty** — never commit staging SQL here |
| Deploy | `ConnectionStrings__Default` / `SQL_CONNECTION` in `deploy/docker-compose.prod.yml` |

Also set JWT, CNIC key, CORS, and related secrets via environment (see [security/PRODUCTION_DEPLOYMENT.md](../security/PRODUCTION_DEPLOYMENT.md)).

## Production (`ASPNETCORE_ENVIRONMENT=Production`)

| Source | Connection string |
|--------|-------------------|
| `appsettings.Production.json` | **Empty** |
| Host / container env | `ConnectionStrings__Default` (your managed SQL) |

Startup guards require non-dev JWT/CNIC keys and CORS when not Development/Docker.

## Workers

Use the **same** `ConnectionStrings:Default` as the API. Workers `appsettings.Development.json` / `Staging.json` / `Production.json` follow the same pattern.

## Override locally without editing files

```powershell
$env:ConnectionStrings__Default = "Server=...;Database=MedTax;..."
dotnet run --project src/MedTax.API
```

To force in-memory mode temporarily:

```powershell
$env:ConnectionStrings__Default = ""
```

## Troubleshooting

**`Cannot open database "MedTax"` / `Login failed for user 'sa'`**

1. Confirm **MedTax’s** container is running: `docker ps` should show `MedTax-sql` mapped to **14335**, not another project on the same host port.
2. Create the database and schema: `.\scripts\apply-migrations.ps1` (or `-UseDockerExec` if `sqlcmd` is not installed).
3. If you changed `MSSQL_SA_PASSWORD` in an old volume, reset the volume or match the password in `appsettings.Development.json`.