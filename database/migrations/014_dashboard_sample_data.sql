-- Optional seed: dashboard demo data for tenant 11111111-1111-1111-1111-111111111111 (local/staging only).
-- Skip on production: apply-migrations -IncludeOptionalSeeds:$false
-- Idempotent: each section inserts only when missing; safe to re-run for backfills.

DECLARE @Tenant UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';

IF EXISTS (SELECT 1 FROM billing.Billings WHERE TenantId = @Tenant AND InvoiceNumber = N'INV-2044')
    PRINT '014_dashboard_sample_data: base marker exists — running idempotent backfill checks.';

DECLARE @Today DATE = CAST(SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'Pakistan Standard Time' AS DATE);

/* Outlets (dashboard branches) */
IF NOT EXISTS (SELECT 1 FROM org.Outlets WHERE Id = '22222222-2222-2222-2222-222222222401')
    INSERT INTO org.Outlets (Id, TenantId, Name, OutletType, FiscalMode, IsActive)
    VALUES ('22222222-2222-2222-2222-222222222401', @Tenant, N'Lahore Main', 1, 2, 1);
IF NOT EXISTS (SELECT 1 FROM org.Outlets WHERE Id = '22222222-2222-2222-2222-222222222402')
    INSERT INTO org.Outlets (Id, TenantId, Name, OutletType, FiscalMode, IsActive)
    VALUES ('22222222-2222-2222-2222-222222222402', @Tenant, N'Gulberg', 1, 2, 1);
IF NOT EXISTS (SELECT 1 FROM org.Outlets WHERE Id = '22222222-2222-2222-2222-222222222403')
    INSERT INTO org.Outlets (Id, TenantId, Name, OutletType, FiscalMode, IsActive)
    VALUES ('22222222-2222-2222-2222-222222222403', @Tenant, N'DHA', 1, 2, 1);

/* Patients */
INSERT INTO patient.Patients (Id, TenantId, MrNumber, Name, Province, District)
SELECT v.Id, @Tenant, v.Mr, v.Name, N'Punjab', N'Lahore'
FROM (VALUES
    ('44444444-4444-4444-4444-444444444401', N'MR-2400', N'Ayesha Khan'),
    ('44444444-4444-4444-4444-444444444402', N'MR-2401', N'Hamza Ali'),
    ('44444444-4444-4444-4444-444444444403', N'MR-2402', N'Sana Malik'),
    ('44444444-4444-4444-4444-444444444404', N'MR-2403', N'Omar Sheikh'),
    ('44444444-4444-4444-4444-444444444405', N'MR-2404', N'Fatima Noor'),
    ('44444444-4444-4444-4444-444444444406', N'MR-2405', N'Bilal Ahmed'),
    ('44444444-4444-4444-4444-444444444407', N'MR-2406', N'Zara Iqbal')
) AS v(Id, Mr, Name)
WHERE NOT EXISTS (SELECT 1 FROM patient.Patients p WHERE p.Id = v.Id);

/* Showcase billings + billing lines (FiscalStatus: 0 N/R, 1 Pending, 2 Posted, 3 Failed) */
DECLARE @Rows TABLE (
    BillingId UNIQUEIDENTIFIER,
    InvoiceNumber NVARCHAR(50),
    InvoiceDate DATE,
    OutletId UNIQUEIDENTIFIER,
    PatientId UNIQUEIDENTIFIER,
    Subtotal DECIMAL(12,2),
    TaxAmount DECIMAL(12,2),
    GrandTotal DECIMAL(12,2),
    FiscalStatus TINYINT
);

INSERT INTO @Rows VALUES
('55555555-5555-5555-5555-555555555544', N'INV-2044', @Today, '22222222-2222-2222-2222-222222222401', '44444444-4444-4444-4444-444444444401', 4500, 0, 4500, 2),
('55555555-5555-5555-5555-555555555543', N'INV-2043', DATEADD(DAY, -1, @Today), '22222222-2222-2222-2222-222222222402', '44444444-4444-4444-4444-444444444402', 1275, 225, 1500, 0),
('55555555-5555-5555-5555-555555555542', N'INV-2042', DATEADD(DAY, -1, @Today), '22222222-2222-2222-2222-222222222401', '44444444-4444-4444-4444-444444444403', 920, 0, 920, 0),
('55555555-5555-5555-5555-555555555541', N'INV-2041', DATEADD(DAY, -2, @Today), '22222222-2222-2222-2222-222222222403', '44444444-4444-4444-4444-444444444404', 2720, 480, 3200, 3),
('55555555-5555-5555-5555-555555555540', N'INV-2040', DATEADD(DAY, -2, @Today), '22222222-2222-2222-2222-222222222402', '44444444-4444-4444-4444-444444444405', 1785, 315, 2100, 2),
('55555555-5555-5555-5555-555555555538', N'INV-2038', DATEADD(DAY, -3, @Today), '22222222-2222-2222-2222-222222222403', '44444444-4444-4444-4444-444444444406', 1564, 276, 1840, 2),
('55555555-5555-5555-5555-555555555536', N'INV-2036', DATEADD(DAY, -4, @Today), '22222222-2222-2222-2222-222222222401', '44444444-4444-4444-4444-444444444407', 610, 0, 610, 0);

