IF EXISTS (
    SELECT 1 FROM sys.key_constraints
    WHERE parent_object_id = OBJECT_ID('billing.CreditNotes') AND name = 'UQ_CreditNote_Original')
    ALTER TABLE billing.CreditNotes DROP CONSTRAINT UQ_CreditNote_Original;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('billing.CreditNoteLines') AND name = 'OriginalBillingLineId')
BEGIN
    ALTER TABLE billing.CreditNoteLines ADD OriginalBillingLineId UNIQUEIDENTIFIER NULL;
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_CreditNotes_Tenant_OriginalBilling' AND object_id = OBJECT_ID('billing.CreditNotes'))
    CREATE INDEX IX_CreditNotes_Tenant_OriginalBilling ON billing.CreditNotes (TenantId, OriginalBillingId);
GO