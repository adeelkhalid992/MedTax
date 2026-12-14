namespace MedTax.Application.Reports;

public sealed record BillingLedgerPage(
    IReadOnlyList<BillingLedgerRow> Items,
    int TotalCount,
    int Page,
    int PageSize);