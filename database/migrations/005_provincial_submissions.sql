IF NOT EXISTS (SELECT 1 FROM sys.tables t JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = 'fiscal' AND t.name = 'ProvincialSubmissions')
BEGIN
    CREATE TABLE fiscal.ProvincialSubmissions (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        BillingId UNIQUEIDENTIFIER NOT NULL,
        Rail NVARCHAR(20) NOT NULL,
        RequestPayload NVARCHAR(MAX) NOT NULL,
        ResponsePayload NVARCHAR(MAX) NULL,
        Success BIT NOT NULL,
        ReferenceNo NVARCHAR(100) NULL,
        ErrorMessage NVARCHAR(500) NULL,
        SubmittedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END
GO

IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = 'HospitalTenantIsolationPolicy')
AND NOT EXISTS (
    SELECT 1 FROM sys.security_predicates sp
    INNER JOIN sys.security_policies p ON sp.object_id = p.object_id
    WHERE p.name = 'HospitalTenantIsolationPolicy'
      AND sp.target_object_id = OBJECT_ID('fiscal.ProvincialSubmissions'))
    ALTER SECURITY POLICY dbo.HospitalTenantIsolationPolicy
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON fiscal.ProvincialSubmissions;
GO