INSERT INTO billing.Billings (Id, TenantId, OutletId, PatientId, InvoiceNumber, InvoiceDate, Subtotal, TaxAmount, GrandTotal, FiscalStatus, FbrIrn)
SELECT r.BillingId, @Tenant, r.OutletId, r.PatientId, r.InvoiceNumber, r.InvoiceDate, r.Subtotal, r.TaxAmount, r.GrandTotal, r.FiscalStatus,
       CASE WHEN r.FiscalStatus = 2 THEN N'IRN-SHOW' ELSE NULL END
FROM @Rows r
WHERE NOT EXISTS (SELECT 1 FROM billing.Billings b WHERE b.Id = r.BillingId);

INSERT INTO billing.BillingLines (Id, BillingId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, LineType)
SELECT NEWID(), r.BillingId, N'Consultation', 1, r.Subtotal, r.Subtotal, CASE WHEN r.TaxAmount > 0 THEN 15 ELSE 0 END, r.TaxAmount, 1
FROM @Rows r
WHERE EXISTS (SELECT 1 FROM billing.Billings b WHERE b.Id = r.BillingId)
  AND NOT EXISTS (SELECT 1 FROM billing.BillingLines l WHERE l.BillingId = r.BillingId);

/* FBR submissions */
INSERT INTO fiscal.FiscalSubmissions (Id, TenantId, BillingId, RequestPayload, ResponsePayload, Success, Irn, ErrorMessage, SubmittedAtUtc)
SELECT NEWID(), @Tenant, r.BillingId, N'{}', N'{}', 1, N'IRN-SHOW', NULL, SYSUTCDATETIME()
FROM @Rows r WHERE r.FiscalStatus = 2
  AND NOT EXISTS (SELECT 1 FROM fiscal.FiscalSubmissions f WHERE f.BillingId = r.BillingId AND f.Success = 1);

INSERT INTO fiscal.FiscalSubmissions (Id, TenantId, BillingId, RequestPayload, ResponsePayload, Success, Irn, ErrorMessage, SubmittedAtUtc)
SELECT NEWID(), @Tenant, '55555555-5555-5555-5555-555555555541', N'{}', N'{}', 0, NULL, N'endpoint did not respond', SYSUTCDATETIME()
WHERE NOT EXISTS (SELECT 1 FROM fiscal.FiscalSubmissions f WHERE f.BillingId = '55555555-5555-5555-5555-555555555541' AND f.Success = 0);

/* PRA submissions */
INSERT INTO fiscal.ProvincialSubmissions (Id, TenantId, BillingId, Rail, RequestPayload, Success, ReferenceNo, ErrorMessage, SubmittedAtUtc)
SELECT NEWID(), @Tenant, '55555555-5555-5555-5555-555555555544', N'PRA', N'{}', 1, N'PRA-SHOW', NULL, SYSUTCDATETIME()
WHERE NOT EXISTS (SELECT 1 FROM fiscal.ProvincialSubmissions p WHERE p.BillingId = '55555555-5555-5555-5555-555555555544');

INSERT INTO fiscal.ProvincialSubmissions (Id, TenantId, BillingId, Rail, RequestPayload, Success, ReferenceNo, ErrorMessage, SubmittedAtUtc)
SELECT NEWID(), @Tenant, '55555555-5555-5555-5555-555555555541', N'PRA', N'{}', 1, N'PRA-SHOW', NULL, SYSUTCDATETIME()
WHERE NOT EXISTS (SELECT 1 FROM fiscal.ProvincialSubmissions p WHERE p.BillingId = '55555555-5555-5555-5555-555555555541');

INSERT INTO fiscal.ProvincialSubmissions (Id, TenantId, BillingId, Rail, RequestPayload, Success, ReferenceNo, ErrorMessage, SubmittedAtUtc)
SELECT NEWID(), @Tenant, '55555555-5555-5555-5555-555555555538', N'PRA', N'{}', 0, NULL, N'tax code rejected', SYSUTCDATETIME()
WHERE NOT EXISTS (SELECT 1 FROM fiscal.ProvincialSubmissions p WHERE p.BillingId = '55555555-5555-5555-5555-555555555538' AND p.Success = 0);

