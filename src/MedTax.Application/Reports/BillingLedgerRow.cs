using MedTax.Domain.Entities;

namespace MedTax.Application.Reports;

public sealed record BillingLedgerRow(
    Guid Id,
    string InvoiceNumber,
    DateOnly? InvoiceDate,
    InvoiceLifecycleStatus LifecycleStatus,
    string OutletName,
    Guid PatientId,
    string PatientName,
    string MrNumber,
    decimal Subtotal,
    decimal TaxAmount,
    decimal GrandTotal,
    FiscalStatus FiscalStatus,
    string? FbrIrn,
    int CreditNoteCount,
    decimal TotalCreditedGrandTotal,
    bool CanIssueMoreCredit,
    bool? InvoicePraFailed,
    bool CreditNotePraApplicable,
    bool? CreditNotePraFailed,
    FiscalStatus? LatestCreditNoteFiscalStatus,
    string? LatestFiscalErrorMessage,
    string? LatestProvincialErrorMessage);