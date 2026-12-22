using CoffeeNChill.Gateway.Configuration;
using CoffeeNChill.Gateway.Constants;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Models;
using Microsoft.Extensions.Options;

namespace CoffeeNChill.Gateway.Services.Auth;

/// <summary>
/// Creates the configured Admin user in the background. Retries while Azurite is still starting
/// and never stops the application if seeding fails. The password is never logged.
/// </summary>
public sealed class AdminSeeder(
    IUserRepository users,
    IPasswordHasher hasher,
    IOptions<SeedAdminOptions> options,
    ILogger<AdminSeeder> logger) : BackgroundService
{
    private const int MaxAttempts = 10;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seed = options.Value;
        if (string.IsNullOrWhiteSpace(seed.Email) || string.IsNullOrWhiteSpace(seed.Password))
        {
            logger.LogInformation("No SeedAdmin credentials configured; skipping admin seeding.");
            return;
        }

        var email = seed.Email.Trim().ToLowerInvariant();

        for (var attempt = 1; attempt <= MaxAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                await users.EnsureReadyAsync(stoppingToken);
                if (await users.FindByEmailAsync(email, stoppingToken) is not null)
                {
                    logger.LogInformation("Admin account {Email} already exists.", email);
                    return;
                }

                var admin = new UserEntity
                {
                    PartitionKey = AppRoles.Admin,
                    RowKey = email,
                    PasswordHash = hasher.Hash(seed.Password),
                    FullName = string.IsNullOrWhiteSpace(seed.FullName) ? "CoffeeNChill Manager" : seed.FullName.Trim(),
                    CreatedDate = DateTime.UtcNow
                };
                await users.AddAsync(admin, stoppingToken);
                logger.LogInformation("Seeded admin account {Email}.", email);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning("Admin seeding attempt {Attempt}/{Max} failed: {Message}", attempt, MaxAttempts, ex.Message);
                try { await Task.Delay(RetryDelay, stoppingToken); }
                catch (OperationCanceledException) { return; }
            }
        }

        logger.LogError("Admin account could not be seeded after {Max} attempts. Storage may be unavailable.", MaxAttempts);
    }
}
