using Pakistan.Fiscal.Core.Reference;

namespace MedTax.UnitTests;

public sealed class PakistanGeoTests
{
    [Fact]
    public void Lists_seven_provinces_and_territories()
    {
        Assert.Equal(7, PakistanGeo.ListProvinces().Count);
    }

    [Fact]
    public void Punjab_includes_Lahore()
    {
        var districts = PakistanGeo.ListDistricts("Punjab");
        Assert.Contains("Lahore", districts);
    }

    [Fact]
    public void Rejects_district_outside_province()
    {
        Assert.False(PakistanGeo.IsValidPair("Sindh", "Lahore"));
        Assert.True(PakistanGeo.IsValidPair("Punjab", "Lahore"));
    }

    [Fact]
    public void Canonicalizes_casing()
    {
        Assert.True(PakistanGeo.TryGetCanonicalDistrict("punjab", "lahore", out var p, out var d));
        Assert.Equal("Punjab", p);
        Assert.Equal("Lahore", d);
    }
}