IF NOT EXISTS (SELECT 1 FROM sys.tables t JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = 'catalog' AND t.name = 'Services')
BEGIN
    CREATE TABLE catalog.Services (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        Name NVARCHAR(100) NOT NULL,
        DefaultRate DECIMAL(12,2) NOT NULL,
        HsCode NVARCHAR(10) NOT NULL,
        LineType TINYINT NOT NULL DEFAULT 1,
        SortOrder INT NOT NULL DEFAULT 0,
        IsActive BIT NOT NULL DEFAULT 1,
        CONSTRAINT UQ_Catalog_Service_Name UNIQUE (TenantId, Name)
    );

    CREATE INDEX IX_Catalog_Services_Tenant ON catalog.Services (TenantId, IsActive, SortOrder);
END
GO

IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = 'HospitalTenantIsolationPolicy')
AND NOT EXISTS (
    SELECT 1 FROM sys.security_predicates sp
    INNER JOIN sys.security_policies p ON sp.object_id = p.object_id
    WHERE p.name = 'HospitalTenantIsolationPolicy'
      AND sp.target_object_id = OBJECT_ID('catalog.Services'))
    ALTER SECURITY POLICY dbo.HospitalTenantIsolationPolicy
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON catalog.Services;
GO

DECLARE @Tenant UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';

IF NOT EXISTS (SELECT 1 FROM catalog.Services WHERE Id = '33333333-3333-3333-3333-333333333301')
    INSERT INTO catalog.Services (Id, TenantId, Name, DefaultRate, HsCode, LineType, SortOrder, IsActive)
    VALUES ('33333333-3333-3333-3333-333333333301', @Tenant, N'General consultation (OPD)', 2000.00, N'998314', 1, 10, 1);

IF NOT EXISTS (SELECT 1 FROM catalog.Services WHERE Id = '33333333-3333-3333-3333-333333333302')
    INSERT INTO catalog.Services (Id, TenantId, Name, DefaultRate, HsCode, LineType, SortOrder, IsActive)
    VALUES ('33333333-3333-3333-3333-333333333302', @Tenant, N'Specialist consultation', 3500.00, N'998314', 1, 20, 1);

IF NOT EXISTS (SELECT 1 FROM catalog.Services WHERE Id = '33333333-3333-3333-3333-333333333303')
    INSERT INTO catalog.Services (Id, TenantId, Name, DefaultRate, HsCode, LineType, SortOrder, IsActive)
    VALUES ('33333333-3333-3333-3333-333333333303', @Tenant, N'Laboratory panel', 1500.00, N'998314', 1, 30, 1);

IF NOT EXISTS (SELECT 1 FROM catalog.Services WHERE Id = '33333333-3333-3333-3333-333333333304')
    INSERT INTO catalog.Services (Id, TenantId, Name, DefaultRate, HsCode, LineType, SortOrder, IsActive)
    VALUES ('33333333-3333-3333-3333-333333333304', @Tenant, N'Inpatient bed day', 6000.00, N'998314', 1, 40, 1);
GO