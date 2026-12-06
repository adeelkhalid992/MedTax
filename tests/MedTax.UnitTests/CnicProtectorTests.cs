using MedTax.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace MedTax.UnitTests;

public sealed class CnicProtectorTests
{
    /// <summary>32-byte dev key (unchanged across MedTax rename for at-rest test stability).</summary>
    private const string DevKeyBase64 = "SG9zcGl0YWxGYnIuQ25pY0tleS5EZXZPbmx5ITMyYnk=";

    private static AesGcmSecretProtector CreateProtector() =>
        new(Options.Create(new CnicProtectionOptions { KeyBase64 = DevKeyBase64 }));

    [Fact]
    public void Roundtrip_encrypts_and_decrypts_cnic()
    {
        var protector = CreateProtector();
        var cipher = protector.Protect("3520212345678");
        Assert.NotNull(cipher);
        Assert.NotEqual(13, cipher!.Length);
        Assert.Equal("3520212345678", protector.Unprotect(cipher));
    }

    [Fact]
    public void Null_cnic_roundtrips_as_null()
    {
        var protector = CreateProtector();
        Assert.Null(protector.Protect(null));
        Assert.Null(protector.Unprotect(null));
    }

    [Fact]
    public void Different_nonces_produce_different_ciphertext()
    {
        var protector = CreateProtector();
        var a = protector.Protect("3520212345678");
        var b = protector.Protect("3520212345678");
        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.False(a!.AsSpan().SequenceEqual(b!));
    }
}