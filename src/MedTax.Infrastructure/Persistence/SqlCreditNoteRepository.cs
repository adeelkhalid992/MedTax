using Dapper;
using MedTax.Application.Abstractions.Persistence;
using MedTax.Domain.Entities;

namespace MedTax.Infrastructure.Persistence;

public sealed class SqlCreditNoteRepository(ISqlConnectionFactory db) : ICreditNoteRepository
{
    public async Task<CreditNote?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var header = await conn.QuerySingleOrDefaultAsync<CreditNoteHeader>(
            """
            SELECT Id, TenantId, OriginalBillingId, CreatedByUserId, CreditNoteNumber, CreditNoteDate,
                   Reason, Subtotal, TaxAmount, GrandTotal, FiscalStatus, FbrIrn
            FROM billing.CreditNotes
            WHERE TenantId = @tenantId AND Id = @id
            """,
            new { tenantId, id });
        if (header is null)
            return null;

        var lines = await conn.QueryAsync<BillingLine>(
            """
            SELECT Id, OriginalBillingLineId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, HsCode, LineType
            FROM billing.CreditNoteLines
            WHERE CreditNoteId = @id
            """,
            new { id });
        return header.ToEntity(lines.ToList());
    }

    public async Task<CreditNote?> GetByOriginalBillingIdAsync(Guid tenantId, Guid billingId, CancellationToken ct)
    {
        var list = await ListByOriginalBillingIdAsync(tenantId, billingId, ct);
        return list.FirstOrDefault();
    }

    public async Task<IReadOnlyList<CreditNote>> ListByOriginalBillingIdAsync(Guid tenantId, Guid billingId, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        var headers = (await conn.QueryAsync<CreditNoteHeader>(
            """
            SELECT Id, TenantId, OriginalBillingId, CreatedByUserId, CreditNoteNumber, CreditNoteDate,
                   Reason, Subtotal, TaxAmount, GrandTotal, FiscalStatus, FbrIrn
            FROM billing.CreditNotes
            WHERE TenantId = @tenantId AND OriginalBillingId = @billingId
            ORDER BY CreditNoteDate DESC, CreditNoteNumber DESC
            """,
            new { tenantId, billingId })).ToList();

        var result = new List<CreditNote>(headers.Count);
        foreach (var header in headers)
        {
            var lines = await conn.QueryAsync<BillingLine>(
                """
                SELECT Id, OriginalBillingLineId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, HsCode, LineType
                FROM billing.CreditNoteLines
                WHERE CreditNoteId = @id
                """,
                new { id = header.Id });
            result.Add(header.ToEntity(lines.ToList()));
        }

        return result;
    }

    public async Task<CreditNote> CreateAsync(CreditNote creditNote, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(creditNote.TenantId, ct);
        await conn.ExecuteAsync(
            """
            INSERT INTO billing.CreditNotes (
                Id, TenantId, OriginalBillingId, CreatedByUserId, CreditNoteNumber, CreditNoteDate, Reason,
                Subtotal, TaxAmount, GrandTotal, FiscalStatus, FbrIrn)
            VALUES (
                @Id, @TenantId, @OriginalBillingId, @CreatedByUserId, @CreditNoteNumber, @CreditNoteDate, @Reason,
                @Subtotal, @TaxAmount, @GrandTotal, @FiscalStatus, @FbrIrn)
            """,
            new
            {
                creditNote.Id,
                creditNote.TenantId,
                creditNote.OriginalBillingId,
                creditNote.CreatedByUserId,
                creditNote.CreditNoteNumber,
                creditNote.CreditNoteDate,
                creditNote.Reason,
                creditNote.Subtotal,
                creditNote.TaxAmount,
                creditNote.GrandTotal,
                FiscalStatus = (byte)creditNote.FiscalStatus,
                creditNote.FbrIrn,
            });

        foreach (var line in creditNote.Lines)
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO billing.CreditNoteLines (
                    Id, CreditNoteId, OriginalBillingLineId, Description, Quantity, Rate, Amount, TaxRatePercent, TaxAmount, HsCode, LineType)
                VALUES (
                    @Id, @CreditNoteId, @OriginalBillingLineId, @Description, @Quantity, @Rate, @Amount, @TaxRatePercent, @TaxAmount, @HsCode, @LineType)
                """,
                new
                {
                    line.Id,
                    CreditNoteId = creditNote.Id,
                    line.OriginalBillingLineId,
                    line.Description,
                    line.Quantity,
                    line.Rate,
                    line.Amount,
                    line.TaxRatePercent,
                    line.TaxAmount,
                    line.HsCode,
                    line.LineType,
                });
        }

        return creditNote;
    }

    public async Task UpdateFiscalAsync(Guid tenantId, Guid creditNoteId, FiscalStatus status, string? irn, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(tenantId, ct);
        await conn.ExecuteAsync(
            """
            UPDATE billing.CreditNotes SET FiscalStatus = @status, FbrIrn = @irn
            WHERE TenantId = @tenantId AND Id = @creditNoteId
            """,
            new { tenantId, creditNoteId, status = (byte)status, irn });
    }

    private sealed class CreditNoteHeader
    {
        public Guid Id { get; init; }
        public Guid TenantId { get; init; }
        public Guid OriginalBillingId { get; init; }
        public Guid CreatedByUserId { get; init; }
        public string CreditNoteNumber { get; init; } = "";
        public DateOnly CreditNoteDate { get; init; }
        public string Reason { get; init; } = "";
        public decimal Subtotal { get; init; }
        public decimal TaxAmount { get; init; }
        public decimal GrandTotal { get; init; }
        public byte FiscalStatus { get; init; }
        public string? FbrIrn { get; init; }

        public CreditNote ToEntity(IReadOnlyList<BillingLine> lines) => new()
        {
            Id = Id,
            TenantId = TenantId,
            OriginalBillingId = OriginalBillingId,
            CreatedByUserId = CreatedByUserId,
            CreditNoteNumber = CreditNoteNumber,
            CreditNoteDate = CreditNoteDate,
            Reason = Reason,
            Subtotal = Subtotal,
            TaxAmount = TaxAmount,
            GrandTotal = GrandTotal,
            FiscalStatus = (FiscalStatus)FiscalStatus,
            FbrIrn = FbrIrn,
            Lines = lines,
        };
    }
}