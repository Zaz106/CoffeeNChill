using CoffeeNChill.Gateway.Services.Auth;

namespace CoffeeNChill.Gateway.Tests;

public class PasswordHasherTests
{
    private readonly BCryptPasswordHasher _hasher = new();

    [Fact]
    public void Hash_IsNotThePlainPassword_AndIsBCrypt()
    {
        var hash = _hasher.Hash("Secret#1234");

        Assert.NotEqual("Secret#1234", hash);
        Assert.StartsWith("$2", hash);
    }

    [Fact]
    public void Hash_IsSalted_SamePasswordGivesDifferentHashes()
    {
        Assert.NotEqual(_hasher.Hash("Secret#1234"), _hasher.Hash("Secret#1234"));
    }

    [Fact]
    public void Verify_AcceptsCorrectPassword()
    {
        var hash = _hasher.Hash("Secret#1234");
        Assert.True(_hasher.Verify("Secret#1234", hash));
    }

    [Fact]
    public void Verify_RejectsWrongPassword()
    {
        var hash = _hasher.Hash("Secret#1234");
        Assert.False(_hasher.Verify("secret#1234", hash));
    }

    [Fact]
    public void Verify_RejectsMalformedHashWithoutThrowing()
    {
        Assert.False(_hasher.Verify("anything", "not-a-bcrypt-hash"));
    }
}
