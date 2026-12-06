using MedTax.Application.Settings;

namespace MedTax.UnitTests;

public sealed class FbrTokenExpiryTests
{
    [Fact]
    public void Expiring_within_ninety_days_flags_alert()
    {
        var asOf = new DateOnly(2026, 1, 1);
        var code = FbrTokenExpiry.AlertCode(true, asOf.AddDays(30), asOf);
        Assert.Equal("expiring_soon", code);
    }

    [Fact]
    public void Missing_expiry_when_token_ready()
    {
        Assert.Equal("missing_expiry", FbrTokenExpiry.AlertCode(true, null, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void No_alert_when_no_token()
    {
        Assert.Null(FbrTokenExpiry.AlertCode(false, null, new DateOnly(2026, 1, 1)));
    }
}