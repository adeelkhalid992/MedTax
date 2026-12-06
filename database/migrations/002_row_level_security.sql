IF NOT EXISTS (SELECT 1 FROM sys.objects WHERE name = 'fn_TenantFilter' AND schema_id = SCHEMA_ID('dbo'))
    EXEC('
    CREATE FUNCTION dbo.fn_TenantFilter(@TenantId UNIQUEIDENTIFIER)
    RETURNS TABLE
    WITH SCHEMABINDING
    AS RETURN SELECT 1 AS fn_TenantFilter_result
    WHERE @TenantId = CAST(SESSION_CONTEXT(N''TenantId'') AS UNIQUEIDENTIFIER)
       OR SESSION_CONTEXT(N''TenantId'') IS NULL
       OR CAST(SESSION_CONTEXT(N''BypassRls'') AS BIT) = 1;
    ');
GO

IF NOT EXISTS (SELECT 1 FROM sys.security_policies WHERE name = 'HospitalTenantIsolationPolicy')
    CREATE SECURITY POLICY dbo.HospitalTenantIsolationPolicy
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON org.Outlets,
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON patient.Patients,
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON billing.Billings,
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON fiscal.FiscalSubmissions,
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON outbox.OutboxMessages
    WITH (STATE = ON);
GO