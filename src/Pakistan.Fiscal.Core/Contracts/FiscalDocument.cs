namespace Pakistan.Fiscal.Core.Contracts;

public enum FiscalEnvironmentMode { Sandbox, Production }

public sealed record FiscalParty(
    string RegistrationNumber,
    string BusinessName,
    string Province,
    string Address,
    string BuyerRegistrationType);

public sealed record FiscalLine(
    string HsCode,
    string Description,
    decimal Quantity,
    string Uom,
    decimal Rate,
    decimal ValueSalesExcludingSt,
    decimal SalesTaxApplicable,
    string SaleType,
    int LineType); // 1=Service, 2=Goods

public sealed record FiscalDocument(
    string InvoiceType,
    DateOnly InvoiceDate,
    FiscalParty Seller,
    FiscalParty? Buyer,
    IReadOnlyList<FiscalLine> Lines,
    string? ScenarioId,
    string? InvoiceRefNo = null);

public sealed record FiscalPostResult(
    bool Success,
    string? Irn,
    string? QrData,
    int HttpStatusCode,
    string RawResponse,
    string? ErrorCode,
    string? ErrorMessage);