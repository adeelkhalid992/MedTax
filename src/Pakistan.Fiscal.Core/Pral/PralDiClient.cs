using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Pakistan.Fiscal.Core.Contracts;

namespace Pakistan.Fiscal.Core.Pral;

public interface IPralDiClient
{
    Task<FiscalPostResult> SubmitInvoiceAsync(
        FiscalEnvironmentMode environment,
        string bearerToken,
        object invoicePayload,
        CancellationToken ct);
}

public static class PralResponseParser
{
    private static readonly JsonDocumentOptions ParseOptions = new() { AllowTrailingCommas = true };

    public static FiscalPostResult Parse(int httpStatusCode, string raw)
    {
        if (!httpStatusCode.ToString().StartsWith('2') || string.IsNullOrWhiteSpace(raw))
            return new(false, null, null, httpStatusCode, raw, httpStatusCode.ToString(), raw);

        try
        {
            using var doc = JsonDocument.Parse(raw, ParseOptions);
            var root = doc.RootElement;
            var invoiceNumber = root.TryGetProperty("invoiceNumber", out var invEl) ? invEl.GetString() : null;
            var (statusCode, errorCode, error) = ExtractValidationFields(root);
            var success = statusCode == "00" && !string.IsNullOrWhiteSpace(invoiceNumber);
            if (success)
                return new(true, invoiceNumber, invoiceNumber, httpStatusCode, raw, null, null);

            return new(false, invoiceNumber, null, httpStatusCode, raw,
                errorCode ?? statusCode ?? "Invalid",
                string.IsNullOrWhiteSpace(error) ? "FBR validation failed." : error);
        }
        catch (JsonException)
        {
            return new(false, null, null, httpStatusCode, raw, "ParseError", "Unable to parse FBR response.");
        }
    }

    private static (string? StatusCode, string? ErrorCode, string? Error) ExtractValidationFields(JsonElement root)
    {
        if (!root.TryGetProperty("validationResponse", out var vr))
            return (null, null, null);

        var statusCode = ReadStringOrNumber(vr, "statusCode");
        var errorCode = ReadStringOrNumber(vr, "errorCode");
        var error = vr.TryGetProperty("error", out var errEl) ? errEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(errorCode))
            errorCode = statusCode;
        return (statusCode, errorCode, error);
    }

    private static string? ReadStringOrNumber(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
    }
}

public sealed class PralDiClient(IHttpClientFactory httpClientFactory, IOptions<PralOptions> options) : IPralDiClient
{
    private readonly PralOptions _options = options.Value;

    public async Task<FiscalPostResult> SubmitInvoiceAsync(
        FiscalEnvironmentMode environment,
        string bearerToken,
        object invoicePayload,
        CancellationToken ct)
    {
        var url = environment == FiscalEnvironmentMode.Production
            ? _options.ProductionPostUrl
            : _options.SandboxPostUrl;
        var client = httpClientFactory.CreateClient("pral");
        client.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);

        try
        {
            var response = await client.PostAsJsonAsync(url, invoicePayload, ct);
            var raw = await response.Content.ReadAsStringAsync(ct);
            return PralResponseParser.Parse((int)response.StatusCode, raw);
        }
        catch (TaskCanceledException)
        {
            return new(false, null, null, 504, "{}", "Timeout", "FBR request timed out");
        }
        catch (Exception ex)
        {
            return new(false, null, null, 500, "{}", "Exception", ex.Message);
        }
    }
}