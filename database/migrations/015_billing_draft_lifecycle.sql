-- Draft invoice lifecycle (internal; FBR only at finalize)
IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'billing.Billings') AND name = N'LifecycleStatus')
BEGIN
    ALTER TABLE billing.Billings ADD
        LifecycleStatus TINYINT NOT NULL CONSTRAINT DF_Billings_LifecycleStatus DEFAULT 1,
        CreatedByUserId UNIQUEIDENTIFIER NULL,
        UpdatedByUserId UNIQUEIDENTIFIER NULL,
        UpdatedAtUtc DATETIME2 NOT NULL CONSTRAINT DF_Billings_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
        RowVersion ROWVERSION NOT NULL;

    ALTER TABLE billing.Billings ALTER COLUMN InvoiceDate DATE NULL;

    CREATE NONCLUSTERED INDEX IX_Billings_DraftList
        ON billing.Billings (TenantId, OutletId, LifecycleStatus, UpdatedAtUtc DESC)
        WHERE LifecycleStatus = 0;
END;