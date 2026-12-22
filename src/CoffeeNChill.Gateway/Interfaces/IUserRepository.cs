using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Interfaces;

/// <summary>Persistence for user profiles in the <c>Users</c> Azure Table.</summary>
public interface IUserRepository
{
    /// <summary>Finds a user by email across all role partitions.</summary>
    Task<UserEntity?> FindByEmailAsync(string email, CancellationToken ct);

    /// <summary>Adds a user. Returns false if that role/email row already exists.</summary>
    Task<bool> AddAsync(UserEntity user, CancellationToken ct);

    /// <summary>Creates the table if needed. Throws if table storage is unreachable.</summary>
    Task EnsureReadyAsync(CancellationToken ct);
}
