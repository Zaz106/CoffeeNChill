using CoffeeNChill.Gateway.Configuration;
using CoffeeNChill.Gateway.DTOs.Auth;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Services.Auth;
using CoffeeNChill.Gateway.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace CoffeeNChill.Gateway.Tests;

public class AuthServiceTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        var jwt = new JwtOptions
        {
            Issuer = "i",
            Audience = "a",
            ExpiryMinutes = 60,
            Key = "unit-test-signing-key-that-is-long-enough-0123456789"
        };
        _auth = new AuthService(
            _users,
            new BCryptPasswordHasher(),
            new JwtTokenService(MsOptions.Create(jwt)),
            NullLogger<AuthService>.Instance);
    }

    private static RegisterRequest Request(string email = "student@campus.ac.za", string? role = null) => new()
    {
        Email = email,
        Password = "Password1",
        FullName = "Sam Student",
        Role = role
    };

    [Fact]
    public async Task Register_DefaultsToCustomer_AndStoresAHashNotThePassword()
    {
        var outcome = await _auth.RegisterAsync(Request(), callerIsAdmin: false, default);

        Assert.True(outcome.Succeeded);
        Assert.Equal("Customer", outcome.Value!.Role);
        var stored = Assert.Single(_users.All);
        Assert.Equal("Customer", stored.PartitionKey);
        Assert.Equal("student@campus.ac.za", stored.RowKey);
        Assert.NotEqual("Password1", stored.PasswordHash);
        Assert.StartsWith("$2", stored.PasswordHash);
    }

    [Fact]
    public async Task Register_NormalisesEmailToLowerCase()
    {
        await _auth.RegisterAsync(Request("Student@Campus.AC.za"), false, default);

        Assert.Equal("student@campus.ac.za", Assert.Single(_users.All).RowKey);
    }

    [Fact]
    public async Task Register_DuplicateEmail_IsConflict()
    {
        await _auth.RegisterAsync(Request(), false, default);
        var second = await _auth.RegisterAsync(Request(), false, default);

        Assert.Equal(AuthStatus.Conflict, second.Status);
    }

    [Fact]
    public async Task Register_DuplicateEmailInAnotherRole_IsConflict()
    {
        await _auth.RegisterAsync(Request("a@b.co", "Staff"), callerIsAdmin: true, default);
        var second = await _auth.RegisterAsync(Request("a@b.co"), false, default);

        Assert.Equal(AuthStatus.Conflict, second.Status);
    }

    [Theory]
    [InlineData("Staff")]
    [InlineData("Admin")]
    public async Task Register_PrivilegedRoleWithoutAdmin_IsForbidden(string role)
    {
        var outcome = await _auth.RegisterAsync(Request(role: role), callerIsAdmin: false, default);

        Assert.Equal(AuthStatus.Forbidden, outcome.Status);
        Assert.Empty(_users.All);
    }

    [Fact]
    public async Task Register_StaffByAdmin_Succeeds()
    {
        var outcome = await _auth.RegisterAsync(Request("staff@campus.ac.za", "staff"), callerIsAdmin: true, default);

        Assert.True(outcome.Succeeded);
        Assert.Equal("Staff", outcome.Value!.Role);
    }

    [Fact]
    public async Task Register_UnknownRole_IsInvalid()
    {
        var outcome = await _auth.RegisterAsync(Request(role: "Janitor"), callerIsAdmin: true, default);

        Assert.Equal(AuthStatus.Invalid, outcome.Status);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsBearerTokenAndRole()
    {
        await _auth.RegisterAsync(Request(), false, default);

        var outcome = await _auth.LoginAsync(new LoginRequest { Email = "STUDENT@campus.ac.za", Password = "Password1" }, default);

        Assert.True(outcome.Succeeded);
        Assert.Equal("Bearer", outcome.Value!.TokenType);
        Assert.Equal("Customer", outcome.Value.Role);
        Assert.False(string.IsNullOrWhiteSpace(outcome.Value.AccessToken));
    }

    [Fact]
    public async Task Login_WithWrongPassword_IsUnauthorized()
    {
        await _auth.RegisterAsync(Request(), false, default);

        var outcome = await _auth.LoginAsync(new LoginRequest { Email = "student@campus.ac.za", Password = "WrongPass1" }, default);

        Assert.Equal(AuthStatus.Unauthorized, outcome.Status);
    }

    [Fact]
    public async Task Login_UnknownEmail_GivesSameErrorAsWrongPassword()
    {
        await _auth.RegisterAsync(Request(), false, default);

        var unknown = await _auth.LoginAsync(new LoginRequest { Email = "nobody@campus.ac.za", Password = "Password1" }, default);
        var wrong = await _auth.LoginAsync(new LoginRequest { Email = "student@campus.ac.za", Password = "WrongPass1" }, default);

        Assert.Equal(AuthStatus.Unauthorized, unknown.Status);
        Assert.Equal(wrong.Error, unknown.Error);
    }
}
