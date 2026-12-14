using System.Data;
using Dapper;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Application.Reports;
using MedTax.Application.Abstractions.Security;
using MedTax.Domain.Entities;
using static MedTax.Infrastructure.Persistence.PatientPersistence;

namespace MedTax.Infrastructure.Persistence;

public sealed class SqlPatientRepository(ISqlConnectionFactory db, ICnicProtector cnic) : IPatientRepository
{
    private const string PatientSelect = """
        SELECT Id, TenantId, MrNumber, Name, CnicEncrypted, Phone, Province, District, Address, CreatedAtUtc
        FROM patient.Patients
        """;

    public async Task<Patient?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var row = await conn.QuerySingleOrDefaultAsync<PatientRow>(
            PatientSelect + " WHERE Id = @id AND TenantId = @tenantId",
            new { id, tenantId });
        return row is null ? null : MapToPatient(row, cnic);
    }

    public async Task<IReadOnlyDictionary<Guid, Patient>> GetByIdsAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct)
    {
        if (ids.Count == 0)
            return new Dictionary<Guid, Patient>();

        await using var conn = await db.OpenAsync(tenantId, ct);
        var rows = await conn.QueryAsync<PatientRow>(
            PatientSelect + " WHERE TenantId = @tenantId AND Id IN @ids",
            new { tenantId, ids = ids.Distinct().ToArray() });
        return rows.Select(r => MapToPatient(r, cnic)).ToDictionary(p => p.Id);
    }

    public async Task<IReadOnlyList<Patient>> SearchAsync(Guid tenantId, string? query, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        if (string.IsNullOrWhiteSpace(query))
            return [];

        var sql = PatientSelect + " WHERE TenantId = @tenantId AND (Name LIKE @q OR MrNumber LIKE @q)";
        var rows = await conn.QueryAsync<PatientRow>(sql, new { tenantId, q = $"%{query.Trim()}%" });
        return rows.Select(r => MapToPatient(r, cnic)).ToList();
    }

    public async Task<IReadOnlyList<Patient>> ListRecentAsync(Guid tenantId, int limit, CancellationToken ct)
    {
        var take = Math.Clamp(limit, 1, 50);
        await using var conn = await db.OpenAsync(tenantId, ct);
        var rows = await conn.QueryAsync<PatientRow>(
            PatientSelect + " WHERE TenantId = @tenantId ORDER BY CreatedAtUtc DESC OFFSET 0 ROWS FETCH NEXT @take ROWS ONLY",
            new { tenantId, take });
        return rows.Select(r => MapToPatient(r, cnic)).ToList();
    }

    public async Task<Patient> CreateAsync(Patient patient, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(patient.TenantId, ct);
        await conn.ExecuteAsync(
            """
            INSERT INTO patient.Patients (Id, TenantId, MrNumber, Name, CnicEncrypted, Phone, Province, District, Address, CreatedAtUtc)
            VALUES (@Id, @TenantId, @MrNumber, @Name, @CnicEncrypted, @Phone, @Province, @District, @Address, @CreatedAtUtc)
            """,
            new
            {
                patient.Id,
                patient.TenantId,
                patient.MrNumber,
                patient.Name,
                CnicEncrypted = cnic.Protect(patient.CnicDigits),
                patient.Phone,
                patient.Province,
                patient.District,
                patient.Address,
                patient.CreatedAtUtc,
            });
        return patient;
    }
}

public sealed class SqlBillingRepository(ISqlConnectionFactory db) : IBillingRepository
{
    private const string BillingHeaderSelect = """
        Id, TenantId, OutletId, PatientId, InvoiceNumber, InvoiceDate, Subtotal, TaxAmount, GrandTotal,
        FiscalStatus, FbrIrn, LifecycleStatus, CreatedByUserId, UpdatedByUserId, UpdatedAtUtc, RowVersion
        """;

