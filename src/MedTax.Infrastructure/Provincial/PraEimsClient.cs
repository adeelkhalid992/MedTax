using System.Net.Http.Json;
using System.Text.Json;
using MedTax.Application.Abstractions.Provincial;
using Microsoft.Extensions.Options;

namespace MedTax.Infrastructure.Provincial;

public sealed class PraEimsClient(IHttpClientFactory httpClientFactory, IOptions<PraOptions> options) : IProvincialFiscalClient
{
    private readonly PraOptions _options = options.Value;

    public async Task<ProvincialPostResult> SubmitPunjabPraInvoiceAsync(
        ProvincialServiceInvoice invoice,
        string? apiKey,
        CancellationToken ct)
    {
        if (_options.UseMockClient || string.IsNullOrWhiteSpace(_options.BaseUrl))
            return new ProvincialPostResult(
                true,
                $"PRA-MOCK-{invoice.InvoiceNumber}",
                """{"status":"accepted","mode":"mock"}""",
                null);

        if (string.IsNullOrWhiteSpace(apiKey))
            return new ProvincialPostResult(false, null, null, "pra_api_key_missing");

        var payload = new
        {
            sellerRegistrationNo = invoice.SellerNtn,
            invoiceNo = invoice.InvoiceNumber,
            invoiceDate = invoice.InvoiceDate.ToString("yyyy-MM-dd"),
            serviceDescription = invoice.ServiceDescription,
            taxableAmount = invoice.TaxableAmount,
            taxRate = invoice.TaxRatePercent,
            taxAmount = invoice.TaxAmount,
            buyerName = invoice.BuyerName,
        };

        var client = httpClientFactory.CreateClient("pra");
        client.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"Bearer {apiKey}");

        var url = _options.BaseUrl.TrimEnd('/') + "/api/v1/invoices";
        var response = await client.PostAsJsonAsync(url, payload, ct);
        var raw = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            return new ProvincialPostResult(false, null, raw, $"pra_http_{(int)response.StatusCode}");

        try
        {
            using var doc = JsonDocument.Parse(raw);
            var refNo = doc.RootElement.TryGetProperty("referenceNo", out var r) ? r.GetString()
                : doc.RootElement.TryGetProperty("invoiceId", out var i) ? i.GetString()
                : null;
            return new ProvincialPostResult(!string.IsNullOrWhiteSpace(refNo), refNo, raw, null);
        }
        catch (JsonException)
        {
            return new ProvincialPostResult(false, null, raw, "pra_parse_error");
        }
    }

    public async Task<ProvincialPostResult> SubmitPunjabPraCreditAsync(
        ProvincialCreditInvoice invoice,
        string? apiKey,
        CancellationToken ct)
    {
        if (_options.UseMockClient || string.IsNullOrWhiteSpace(_options.BaseUrl))
            return new ProvincialPostResult(
                true,
                $"PRA-MOCK-CR-{invoice.CreditNoteNumber}",
                """{"status":"accepted","mode":"mock","documentType":"credit"}""",
                null);

        if (string.IsNullOrWhiteSpace(apiKey))
            return new ProvincialPostResult(false, null, null, "pra_api_key_missing");

        var payload = new
        {
            documentType = "credit",
            sellerRegistrationNo = invoice.SellerNtn,
            creditNoteNo = invoice.CreditNoteNumber,
            creditNoteDate = invoice.CreditNoteDate.ToString("yyyy-MM-dd"),
            originalInvoiceNo = invoice.OriginalInvoiceNumber,
            originalReferenceNo = invoice.OriginalReferenceNo,
            serviceDescription = invoice.ServiceDescription,
            taxableAmount = invoice.TaxableAmount,
            taxRate = invoice.TaxRatePercent,
            taxAmount = invoice.TaxAmount,
            buyerName = invoice.BuyerName,
        };

        var client = httpClientFactory.CreateClient("pra");
        client.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"Bearer {apiKey}");

        var url = _options.BaseUrl.TrimEnd('/') + "/api/v1/invoices/credit";
        var response = await client.PostAsJsonAsync(url, payload, ct);
        var raw = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            return new ProvincialPostResult(false, null, raw, $"pra_http_{(int)response.StatusCode}");

        try
        {
            using var doc = JsonDocument.Parse(raw);
            var refNo = doc.RootElement.TryGetProperty("referenceNo", out var r) ? r.GetString()
                : doc.RootElement.TryGetProperty("creditNoteId", out var c) ? c.GetString()
                : null;
            return new ProvincialPostResult(!string.IsNullOrWhiteSpace(refNo), refNo, raw, null);
        }
        catch (JsonException)
        {
            return new ProvincialPostResult(false, null, raw, "pra_parse_error");
        }
    }
}