namespace MedTax.Domain.Entities;

public enum FiscalStatus : byte { NotRequired = 0, Pending = 1, Posted = 2, Failed = 3 }

public sealed class BillingInvoice
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public Guid OutletId { get; init; }
    public Guid PatientId { get; init; }
    public string InvoiceNumber { get; init; } = "";
    public DateOnly InvoiceDate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public FiscalStatus FiscalStatus { get; set; }
    public string? FbrIrn { get; set; }
    public IReadOnlyList<BillingLine> Lines { get; set; } = [];
}

public sealed class BillingLine
{
    public Guid Id { get; init; }
    /// <summary>Invoice line id when this row is on a credit note.</summary>
    public Guid? OriginalBillingLineId { get; init; }
    public string Description { get; set; } = "";
    public int Quantity { get; set; } = 1;
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
    public decimal TaxRatePercent { get; set; }
    public decimal TaxAmount { get; set; }
    public string? HsCode { get; set; }
    public byte LineType { get; set; } = 1;
}