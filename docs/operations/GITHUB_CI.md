# GitHub Actions CI

Workflow: [`.github/workflows/ci.yml`](../../.github/workflows/ci.yml)

## Jobs

| Job | Purpose |
|-----|---------|
| `dotnet-and-web` | .NET 10 build, unit tests, in-memory integration tests, Vite lint/build |
| `sql-server` | SQL Server 2022 container, migrations `001`–`008`, `SqlRlsIsolationTests` |

## Local parity

```bash
dotnet test MedTax.slnx --filter "Category!=SqlServer"
docker compose up -d
./scripts/apply-migrations.sh   # SERVER=127.0.0.1,14335
export MedTax_TEST_SQL='Server=127.0.0.1,14335;Database=MedTax;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;Encrypt=True'
dotnet test tests/MedTax.IntegrationTests --filter "Category=SqlServer"
```

## Enabling after clone without git

The repo may ship without `.git`. Run `git init`, add remote, and push; workflows run on GitHub only after push.