    public async Task<BillingInvoice?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var header = await conn.QuerySingleOrDefaultAsync<BillingInvoice>(
            $"""
            SELECT {BillingHeaderSelect}
            FROM billing.Billings WHERE Id = @id AND TenantId = @tenantId
            """,
            new { id, tenantId });
        if (header is null) return null;
        var lines = (await conn.QueryAsync<BillingLine>(
            """
            SELECT Id, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, HsCode, LineType
            FROM billing.BillingLines WHERE BillingId = @id
            """,
            new { id })).ToList();
        header.Lines = lines;
        return header;
    }

    public async Task<BillingInvoice?> GetByInvoiceNumberAsync(Guid tenantId, string invoiceNumber, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var id = await conn.QuerySingleOrDefaultAsync<Guid?>(
            """
            SELECT Id FROM billing.Billings
            WHERE TenantId = @tenantId AND InvoiceNumber = @invoiceNumber
            """,
            new { tenantId, invoiceNumber });
        return id is null ? null : await GetByIdAsync(tenantId, id.Value, ct);
    }

    public async Task<BillingInvoice> CreateAsync(BillingInvoice billing, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(billing.TenantId, ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await conn.ExecuteAsync(
            """
            INSERT INTO billing.Billings (Id, TenantId, OutletId, PatientId, InvoiceNumber, InvoiceDate, Subtotal, TaxAmount, GrandTotal,
                FiscalStatus, FbrIrn, LifecycleStatus, CreatedByUserId, UpdatedByUserId, UpdatedAtUtc)
            VALUES (@Id, @TenantId, @OutletId, @PatientId, @InvoiceNumber, @InvoiceDate, @Subtotal, @TaxAmount, @GrandTotal,
                @FiscalStatus, @FbrIrn, @LifecycleStatus, @CreatedByUserId, @UpdatedByUserId, @UpdatedAtUtc)
            """,
            billing, tx);
        foreach (var line in billing.Lines)
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO billing.BillingLines (Id, BillingId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, HsCode, LineType)
                VALUES (@Id, @BillingId, @Description, @Quantity, @Rate, @Amount, @TaxRatePercent, @TaxAmount, @HsCode, @LineType)
                """,
                new
                {
                    line.Id,
                    BillingId = billing.Id,
                    line.Description,
                    line.Quantity,
                    line.Rate,
                    line.Amount,
                    line.TaxRatePercent,
                    line.TaxAmount,
                    line.HsCode,
                    line.LineType,
                },
                tx);
        }
        await tx.CommitAsync(ct);
        return await GetByIdAsync(billing.TenantId, billing.Id, ct) ?? billing;
    }

    public async Task UpdateDraftAsync(Guid tenantId, BillingInvoice billing, byte[] expectedRowVersion, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        var updated = await conn.ExecuteAsync(
            """
            UPDATE billing.Billings
            SET OutletId = @OutletId, PatientId = @PatientId, Subtotal = @Subtotal, TaxAmount = @TaxAmount, GrandTotal = @GrandTotal,
                UpdatedByUserId = @UpdatedByUserId, UpdatedAtUtc = @UpdatedAtUtc
            WHERE Id = @Id AND TenantId = @tenantId AND LifecycleStatus = 0 AND RowVersion = @expectedRowVersion
            """,
            new
            {
                billing.OutletId,
                billing.PatientId,
                billing.Subtotal,
                billing.TaxAmount,
                billing.GrandTotal,
                billing.UpdatedByUserId,
                billing.UpdatedAtUtc,
                billing.Id,
                tenantId,
                expectedRowVersion,
            },
            tx);
        if (updated == 0)
            throw new InvalidOperationException("draft_concurrency_conflict");

        await conn.ExecuteAsync("DELETE FROM billing.BillingLines WHERE BillingId = @Id", new { billing.Id }, tx);
        foreach (var line in billing.Lines)
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO billing.BillingLines (Id, BillingId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, HsCode, LineType)
                VALUES (@Id, @BillingId, @Description, @Quantity, @Rate, @Amount, @TaxRatePercent, @TaxAmount, @HsCode, @LineType)
                """,
                new
                {
                    line.Id,
                    BillingId = billing.Id,
                    line.Description,
                    line.Quantity,
                    line.Rate,
                    line.Amount,
                    line.TaxRatePercent,
                    line.TaxAmount,
                    line.HsCode,
                    line.LineType,
                },
                tx);
        }

        await tx.CommitAsync(ct);
    }

    public async Task DeleteDraftAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        var exists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM billing.Billings WHERE Id = @id AND TenantId = @tenantId AND LifecycleStatus = 0",
            new { id, tenantId },
            tx);
        if (exists == 0)
            throw new InvalidOperationException("billing_not_draft");
        await conn.ExecuteAsync("DELETE FROM billing.BillingLines WHERE BillingId = @id", new { id }, tx);
        await conn.ExecuteAsync(
            "DELETE FROM billing.Billings WHERE Id = @id AND TenantId = @tenantId AND LifecycleStatus = 0",
            new { id, tenantId },
            tx);
        await tx.CommitAsync(ct);
    }

    public async Task FinalizeDraftAsync(Guid tenantId, BillingInvoice billing, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        var updated = await conn.ExecuteAsync(
            """
            UPDATE billing.Billings
            SET OutletId = @OutletId, PatientId = @PatientId, InvoiceNumber = @InvoiceNumber, InvoiceDate = @InvoiceDate,
                Subtotal = @Subtotal, TaxAmount = @TaxAmount, GrandTotal = @GrandTotal, FiscalStatus = @FiscalStatus,
                LifecycleStatus = @LifecycleStatus, UpdatedByUserId = @UpdatedByUserId, UpdatedAtUtc = @UpdatedAtUtc
            WHERE Id = @Id AND TenantId = @tenantId AND LifecycleStatus = 0
            """,
            new
            {
                billing.OutletId,
                billing.PatientId,
                billing.InvoiceNumber,
                billing.InvoiceDate,
                billing.Subtotal,
                billing.TaxAmount,
                billing.GrandTotal,
                FiscalStatus = (byte)billing.FiscalStatus,
                LifecycleStatus = (byte)billing.LifecycleStatus,
                billing.UpdatedByUserId,
                billing.UpdatedAtUtc,
                billing.Id,
                tenantId,
            },
            tx);
        if (updated == 0)
            throw new InvalidOperationException("billing_not_draft");

        await conn.ExecuteAsync("DELETE FROM billing.BillingLines WHERE BillingId = @Id", new { billing.Id }, tx);
        foreach (var line in billing.Lines)
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO billing.BillingLines (Id, BillingId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, HsCode, LineType)
                VALUES (@Id, @BillingId, @Description, @Quantity, @Rate, @Amount, @TaxRatePercent, @TaxAmount, @HsCode, @LineType)
                """,
                new
                {
                    line.Id,
                    BillingId = billing.Id,
                    line.Description,
                    line.Quantity,
                    line.Rate,
                    line.Amount,
                    line.TaxRatePercent,
                    line.TaxAmount,
                    line.HsCode,
                    line.LineType,
                },
                tx);
        }

        await tx.CommitAsync(ct);
    }

    public async Task UpdateFiscalAsync(Guid tenantId, Guid billingId, FiscalStatus status, string? irn, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            "UPDATE billing.Billings SET FiscalStatus = @status, FbrIrn = @irn WHERE Id = @billingId AND TenantId = @tenantId",
            new { status = (byte)status, irn, billingId, tenantId });
    }

    public async Task<IReadOnlyList<BillingInvoice>> ListLedgerAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        Guid? patientId,
        string? search,
        bool includeDrafts,
        CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var normalizedSearch = BillingLedgerSearch.Normalize(search);
        var sql = """
            SELECT b.Id, b.TenantId, b.OutletId, b.PatientId, b.InvoiceNumber, b.InvoiceDate, b.Subtotal, b.TaxAmount, b.GrandTotal,
                   b.FiscalStatus, b.FbrIrn, b.LifecycleStatus, b.CreatedByUserId, b.UpdatedByUserId, b.UpdatedAtUtc, b.RowVersion
            FROM billing.Billings b
            """;
        if (normalizedSearch is not null)
        {
            sql += """
                
                INNER JOIN patient.Patients p ON p.Id = b.PatientId AND p.TenantId = b.TenantId
                """;
        }

        sql += " WHERE b.TenantId = @tenantId";
        if (!includeDrafts)
            sql += " AND b.LifecycleStatus = 1";
        if (outletId is Guid) sql += " AND b.OutletId = @outletId";
        if (from.HasValue) sql += " AND b.InvoiceDate >= @from";
        if (to.HasValue) sql += " AND b.InvoiceDate <= @to";
        if (patientId is Guid) sql += " AND b.PatientId = @patientId";
        if (normalizedSearch is not null)
        {
            sql += """
                 AND (
                    b.InvoiceNumber LIKE @searchPattern
                    OR p.MrNumber LIKE @searchPattern
                    OR p.Name LIKE @searchPattern
                )
                """;
        }

        sql += " ORDER BY b.InvoiceDate DESC, b.InvoiceNumber DESC";
        var searchPattern = normalizedSearch is null
            ? null
            : BillingLedgerSearch.ToSqlLikePattern(normalizedSearch);
        var rows = (await conn.QueryAsync<BillingInvoice>(
            sql,
            new { tenantId, from, to, outletId, patientId, searchPattern })).ToList();
        return rows;
    }

    public async Task<(IReadOnlyList<BillingInvoice> Items, int TotalCount)> ListLedgerPageAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        Guid? patientId,
        string? search,
        bool includeDrafts,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var normalizedSearch = BillingLedgerSearch.Normalize(search);
        var fromJoin = """
            FROM billing.Billings b
            """;
        if (normalizedSearch is not null)
        {
            fromJoin += """
                
                INNER JOIN patient.Patients p ON p.Id = b.PatientId AND p.TenantId = b.TenantId
                """;
        }

        var where = " WHERE b.TenantId = @tenantId";
        if (!includeDrafts)
            where += " AND b.LifecycleStatus = 1";
        if (outletId is Guid) where += " AND b.OutletId = @outletId";
        if (from.HasValue) where += " AND b.InvoiceDate >= @from";
        if (to.HasValue) where += " AND b.InvoiceDate <= @to";
        if (patientId is Guid) where += " AND b.PatientId = @patientId";
        if (normalizedSearch is not null)
        {
            where += """
                 AND (
                    b.InvoiceNumber LIKE @searchPattern
                    OR p.MrNumber LIKE @searchPattern
                    OR p.Name LIKE @searchPattern
                )
                """;
        }

        var searchPattern = normalizedSearch is null
            ? null
            : BillingLedgerSearch.ToSqlLikePattern(normalizedSearch);
        var args = new { tenantId, from, to, outletId, patientId, searchPattern, offset = (page - 1) * pageSize, pageSize };

        var totalCount = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) {fromJoin}{where}", args);
        if (totalCount == 0)
            return ([], 0);

        var select = """
            SELECT b.Id, b.TenantId, b.OutletId, b.PatientId, b.InvoiceNumber, b.InvoiceDate, b.Subtotal, b.TaxAmount, b.GrandTotal,
                   b.FiscalStatus, b.FbrIrn, b.LifecycleStatus, b.CreatedByUserId, b.UpdatedByUserId, b.UpdatedAtUtc, b.RowVersion
            """;
        var dataSql =
            $"{select}{fromJoin}{where} ORDER BY b.InvoiceDate DESC, b.InvoiceNumber DESC OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";
        var rows = (await conn.QueryAsync<BillingInvoice>(dataSql, args)).ToList();
        return (rows, totalCount);
    }

    public async Task<(IReadOnlyList<BillingDraftListRow> Items, int TotalCount)> ListDraftsPageAsync(
        Guid tenantId,
        Guid? outletId,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var fromJoin = """
            FROM billing.Billings b
            INNER JOIN patient.Patients p ON p.Id = b.PatientId AND p.TenantId = b.TenantId
            """;
        var where = " WHERE b.TenantId = @tenantId AND b.LifecycleStatus = 0";
        if (outletId is Guid) where += " AND b.OutletId = @outletId";
        var args = new { tenantId, outletId, offset = (page - 1) * pageSize, pageSize };
        var totalCount = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) {fromJoin}{where}", args);
        if (totalCount == 0)
            return ([], 0);

        var sql = $"""
            SELECT b.Id, b.InvoiceNumber, b.PatientId, p.Name AS PatientName, b.GrandTotal, b.UpdatedAtUtc, b.RowVersion
            {fromJoin}{where}
            ORDER BY b.UpdatedAtUtc DESC
            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY
            """;
        var rows = (await conn.QueryAsync<BillingDraftListRow>(sql, args)).ToList();
        return (rows, totalCount);
    }

    public async Task<IReadOnlyList<BillingInvoice>> ListByPatientIdAsync(
        Guid tenantId,
        Guid patientId,
        int limit,
        CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var sql = """
            SELECT TOP (@limit) Id, TenantId, OutletId, PatientId, InvoiceNumber, InvoiceDate, Subtotal, TaxAmount, GrandTotal,
                   FiscalStatus, FbrIrn, LifecycleStatus, CreatedByUserId, UpdatedByUserId, UpdatedAtUtc, RowVersion
            FROM billing.Billings
            WHERE TenantId = @tenantId AND PatientId = @patientId AND LifecycleStatus = 1
            ORDER BY InvoiceDate DESC, InvoiceNumber DESC
            """;
        var rows = (await conn.QueryAsync<BillingInvoice>(sql, new { tenantId, patientId, limit })).ToList();
        return rows;
    }

    public async Task<IReadOnlyList<ServiceRevenueRow>> ListServiceRevenueAsync(
        Guid tenantId,
        DateOnly? from,
        DateOnly? to,
        Guid? outletId,
        CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var sql = """
            SELECT l.Description AS ServiceName,
                   SUM(l.Quantity) AS Quantity,
                   COUNT(DISTINCT b.Id) AS InvoiceCount,
                   SUM(l.Amount) AS Subtotal,
                   SUM(l.TaxAmount) AS TaxAmount,
                   SUM(l.Amount + l.TaxAmount) AS GrandTotal
            FROM billing.BillingLines l
            INNER JOIN billing.Billings b ON b.Id = l.BillingId
            WHERE b.TenantId = @tenantId AND b.LifecycleStatus = 1
            """;
        if (outletId is Guid) sql += " AND b.OutletId = @outletId";
        if (from.HasValue) sql += " AND b.InvoiceDate >= @from";
        if (to.HasValue) sql += " AND b.InvoiceDate <= @to";
        sql += " GROUP BY l.Description ORDER BY GrandTotal DESC";
        var rows = await conn.QueryAsync<ServiceRevenueRow>(sql, new { tenantId, from, to, outletId });
        return rows.ToList();
    }
}

public sealed class SqlFiscalSubmissionRepository(ISqlConnectionFactory db) : IFiscalSubmissionRepository
{
    public async Task AddAsync(
        Guid tenantId,
        Guid billingId,
        string request,
        string? response,
        bool success,
        string? irn,
        string? error,
        string? invoiceNumberOverride,
        CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            """
            INSERT INTO fiscal.FiscalSubmissions (Id, TenantId, BillingId, RequestPayload, ResponsePayload, Success, Irn, ErrorMessage)
            VALUES (NEWID(), @tenantId, @billingId, @request, @response, @success, @irn, @error)
            """,
            new { tenantId, billingId, request, response, success, irn, error });
    }

    public async Task<IReadOnlyList<FiscalSubmissionRow>> ListAsync(Guid tenantId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var sql = """
            SELECT f.Id, f.BillingId,
                   COALESCE(b.InvoiceNumber, cn.CreditNoteNumber) AS InvoiceNumber,
                   f.SubmittedAtUtc, f.Success, f.Irn, f.ErrorMessage
            FROM fiscal.FiscalSubmissions f
            LEFT JOIN billing.Billings b ON b.Id = f.BillingId
            LEFT JOIN billing.CreditNotes cn ON cn.Id = f.BillingId
            WHERE f.TenantId = @tenantId
            """;
        if (from.HasValue) sql += " AND CAST(f.SubmittedAtUtc AS DATE) >= @from";
        if (to.HasValue) sql += " AND CAST(f.SubmittedAtUtc AS DATE) <= @to";
        sql += " ORDER BY f.SubmittedAtUtc DESC";
        var rows = await conn.QueryAsync<FiscalSubmissionRow>(sql, new { tenantId, from, to });
        return rows.ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetLatestFailedErrorMessagesAsync(
        Guid tenantId,
        IReadOnlyCollection<Guid> billingIds,
        CancellationToken ct)
    {
        if (billingIds.Count == 0)
            return new Dictionary<Guid, string>();

        await using var conn = await db.OpenAsync(tenantId, ct);
        const string sql = """
            SELECT BillingId, ErrorMessage
            FROM (
                SELECT f.BillingId, f.ErrorMessage,
                       ROW_NUMBER() OVER (PARTITION BY f.BillingId ORDER BY f.SubmittedAtUtc DESC) AS rn
                FROM fiscal.FiscalSubmissions f
                WHERE f.TenantId = @tenantId
                  AND f.Success = 0
                  AND f.BillingId IN @billingIds
                  AND f.ErrorMessage IS NOT NULL
            ) x
            WHERE x.rn = 1
            """;
        var rows = await conn.QueryAsync<(Guid BillingId, string ErrorMessage)>(
            sql,
            new { tenantId, billingIds = billingIds.Distinct().ToArray() });
        return rows.ToDictionary(r => r.BillingId, r => r.ErrorMessage);
    }
}

public sealed class SqlOutboxRepository(ISqlConnectionFactory db) : IOutboxRepository
{
    public async Task EnqueueAsync(Guid tenantId, string messageType, string payload, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            """
            INSERT INTO outbox.OutboxMessages (Id, TenantId, MessageType, Payload, Status, Attempts)
            VALUES (NEWID(), @tenantId, @messageType, @payload, 0, 0)
            """,
            new { tenantId, messageType, payload });
    }

    public async Task<IReadOnlyList<OutboxMessage>> ClaimPendingAsync(int batchSize, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(InMemorySeed.DemoTenantId, ct, bypassRls: true);
        var rows = await conn.QueryAsync<OutboxMessage>(
            """
            SELECT TOP (@batchSize) Id, TenantId, MessageType, Payload, Attempts
            FROM outbox.OutboxMessages WITH (READPAST, UPDLOCK, ROWLOCK)
            WHERE Status = 0 AND Attempts < 5
            ORDER BY CreatedAtUtc
            """,
            new { batchSize });
        var list = rows.ToList();
        foreach (var msg in list)
        {
            await conn.ExecuteAsync("UPDATE outbox.OutboxMessages SET Status = 1 WHERE Id = @Id", new { msg.Id });
        }
        return list;
    }

    public async Task MarkCompletedAsync(Guid id, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(InMemorySeed.DemoTenantId, ct, bypassRls: true);
        await conn.ExecuteAsync(
            "UPDATE outbox.OutboxMessages SET Status = 2, ProcessedAtUtc = SYSUTCDATETIME() WHERE Id = @id",
            new { id });
    }

    public async Task MarkFailedAsync(Guid id, string error, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(InMemorySeed.DemoTenantId, ct, bypassRls: true);
        await conn.ExecuteAsync(
            """
            UPDATE outbox.OutboxMessages SET Status = 0, Attempts = Attempts + 1, LastError = @error
            WHERE Id = @id
            """,
            new { id, error });
    }

    public async Task<int> CountPendingAsync(Guid tenantId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM outbox.OutboxMessages WHERE TenantId = @tenantId AND Status = 0",
            new { tenantId });
    }
}

public sealed class SqlTenantRepository(ISqlConnectionFactory db, ISecretProtector secrets) : ITenantRepository
{
    public async Task<Guid?> ResolveIdBySlugAsync(string slug, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(InMemorySeed.DemoTenantId, ct, bypassRls: true);
        return await conn.QuerySingleOrDefaultAsync<Guid?>(
            "SELECT Id FROM tenant.Tenants WHERE Slug = @slug AND IsActive = 1",
            new { slug });
    }

    public async Task<TenantRecord?> GetAsync(Guid tenantId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var row = await conn.QuerySingleOrDefaultAsync<dynamic>(
            """
            SELECT Id, Name, NtnOrCnic, Province, Address, UseSandbox,
                   FbrBearerTokenSandbox, FbrBearerTokenProduction,
                   FbrBearerTokenSandboxExpiresUtc, FbrBearerTokenProductionExpiresUtc
            FROM tenant.Tenants WHERE Id = @tenantId AND IsActive = 1
            """,
            new { tenantId });
        if (row is null) return null;
        var sandboxToken = row.FbrBearerTokenSandbox is byte[] sb ? SecretBlob.ReadToken(sb, secrets) : null;
        var prodToken = row.FbrBearerTokenProduction is byte[] pb ? SecretBlob.ReadToken(pb, secrets) : null;
        if (string.IsNullOrWhiteSpace(sandboxToken))
            sandboxToken = Environment.GetEnvironmentVariable("FBR_SANDBOX_TOKEN");
        return new TenantRecord(
            (Guid)row.Id,
            (string)row.Name,
            (string)row.NtnOrCnic,
            (string)row.Province,
            (string)row.Address,
            sandboxToken,
            prodToken,
            ToDateOnly(row.FbrBearerTokenSandboxExpiresUtc),
            ToDateOnly(row.FbrBearerTokenProductionExpiresUtc),
            (bool)row.UseSandbox);
    }

    public async Task UpsertFbrSandboxTokenAsync(Guid tenantId, string bearerToken, DateOnly? expiresAt, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            """
            UPDATE tenant.Tenants
            SET FbrBearerTokenSandbox = @token,
                FbrBearerTokenSandboxExpiresUtc = @expiresUtc
            WHERE Id = @tenantId AND IsActive = 1
            """,
            new { tenantId, token = SecretBlob.WriteToken(bearerToken, secrets), expiresUtc = ToUtcMidnight(expiresAt) });
    }

    public async Task UpsertFbrProductionTokenAsync(Guid tenantId, string bearerToken, DateOnly? expiresAt, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            """
            UPDATE tenant.Tenants
            SET FbrBearerTokenProduction = @token,
                FbrBearerTokenProductionExpiresUtc = @expiresUtc
            WHERE Id = @tenantId AND IsActive = 1
            """,
            new { tenantId, token = SecretBlob.WriteToken(bearerToken, secrets), expiresUtc = ToUtcMidnight(expiresAt) });
    }

    private static DateOnly? ToDateOnly(object? value) =>
        value is DateTime dt ? DateOnly.FromDateTime(dt) : null;

    private static DateTime? ToUtcMidnight(DateOnly? date) =>
        date is { } d ? d.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) : null;

    public async Task UpdateUseSandboxAsync(Guid tenantId, bool useSandbox, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            """
            UPDATE tenant.Tenants SET UseSandbox = @useSandbox WHERE Id = @tenantId AND IsActive = 1
            """,
            new { tenantId, useSandbox });
    }
}

public sealed class SqlProvincialSubmissionRepository(ISqlConnectionFactory db) : IProvincialSubmissionRepository
{
    public async Task AddAsync(Guid tenantId, Guid billingId, string rail, string request, string? response, bool success, string? referenceNo, string? error, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            """
            INSERT INTO fiscal.ProvincialSubmissions (Id, TenantId, BillingId, Rail, RequestPayload, ResponsePayload, Success, ReferenceNo, ErrorMessage)
            VALUES (NEWID(), @tenantId, @billingId, @rail, @request, @response, @success, @referenceNo, @error)
            """,
            new { tenantId, billingId, rail, request, response, success, referenceNo, error });
    }

    public async Task<IReadOnlyList<ProvincialSubmissionRow>> ListAsync(Guid tenantId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var sql = """
            SELECT p.Id, p.BillingId,
                   COALESCE(cn.OriginalBillingId, p.BillingId) AS RetryBillingId,
                   COALESCE(b.InvoiceNumber, cn.CreditNoteNumber, '') AS InvoiceNumber,
                   p.Rail, p.SubmittedAtUtc, p.Success, p.ReferenceNo, p.ErrorMessage
            FROM fiscal.ProvincialSubmissions p
            LEFT JOIN billing.Billings b ON b.Id = p.BillingId AND b.TenantId = p.TenantId
            LEFT JOIN billing.CreditNotes cn ON cn.Id = p.BillingId AND cn.TenantId = p.TenantId
            WHERE p.TenantId = @tenantId
            """;
        if (from.HasValue) sql += " AND CAST(p.SubmittedAtUtc AS DATE) >= @from";
        if (to.HasValue) sql += " AND CAST(p.SubmittedAtUtc AS DATE) <= @to";
        sql += " ORDER BY p.SubmittedAtUtc DESC";
        var rows = await conn.QueryAsync<ProvincialSubmissionRow>(sql, new { tenantId, from, to });
        return rows.ToList();
    }

    public async Task<ProvincialSubmissionRow?> GetLatestForBillingAsync(Guid tenantId, Guid billingId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        return await conn.QuerySingleOrDefaultAsync<ProvincialSubmissionRow>(
            """
            SELECT TOP 1 p.Id, p.BillingId,
                   COALESCE(cn.OriginalBillingId, p.BillingId) AS RetryBillingId,
                   COALESCE(b.InvoiceNumber, cn.CreditNoteNumber, '') AS InvoiceNumber,
                   p.Rail, p.SubmittedAtUtc, p.Success, p.ReferenceNo, p.ErrorMessage
            FROM fiscal.ProvincialSubmissions p
            LEFT JOIN billing.Billings b ON b.Id = p.BillingId AND b.TenantId = p.TenantId
            LEFT JOIN billing.CreditNotes cn ON cn.Id = p.BillingId AND cn.TenantId = p.TenantId
            WHERE p.TenantId = @tenantId AND p.BillingId = @billingId
            ORDER BY p.SubmittedAtUtc DESC
            """,
            new { tenantId, billingId });
    }
}

public sealed class SqlCatalogRepository(ISqlConnectionFactory db) : ICatalogRepository
{
    private const string SelectColumns = """
        SELECT Id, TenantId, Name, DefaultRate, HsCode, LineType, SortOrder, IsActive
        FROM catalog.Services
        """;

    public async Task<IReadOnlyList<CatalogService>> ListActiveAsync(Guid tenantId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var rows = await conn.QueryAsync<CatalogService>(
            SelectColumns + " WHERE TenantId = @tenantId AND IsActive = 1 ORDER BY SortOrder, Name",
            new { tenantId });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<CatalogService>> ListAllAsync(Guid tenantId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var rows = await conn.QueryAsync<CatalogService>(
            SelectColumns + " WHERE TenantId = @tenantId ORDER BY SortOrder, Name",
            new { tenantId });
        return rows.ToList();
    }

    public async Task<CatalogService?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        return await conn.QuerySingleOrDefaultAsync<CatalogService>(
            SelectColumns + " WHERE TenantId = @tenantId AND Id = @id",
            new { tenantId, id });
    }

    public async Task<CatalogService> CreateAsync(CatalogService service, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(service.TenantId, ct);
        try
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO catalog.Services (Id, TenantId, Name, DefaultRate, HsCode, LineType, SortOrder, IsActive)
                VALUES (@Id, @TenantId, @Name, @DefaultRate, @HsCode, @LineType, @SortOrder, @IsActive)
                """,
                service);
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException("catalog_duplicate_name");
        }

        return service;
    }

    public async Task UpdateAsync(CatalogService service, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(service.TenantId, ct);
        try
        {
            var rows = await conn.ExecuteAsync(
                """
                UPDATE catalog.Services
                SET Name = @Name, DefaultRate = @DefaultRate, HsCode = @HsCode, LineType = @LineType, SortOrder = @SortOrder, IsActive = @IsActive
                WHERE Id = @Id AND TenantId = @TenantId
                """,
                service);
            if (rows == 0)
                throw new InvalidOperationException("catalog_service_not_found");
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new InvalidOperationException("catalog_duplicate_name");
        }
    }
}