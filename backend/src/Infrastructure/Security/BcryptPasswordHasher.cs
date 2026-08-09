using Application.Abstractions;

namespace Infrastructure.Security;

/// <summary>
/// BCrypt-based password hashing.
///
/// BCrypt is deliberately slow, which is the point: it makes brute-forcing a stolen
/// hash expensive. It also salts each hash automatically, so two users with the same
/// password still get different stored values.
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    /// <summary>
    /// Hashes a password. workFactor 11 means 2^11 rounds — the cost knob that trades
    /// login latency against resistance to cracking.
    /// </summary>
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);

    /// <summary>
    /// Re-hashes the attempt using the salt embedded in the stored hash and compares.
    /// The stored hash is never decrypted — that is not possible, and not needed.
    /// </summary>
    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}
