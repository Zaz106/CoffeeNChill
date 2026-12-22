using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Interfaces;

/// <summary>A signed bearer token and when it stops being valid.</summary>
public sealed record IssuedToken(string AccessToken, DateTimeOffset ExpiresAtUtc);

/// <summary>Creates signed JWT bearer tokens.</summary>
public interface IJwtTokenService
{
    IssuedToken Create(UserEntity user);
}
