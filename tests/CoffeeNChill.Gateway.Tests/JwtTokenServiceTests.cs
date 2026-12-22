using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CoffeeNChill.Gateway.Configuration;
using CoffeeNChill.Gateway.Models;
using CoffeeNChill.Gateway.Services.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CoffeeNChill.Gateway.Tests;

public class JwtTokenServiceTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        ExpiryMinutes = 30,
        Key = "unit-test-signing-key-that-is-long-enough-0123456789"
    };

    private static readonly UserEntity Staff = new()
    {
        PartitionKey = "Staff",
        RowKey = "barista@coffeenchill.ac.za",
        FullName = "Thandi Barista",
        PasswordHash = "x"
    };

    private static JwtSecurityToken Read(string token) => new JwtSecurityTokenHandler().ReadJwtToken(token);

    [Fact]
    public void Token_ContainsNameEmailAndRoleClaims()
    {
        var issued = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(Options)).Create(Staff);
        var claims = Read(issued.AccessToken).Claims.ToList();

        Assert.Contains(claims, c => c.Type == ClaimTypes.Name && c.Value == "Thandi Barista");
        Assert.Contains(claims, c => c.Type == ClaimTypes.Email && c.Value == "barista@coffeenchill.ac.za");
        Assert.Contains(claims, c => c.Type == ClaimTypes.Role && c.Value == "Staff");
    }

    [Fact]
    public void Token_ExpiresAfterConfiguredLifetime()
    {
        var issued = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(Options)).Create(Staff);

        var remaining = issued.ExpiresAtUtc - DateTimeOffset.UtcNow;
        Assert.InRange(remaining.TotalMinutes, 29, 30.1);
        Assert.Equal(issued.ExpiresAtUtc.UtcDateTime, Read(issued.AccessToken).ValidTo, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Token_SignatureValidatesWithTheConfiguredKey()
    {
        var issued = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(Options)).Create(Staff);

        var principal = new JwtSecurityTokenHandler().ValidateToken(issued.AccessToken, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Options.Key)),
            RoleClaimType = ClaimTypes.Role
        }, out _);

        Assert.True(principal.IsInRole("Staff"));
    }

    [Fact]
    public void Token_IsRejectedWhenSignedWithAnotherKey()
    {
        var issued = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(Options)).Create(Staff);

        Assert.ThrowsAny<SecurityTokenException>(() => new JwtSecurityTokenHandler().ValidateToken(issued.AccessToken,
            new TokenValidationParameters
            {
                ValidIssuer = Options.Issuer,
                ValidAudience = Options.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-completely-different-signing-key-0123456789"))
            }, out _));
    }

    [Theory]
    [InlineData("short", true)]
    [InlineData("unit-test-signing-key-that-is-long-enough-0123456789", false)]
    public void Options_RejectShortKeys(string key, bool expectInvalid)
    {
        var options = new JwtOptions { Issuer = "i", Audience = "a", ExpiryMinutes = 10, Key = key };
        Assert.Equal(expectInvalid, !options.IsValid(out _));
    }
}
