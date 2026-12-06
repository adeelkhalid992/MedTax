using Pakistan.Fiscal.Core.Contracts;

namespace Pakistan.Fiscal.Core.Mapping;

public interface IMedicalDiMapper
{
    object Map(FiscalDocument document);
}

public sealed class MedicalDiMapper : IMedicalDiMapper
{
    public object Map(FiscalDocument document)
    {
        var payload = new Dictionary<string, object?>
        {
            ["invoiceType"] = document.InvoiceType,
            ["invoiceDate"] = document.InvoiceDate.ToString("yyyy-MM-dd"),
            ["sellerNTNCNIC"] = document.Seller.RegistrationNumber,
            ["sellerBusinessName"] = document.Seller.BusinessName,
            ["sellerProvince"] = document.Seller.Province,
            ["sellerAddress"] = document.Seller.Address,
            ["invoiceRefNo"] = document.InvoiceRefNo ?? "",
        };

        if (document.Buyer is not null)
        {
            payload["buyerNTNCNIC"] = document.Buyer.RegistrationNumber;
            payload["buyerBusinessName"] = document.Buyer.BusinessName;
            payload["buyerProvince"] = document.Buyer.Province;
            payload["buyerAddress"] = document.Buyer.Address;
            payload["buyerRegistrationType"] = document.Buyer.BuyerRegistrationType;
        }
        else
        {
            payload["buyerNTNCNIC"] = "";
            payload["buyerBusinessName"] = "Walk-in Patient";
            payload["buyerProvince"] = document.Seller.Province;
            payload["buyerAddress"] = "";
            payload["buyerRegistrationType"] = "Unregistered";
        }

        if (!string.IsNullOrWhiteSpace(document.ScenarioId))
            payload["scenarioId"] = document.ScenarioId;

        payload["items"] = document.Lines.Select(MapLine).ToList();
        return payload;
    }

    private static Dictionary<string, object?> MapLine(FiscalLine line) => new()
    {
        ["hsCode"] = line.HsCode,
        ["productDescription"] = line.Description,
        ["quantity"] = line.Quantity,
        ["uoM"] = line.Uom,
        ["rate"] = line.Rate,
        ["valueSalesExcludingST"] = line.ValueSalesExcludingSt,
        ["salesTaxApplicable"] = line.SalesTaxApplicable,
        ["saleType"] = line.SaleType,
        ["furtherTax"] = 0,
    };
}