namespace Application.Abstractions;

/// <summary>
/// One-way password hashing. Abstracted so services never touch a crypto library
/// directly and tests can swap in a trivial fake instead of paying BCrypt's
/// (deliberately slow) cost on every test run.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>Turns a plaintext password into a storable hash. Never reversible.</summary>
    string Hash(string password);

    /// <summary>
    /// Checks a login attempt against a stored hash. Returns false rather than
    /// throwing, so callers can treat "wrong password" as an ordinary outcome.
    /// </summary>
    bool Verify(string password, string hash);
}
