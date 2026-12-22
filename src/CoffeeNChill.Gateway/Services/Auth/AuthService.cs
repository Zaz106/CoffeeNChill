using CoffeeNChill.Gateway.Constants;
using CoffeeNChill.Gateway.DTOs.Auth;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Services.Auth;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher hasher,
    IJwtTokenService tokens,
    ILogger<AuthService> logger) : IAuthService
{
    private const string BadCredentials = "Invalid email or password.";

    // Verified when the email is unknown so a failed login takes the same time either way.
    private readonly Lazy<string> _dummyHash = new(() => hasher.Hash("not-a-real-password-1"));

    public async Task<AuthOutcome<UserResponse>> RegisterAsync(RegisterRequest request, bool callerIsAdmin, CancellationToken ct)
    {
        var email = Normalize(request.Email);

        var role = AppRoles.Customer;
        if (!string.IsNullOrWhiteSpace(request.Role) && !AppRoles.TryNormalize(request.Role, out role))
            return AuthOutcome<UserResponse>.Fail(AuthStatus.Invalid, "Role must be Admin, Staff or Customer.");

        if (role != AppRoles.Customer && !callerIsAdmin)
            return AuthOutcome<UserResponse>.Fail(AuthStatus.Forbidden, "Only an Admin can create Staff or Admin accounts.");

        if (await users.FindByEmailAsync(email, ct) is not null)
            return AuthOutcome<UserResponse>.Fail(AuthStatus.Conflict, "An account with this email already exists.");

        var user = new UserEntity
        {
            PartitionKey = role,
            RowKey = email,
            PasswordHash = hasher.Hash(request.Password),
            FullName = request.FullName.Trim(),
            CreatedDate = DateTime.UtcNow
        };

        if (!await users.AddAsync(user, ct))
            return AuthOutcome<UserResponse>.Fail(AuthStatus.Conflict, "An account with this email already exists.");

        logger.LogInformation("Registered {Role} account {Email}.", role, email);
        return AuthOutcome<UserResponse>.Ok(new UserResponse
        {
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role,
            CreatedDate = user.CreatedDate
        });
    }

    public async Task<AuthOutcome<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(Normalize(request.Email), ct);
        var valid = hasher.Verify(request.Password, user?.PasswordHash ?? _dummyHash.Value);

        if (user is null || !valid)
        {
            logger.LogWarning("Failed login attempt for {Email}.", Normalize(request.Email));
            return AuthOutcome<AuthResponse>.Fail(AuthStatus.Unauthorized, BadCredentials);
        }

        var token = tokens.Create(user);
        return AuthOutcome<AuthResponse>.Ok(new AuthResponse
        {
            AccessToken = token.AccessToken,
            TokenType = "Bearer",
            ExpiresAtUtc = token.ExpiresAtUtc,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role
        });
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
