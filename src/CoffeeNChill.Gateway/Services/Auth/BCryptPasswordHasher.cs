using BCrypt.Net;
using CoffeeNChill.Gateway.Interfaces;

namespace CoffeeNChill.Gateway.Services.Auth;

/// <summary>
/// Salted BCrypt (work factor 12). The "enhanced" variant pre-hashes the password with SHA-384
/// so long passphrases are not silently truncated at BCrypt's 72-byte limit.
/// </summary>
public sealed class BCryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string password) => BCrypt.Net.BCrypt.EnhancedHashPassword(password, WorkFactor);

    public bool Verify(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.EnhancedVerify(password, hash);
        }
        catch (SaltParseException)
        {
            return false;
        }
    }
}