/* Daily revenue series (last 14 days) — ensures the chart has visible variation */
DECLARE @d INT = 0;
DECLARE @DailyAmounts TABLE (d INT PRIMARY KEY, Grand DECIMAL(12,2));
INSERT INTO @DailyAmounts VALUES
(0, 6150),(1, 4800),(2, 8300),(3, 2950),(4, 7100),(5, 5400),(6, 9200),
(7, 3600),(8, 6400),(9, 4100),(10, 7750),(11, 5050),(12, 6900),(13, 5850);

WHILE @d < 14
BEGIN
    DECLARE @DG DECIMAL(12,2) = (SELECT Grand FROM @DailyAmounts WHERE d = @d);
    DECLARE @DTax DECIMAL(12,2) = ROUND(@DG * 0.15, 2);
    DECLARE @DSub DECIMAL(12,2) = @DG - @DTax;
    DECLARE @DDate DATE = DATEADD(DAY, -@d, @Today);
    DECLARE @DBid UNIQUEIDENTIFIER = CAST('88888888-8888-8888-8888-' + RIGHT('000000000000' + CAST(@d AS VARCHAR(12)), 12) AS UNIQUEIDENTIFIER);
    DECLARE @DInv NVARCHAR(50) = N'INV-D' + RIGHT('0' + CAST(@d AS VARCHAR(2)), 2);
    DECLARE @DOutlet UNIQUEIDENTIFIER = CASE (@d % 3)
        WHEN 0 THEN '22222222-2222-2222-2222-222222222401'
        WHEN 1 THEN '22222222-2222-2222-2222-222222222402'
        ELSE '22222222-2222-2222-2222-222222222403'
    END;

    IF NOT EXISTS (SELECT 1 FROM billing.Billings WHERE TenantId = @Tenant AND InvoiceNumber = @DInv)
    BEGIN
        INSERT INTO billing.Billings (Id, TenantId, OutletId, PatientId, InvoiceNumber, InvoiceDate, Subtotal, TaxAmount, GrandTotal, FiscalStatus, FbrIrn)
        VALUES (@DBid, @Tenant, @DOutlet, '44444444-4444-4444-4444-444444444402', @DInv, @DDate, @DSub, @DTax, @DG, 2, N'IRN-D');
        INSERT INTO billing.BillingLines (Id, BillingId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, LineType)
        VALUES (NEWID(), @DBid, N'Consultation', 1, @DSub, @DSub, 15, @DTax, 1);
        INSERT INTO fiscal.FiscalSubmissions (Id, TenantId, BillingId, RequestPayload, Success, Irn, SubmittedAtUtc)
        VALUES (NEWID(), @Tenant, @DBid, N'{}', 1, N'IRN-D', SYSUTCDATETIME());
        INSERT INTO fiscal.ProvincialSubmissions (Id, TenantId, BillingId, Rail, RequestPayload, Success, ReferenceNo, SubmittedAtUtc)
        VALUES (NEWID(), @Tenant, @DBid, N'PRA', N'{}', 1, N'PRA-D', SYSUTCDATETIME());
    END

    SET @d += 1;
END

/* 14 invoices today (Rs 48,250 total) */
DECLARE @n INT = 1;
DECLARE @Amounts TABLE (n INT PRIMARY KEY, Grand DECIMAL(12,2));
INSERT INTO @Amounts VALUES
(1,3800),(2,4100),(3,2950),(4,5200),(5,3100),(6,2800),(7,3600),(8,2900),(9,2400),(10,3300),(11,2700),(12,2500),(13,3800),(14,5100);

WHILE @n <= 14
BEGIN
    DECLARE @G DECIMAL(12,2) = (SELECT Grand FROM @Amounts WHERE n = @n);
    DECLARE @Tax DECIMAL(12,2) = ROUND(@G * 0.15, 2);
    DECLARE @Sub DECIMAL(12,2) = @G - @Tax;
    DECLARE @Bid UNIQUEIDENTIFIER = CAST('66666666-6666-6666-6666-' + RIGHT('000000000000' + CAST(@n AS VARCHAR(12)), 12) AS UNIQUEIDENTIFIER);
    DECLARE @Inv NVARCHAR(50) = N'INV-T' + RIGHT('0' + CAST(@n AS VARCHAR(2)), 2);

    IF NOT EXISTS (SELECT 1 FROM billing.Billings WHERE Id = @Bid)
    BEGIN
        INSERT INTO billing.Billings (Id, TenantId, OutletId, PatientId, InvoiceNumber, InvoiceDate, Subtotal, TaxAmount, GrandTotal, FiscalStatus, FbrIrn)
        VALUES (@Bid, @Tenant, '22222222-2222-2222-2222-222222222401',
            '44444444-4444-4444-4444-444444444401', @Inv, @Today, @Sub, @Tax, @G, 2, N'IRN-DEMO');
        INSERT INTO billing.BillingLines (Id, BillingId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, LineType)
        VALUES (NEWID(), @Bid, N'Consultation', 1, @Sub, @Sub, 15, @Tax, 1);
        INSERT INTO fiscal.FiscalSubmissions (Id, TenantId, BillingId, RequestPayload, Success, Irn, SubmittedAtUtc)
        VALUES (NEWID(), @Tenant, @Bid, N'{}', 1, N'IRN-DEMO', SYSUTCDATETIME());
        INSERT INTO fiscal.ProvincialSubmissions (Id, TenantId, BillingId, Rail, RequestPayload, Success, ReferenceNo, SubmittedAtUtc)
        VALUES (NEWID(), @Tenant, @Bid, N'PRA', N'{}', 1, N'PRA-OK', SYSUTCDATETIME());
    END
    SET @n += 1;
