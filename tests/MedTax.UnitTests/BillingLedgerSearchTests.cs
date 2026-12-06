using MedTax.Application.Reports;

namespace MedTax.UnitTests;

public sealed class BillingLedgerSearchTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(" a ", null)]
    [InlineData("ab", "ab")]
    [InlineData("  INV-1  ", "INV-1")]
    public void Normalize_applies_minimum_length(string? input, string? expected)
    {
        Assert.Equal(expected, BillingLedgerSearch.Normalize(input));
    }

    [Fact]
    public void ToSqlLikePattern_escapes_wildcards()
    {
        Assert.Equal("%a[%]b[_]c%", BillingLedgerSearch.ToSqlLikePattern("a%b_c"));
    }
}