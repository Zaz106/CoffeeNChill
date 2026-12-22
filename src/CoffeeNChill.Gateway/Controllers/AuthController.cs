using System.Security.Claims;
using CoffeeNChill.Gateway.Constants;
using CoffeeNChill.Gateway.DTOs.Auth;
using CoffeeNChill.Gateway.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoffeeNChill.Gateway.Controllers;

/// <summary>Identity claims read from the caller's bearer token.</summary>
/// <param name="Name">Full name claim.</param>
/// <param name="Email">Email claim.</param>
/// <param name="Role">Role claim: Admin, Staff or Customer.</param>
public sealed record CurrentUserResponse(string? Name, string? Email, string? Role);

/// <summary>Account registration and login (JWT).</summary>
[ApiController]
[Route("api/auth")]
[Authorize]
[EnableRateLimiting("auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    /// <summary>Creates an account.</summary>
    /// <remarks>
    /// Public sign-up always creates a <c>Customer</c>. Creating <c>Staff</c> or <c>Admin</c>
    /// accounts requires an Admin bearer token. Passwords are stored as BCrypt hashes.
    /// </remarks>
    /// <param name="request">Email, password, full name and optional role.</param>
    /// <response code="201">Account created.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="403">A non-Admin asked for the Staff or Admin role.</response>
    /// <response code="409">The email is already registered.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var outcome = await auth.RegisterAsync(request, User.IsInRole(AppRoles.Admin), ct);
        return outcome.Succeeded
            ? StatusCode(StatusCodes.Status201Created, outcome.Value)
            : Fail(outcome.Status, outcome.Error);
    }

    /// <summary>Logs in and returns a signed JWT bearer token.</summary>
    /// <remarks>
    /// Send the token as <c>Authorization: Bearer {accessToken}</c>. The token contains the
    /// name, email and role claims and expires after the configured lifetime.
    /// </remarks>
    /// <param name="request">Email and password.</param>
    /// <response code="200">Login succeeded.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="401">Wrong email or password.</response>
    /// <response code="429">Too many requests.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var outcome = await auth.LoginAsync(request, ct);
        return outcome.Succeeded ? Ok(outcome.Value) : Fail(outcome.Status, outcome.Error);
    }

    /// <summary>Returns the identity claims of the current token.</summary>
    /// <remarks>Requires any valid bearer token.</remarks>
    /// <response code="200">Name, email and role from the token.</response>
    /// <response code="401">Missing or invalid token.</response>
    [HttpGet("me")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public ActionResult<CurrentUserResponse> Me() => Ok(new CurrentUserResponse(
        User.FindFirstValue(ClaimTypes.Name),
        User.FindFirstValue(ClaimTypes.Email),
        User.FindFirstValue(ClaimTypes.Role)));

    private ObjectResult Fail(AuthStatus status, string? error)
    {
        var (code, title) = status switch
        {
            AuthStatus.Invalid => (StatusCodes.Status400BadRequest, "Bad request"),
            AuthStatus.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            AuthStatus.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            _ => (StatusCodes.Status409Conflict, "Conflict")
        };
        return Problem(title: title, detail: error, statusCode: code);
    }
}
