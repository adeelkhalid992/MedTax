IF NOT EXISTS (SELECT 1 FROM sys.tables t JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = 'tenant' AND t.name = 'Users')
BEGIN
    CREATE TABLE tenant.Users (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL REFERENCES tenant.Tenants(Id),
        Username NVARCHAR(64) NOT NULL,
        PasswordHash NVARCHAR(512) NOT NULL,
        Role NVARCHAR(32) NOT NULL CONSTRAINT DF_TenantUsers_Role DEFAULT N'Admin',
        DefaultOutletId UNIQUEIDENTIFIER NOT NULL REFERENCES org.Outlets(Id),
        IsActive BIT NOT NULL CONSTRAINT DF_TenantUsers_IsActive DEFAULT 1,
        CONSTRAINT UQ_Tenant_User UNIQUE (TenantId, Username)
    );

    CREATE INDEX IX_TenantUsers_Login ON tenant.Users (TenantId, Username) INCLUDE (PasswordHash, Role, DefaultOutletId, IsActive);
END
GO

IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = 'HospitalTenantIsolationPolicy')
AND NOT EXISTS (
    SELECT 1 FROM sys.security_predicates sp
    INNER JOIN sys.security_policies p ON sp.object_id = p.object_id
    WHERE p.name = 'HospitalTenantIsolationPolicy'
      AND sp.target_object_id = OBJECT_ID('tenant.Users'))
    ALTER SECURITY POLICY dbo.HospitalTenantIsolationPolicy
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON tenant.Users;
GO