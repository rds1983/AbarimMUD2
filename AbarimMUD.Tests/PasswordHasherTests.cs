using AbarimMUD.Data;
using AbarimMUD.Model;

namespace AbarimMUD.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_ProducesVerifiableHash()
    {
        var hash = PasswordHasher.Hash("correct horse");

        Assert.True(PasswordHasher.IsValid(hash));
        Assert.True(PasswordHasher.Verify("correct horse", hash));
    }

    [Fact]
    public void Verify_RejectsWrongPassword()
    {
        var hash = PasswordHasher.Hash("secret");

        Assert.False(PasswordHasher.Verify("wrong", hash));
    }

    [Fact]
    public void Hash_IsSalted()
    {
        Assert.NotEqual(PasswordHasher.Hash("same"), PasswordHasher.Hash("same"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plaintext")]
    [InlineData("pbkdf2-sha256$0$AAAA$AAAA")]
    [InlineData("pbkdf2-sha256$100000$not-base64$also-not")]
    public void IsValid_RejectsMalformedHashes(string hash)
    {
        Assert.False(PasswordHasher.IsValid(hash));
    }

    [Fact]
    public void Verify_RejectsMalformedHash()
    {
        Assert.False(PasswordHasher.Verify("anything", "garbage"));
    }
}
