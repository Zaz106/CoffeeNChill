namespace CoffeeNChill.Gateway.Interfaces;

/// <summary>One-way password hashing.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string hash);
}
