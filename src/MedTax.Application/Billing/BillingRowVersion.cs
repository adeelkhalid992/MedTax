namespace MedTax.Application.Billing;

internal static class BillingRowVersion
{
    public static string ToBase64(byte[] rowVersion) => Convert.ToBase64String(rowVersion);

    public static byte[] FromBase64(string rowVersionBase64) =>
        Convert.FromBase64String(rowVersionBase64);
}