using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Models;

namespace CoffeeNChill.Gateway.Services.Auth;

/// <summary>Azure Table implementation of <see cref="IUserRepository"/>.</summary>
public sealed class UserRepository : IUserRepository
{
    public const string TableName = "Users";

    private readonly Lazy<TableClient> _table;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _ready;

    public UserRepository(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Storage")
            ?? throw new InvalidOperationException("ConnectionStrings:Storage is not configured.");
        // The client is created on first use so start-up never touches the network.
        _table = new Lazy<TableClient>(() => new TableServiceClient(connectionString).GetTableClient(TableName));
    }

    public async Task EnsureReadyAsync(CancellationToken ct)
    {
        if (_ready) return;
        await _gate.WaitAsync(ct);
        try
        {
            if (_ready) return;
            await _table.Value.CreateIfNotExistsAsync(ct);
            _ready = true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<UserEntity?> FindByEmailAsync(string email, CancellationToken ct)
    {
        await EnsureReadyAsync(ct);
        var key = Normalize(email);
        // The role is unknown at login, so search every partition by RowKey.
        await foreach (var user in _table.Value.QueryAsync<UserEntity>(u => u.RowKey == key, maxPerPage: 1, cancellationToken: ct))
            return user;
        return null;
    }

    public async Task<bool> AddAsync(UserEntity user, CancellationToken ct)
    {
        await EnsureReadyAsync(ct);
        user.RowKey = Normalize(user.RowKey);
        try
        {
            await _table.Value.AddEntityAsync(user, ct);
            return true;
        }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            return false;
        }
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
