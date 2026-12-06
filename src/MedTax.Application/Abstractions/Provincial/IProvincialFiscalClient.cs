namespace MedTax.Application.Abstractions.Provincial;

public sealed record ProvincialServiceInvoice(
    string InvoiceNumber,
    DateOnly InvoiceDate,
    string SellerNtn,
    string SellerName,
    string BuyerName,
    decimal TaxableAmount,
    decimal TaxRatePercent,
    decimal TaxAmount,
    string ServiceDescription);

public sealed record ProvincialPostResult(
    bool Success,
    string? ReferenceNo,
    string? RawResponse,
    string? ErrorMessage);

public sealed record ProvincialCreditInvoice(
    string CreditNoteNumber,
    DateOnly CreditNoteDate,
    string OriginalInvoiceNumber,
    string? OriginalReferenceNo,
    string SellerNtn,
    string SellerName,
    string BuyerName,
    decimal TaxableAmount,
    decimal TaxRatePercent,
    decimal TaxAmount,
    string ServiceDescription);

public interface IProvincialFiscalClient
{
    Task<ProvincialPostResult> SubmitPunjabPraInvoiceAsync(
        ProvincialServiceInvoice invoice,
        string? apiKey,
        CancellationToken ct);

    Task<ProvincialPostResult> SubmitPunjabPraCreditAsync(
        ProvincialCreditInvoice invoice,
        string? apiKey,
        CancellationToken ct);
}