-- PRAL bearer tokens are long-lived; track expiry for ops reminders (dashboard 90-day window).

IF COL_LENGTH('tenant.Tenants', 'FbrBearerTokenSandboxExpiresUtc') IS NULL
    ALTER TABLE tenant.Tenants ADD FbrBearerTokenSandboxExpiresUtc DATETIME2 NULL;
GO

IF COL_LENGTH('tenant.Tenants', 'FbrBearerTokenProductionExpiresUtc') IS NULL
    ALTER TABLE tenant.Tenants ADD FbrBearerTokenProductionExpiresUtc DATETIME2 NULL;
GO