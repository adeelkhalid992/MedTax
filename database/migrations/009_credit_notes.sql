IF NOT EXISTS (SELECT 1 FROM sys.tables t JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = 'billing' AND t.name = 'CreditNotes')
BEGIN
    CREATE TABLE billing.CreditNotes (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        OriginalBillingId UNIQUEIDENTIFIER NOT NULL REFERENCES billing.Billings(Id),
        CreatedByUserId UNIQUEIDENTIFIER NOT NULL,
        CreditNoteNumber NVARCHAR(50) NOT NULL,
        CreditNoteDate DATE NOT NULL,
        Reason NVARCHAR(500) NOT NULL,
        Subtotal DECIMAL(12,2) NOT NULL,
        TaxAmount DECIMAL(12,2) NOT NULL,
        GrandTotal DECIMAL(12,2) NOT NULL,
        FiscalStatus TINYINT NOT NULL DEFAULT 0,
        FbrIrn NVARCHAR(100) NULL,
        CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
        CONSTRAINT UQ_CreditNote_Number UNIQUE (TenantId, CreditNoteNumber),
        CONSTRAINT UQ_CreditNote_Original UNIQUE (TenantId, OriginalBillingId)
    );

    CREATE INDEX IX_CreditNotes_Tenant_Date ON billing.CreditNotes (TenantId, CreditNoteDate);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables t JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = 'billing' AND t.name = 'CreditNoteLines')
BEGIN
    CREATE TABLE billing.CreditNoteLines (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        CreditNoteId UNIQUEIDENTIFIER NOT NULL REFERENCES billing.CreditNotes(Id),
        Description NVARCHAR(200) NOT NULL,
        Quantity INT NOT NULL,
        Rate DECIMAL(12,2) NOT NULL,
        Amount DECIMAL(12,2) NOT NULL,
        TaxRatePercent DECIMAL(5,2) NOT NULL,
        TaxAmount DECIMAL(12,2) NOT NULL,
        HsCode NVARCHAR(10) NULL,
        LineType TINYINT NOT NULL
    );
END
GO

IF EXISTS (SELECT 1 FROM sys.security_policies WHERE name = 'HospitalTenantIsolationPolicy')
AND NOT EXISTS (
    SELECT 1 FROM sys.security_predicates sp
    INNER JOIN sys.security_policies p ON sp.object_id = p.object_id
    WHERE p.name = 'HospitalTenantIsolationPolicy'
      AND sp.target_object_id = OBJECT_ID('billing.CreditNotes'))
    ALTER SECURITY POLICY dbo.HospitalTenantIsolationPolicy
    ADD FILTER PREDICATE dbo.fn_TenantFilter(TenantId) ON billing.CreditNotes;
GO