using System.Globalization;
using System.Text;
using MedTax.Application.Abstractions.Persistence;

namespace MedTax.Application.Reports;

public static class ServiceRevenueCsv
{
    public static string Format(IReadOnlyList<ServiceRevenueRow> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("ServiceName,Quantity,InvoiceCount,Subtotal,TaxAmount,GrandTotal");
        foreach (var r in rows)
        {
            sb.Append(CsvFormatting.Escape(r.ServiceName));
            sb.Append(',');
            sb.Append(r.Quantity.ToString(CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.InvoiceCount.ToString(CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.Subtotal.ToString(CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.Append(r.TaxAmount.ToString(CultureInfo.InvariantCulture));
            sb.Append(',');
            sb.AppendLine(r.GrandTotal.ToString(CultureInfo.InvariantCulture));
        }

        return sb.ToString();
    }
}