using MedTax.Application.Billing;
using Pakistan.Fiscal.Core.Validation;

namespace MedTax.UnitTests;

public sealed class BillingCalculationsTests
{
    [Fact]
    public void RequiresFbrPosting_when_fee_below_500()
    {
        Assert.False(BillingCalculations.RequiresFbrPosting(499m));
        Assert.True(BillingCalculations.RequiresFbrPosting(500m));
    }

    [Fact]
    public void Punjab_tax_applies_above_1500()
    {
        var lines = new[] { new BillingLineInput("Consultation", 1, 2000m, null, 1) };
        var (_, tax, grand) = BillingCalculations.Compute(lines, "Punjab");
        Assert.Equal(320m, tax);
        Assert.Equal(2320m, grand);
    }

    [Fact]
    public void FieldNormalizer_validates_cnic()
    {
        Assert.True(FieldNormalizer.IsValidCnic("3520212345678"));
        Assert.False(FieldNormalizer.IsValidCnic("123"));
    }
}