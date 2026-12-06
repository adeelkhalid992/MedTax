using MedTax.Infrastructure.Security;

namespace MedTax.UnitTests;

public sealed class PasswordHasherTests
{
    [Fact]
    public void Hash_and_verify_roundtrip()
    {
        var hash = PasswordHasher.Hash("MedTax!Admin");
        Assert.True(PasswordHasher.Verify("MedTax!Admin", hash));
        Assert.False(PasswordHasher.Verify("wrong", hash));
    }
}