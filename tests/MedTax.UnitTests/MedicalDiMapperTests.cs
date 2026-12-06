using Pakistan.Fiscal.Core.Contracts;
using Pakistan.Fiscal.Core.Mapping;

namespace MedTax.UnitTests;

public sealed class MedicalDiMapperTests
{
    [Fact]
    public void Map_includes_items_and_seller()
    {
        var doc = new FiscalDocument(
            "Sale Invoice",
            new DateOnly(2026, 12, 4),
            new FiscalParty("1234567", "Demo Medical", "Punjab", "Lahore", "Registered"),
            new FiscalParty("3520212345678", "Patient", "Punjab", "Lahore", "Unregistered"),
            [new FiscalLine("998314", "Consultation", 1, "Numbers, pieces, units", 1500m, 1500m, 0m, "Standard Rate", 1)],
            "SN009");
        var payload = (Dictionary<string, object?>)new MedicalDiMapper().Map(doc);
        Assert.Equal("Demo Medical", payload["sellerBusinessName"]);
        Assert.Equal("SN009", payload["scenarioId"]);
        Assert.NotNull(payload["items"]);
        Assert.True(payload["items"] is IList<object> or System.Collections.IList);
    }
}