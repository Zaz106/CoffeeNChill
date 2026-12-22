using CoffeeNChill.Gateway.DTOs.Auth;

namespace CoffeeNChill.Gateway.Interfaces;

public enum AuthStatus
{
    Success,
    Invalid,
    Unauthorized,
    Forbidden,
    Conflict
}

/// <summary>Result of an authentication operation, mapped to an HTTP status by the controller.</summary>
public sealed record AuthOutcome<T>(AuthStatus Status, T? Value = default, string? Error = null)
{
    public bool Succeeded => Status == AuthStatus.Success;

    public static AuthOutcome<T> Ok(T value) => new(AuthStatus.Success, value);

    public static AuthOutcome<T> Fail(AuthStatus status, string error) => new(status, default, error);
}

/// <summary>Registration and login rules.</summary>
public interface IAuthService
{
    /// <param name="request">The new account.</param>
    /// <param name="callerIsAdmin">True when the request carries a valid Admin token.</param>
    Task<AuthOutcome<UserResponse>> RegisterAsync(RegisterRequest request, bool callerIsAdmin, CancellationToken ct);

    Task<AuthOutcome<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct);
}
