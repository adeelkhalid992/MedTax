namespace MedTax.Domain.Entities;

public sealed class CreditNote
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public Guid OriginalBillingId { get; init; }
    public Guid CreatedByUserId { get; init; }
    public string CreditNoteNumber { get; init; } = "";
    public DateOnly CreditNoteDate { get; set; }
    public string Reason { get; init; } = "";
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public FiscalStatus FiscalStatus { get; set; }
    public string? FbrIrn { get; set; }
    public IReadOnlyList<BillingLine> Lines { get; set; } = [];
}