END

/* Period filler (28 days) */
SET @n = 1;
WHILE @n <= 28
BEGIN
    DECLARE @Pid UNIQUEIDENTIFIER = CAST('77777777-7777-7777-7777-' + RIGHT('000000000000' + CAST(@n AS VARCHAR(12)), 12) AS UNIQUEIDENTIFIER);
    DECLARE @PG DECIMAL(12,2) = 4200 + @n * 37;
    DECLARE @PTax DECIMAL(12,2) = ROUND(@PG * 0.15, 2);
    DECLARE @PSub DECIMAL(12,2) = @PG - @PTax;
    DECLARE @PInv NVARCHAR(50) = N'INV-P' + RIGHT('0' + CAST(@n AS VARCHAR(2)), 2);
    DECLARE @Pat UNIQUEIDENTIFIER = CASE ((@n - 1) % 7)
        WHEN 0 THEN '44444444-4444-4444-4444-444444444401'
        WHEN 1 THEN '44444444-4444-4444-4444-444444444402'
        WHEN 2 THEN '44444444-4444-4444-4444-444444444403'
        WHEN 3 THEN '44444444-4444-4444-4444-444444444404'
        WHEN 4 THEN '44444444-4444-4444-4444-444444444405'
        WHEN 5 THEN '44444444-4444-4444-4444-444444444406'
        ELSE '44444444-4444-4444-4444-444444444407'
    END;

    IF NOT EXISTS (SELECT 1 FROM billing.Billings WHERE Id = @Pid)
    BEGIN
        INSERT INTO billing.Billings (Id, TenantId, OutletId, PatientId, InvoiceNumber, InvoiceDate, Subtotal, TaxAmount, GrandTotal, FiscalStatus, FbrIrn)
        VALUES (@Pid, @Tenant, '22222222-2222-2222-2222-222222222402', @Pat, @PInv, DATEADD(DAY, -@n, @Today), @PSub, @PTax, @PG, 2, N'IRN-P');
        INSERT INTO billing.BillingLines (Id, BillingId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, LineType)
        VALUES (NEWID(), @Pid, N'Consultation', 1, @PSub, @PSub, 15, @PTax, 1);
        INSERT INTO fiscal.FiscalSubmissions (Id, TenantId, BillingId, RequestPayload, Success, Irn, SubmittedAtUtc)
        VALUES (NEWID(), @Tenant, @Pid, N'{}', 1, N'IRN-P', SYSUTCDATETIME());
        INSERT INTO fiscal.ProvincialSubmissions (Id, TenantId, BillingId, Rail, RequestPayload, Success, ReferenceNo, SubmittedAtUtc)
        VALUES (NEWID(), @Tenant, @Pid, N'PRA', N'{}', 1, N'PRA-P', SYSUTCDATETIME());
    END
    SET @n += 1;
END

/* Outbox backlog */
IF (SELECT COUNT(*) FROM outbox.OutboxMessages WHERE TenantId = @Tenant AND Status = 0) < 3
BEGIN
    INSERT INTO outbox.OutboxMessages (Id, TenantId, MessageType, Payload, Status, Attempts, CreatedAtUtc)
    VALUES
        (NEWID(), @Tenant, N'FiscalPost', N'{"seed":0}', 0, 0, DATEADD(HOUR, -3, SYSUTCDATETIME())),
        (NEWID(), @Tenant, N'FiscalPost', N'{"seed":1}', 0, 0, DATEADD(HOUR, -3, SYSUTCDATETIME())),
        (NEWID(), @Tenant, N'FiscalPost', N'{"seed":2}', 0, 0, DATEADD(HOUR, -3, SYSUTCDATETIME()));
END
GO