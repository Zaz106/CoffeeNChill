using System.Collections.Concurrent;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Tests.Fakes;

/// <summary>Dictionary-backed repository so tests need no Azure Table storage.</summary>
public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<string, UserEntity> _users = new();

    public IReadOnlyCollection<UserEntity> All => _users.Values.ToList();

    public Task EnsureReadyAsync(CancellationToken ct) => Task.CompletedTask;

    public Task<UserEntity?> FindByEmailAsync(string email, CancellationToken ct) =>
        Task.FromResult(_users.Values.FirstOrDefault(u => u.RowKey == email.Trim().ToLowerInvariant()));

    public Task<bool> AddAsync(UserEntity user, CancellationToken ct) =>
        Task.FromResult(_users.TryAdd($"{user.PartitionKey}|{user.RowKey}", user));
}
