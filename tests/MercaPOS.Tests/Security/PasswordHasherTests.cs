using MercaPOS.Infrastructure.Security;

namespace MercaPOS.Tests.Security;

public class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void HashPassword_GeneratesUniqueSaltedPbkdf2Hashes()
    {
        var hash1 = _hasher.HashPassword("Secret@123");
        var hash2 = _hasher.HashPassword("Secret@123");

        Assert.StartsWith("PBKDF2-SHA256$120000$", hash1);
        Assert.NotEqual(hash1, hash2);
        Assert.DoesNotContain("Secret@123", hash1);
    }

    [Fact]
    public void VerifyPassword_ValidatesCorrectPasswordAndRejectsInvalidOnes()
    {
        var hash = _hasher.HashPassword("MonCommerce2026!");

        Assert.True(_hasher.VerifyPassword("MonCommerce2026!", hash));
        Assert.False(_hasher.VerifyPassword("MauvaisMotDePasse", hash));
        Assert.False(_hasher.VerifyPassword(string.Empty, hash));
        Assert.False(_hasher.VerifyPassword("MonCommerce2026!", "invalid-hash-format"));
    }
}
