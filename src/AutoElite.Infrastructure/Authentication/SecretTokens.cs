using System.Security.Cryptography;
using System.Text;

namespace AutoElite.Infrastructure.Authentication;

/// <summary>
/// Makes the random tokens given to clients (refresh tokens, sign-in challenges, trusted devices) and the hashes they
/// are stored and found by: a copy of the database holds no token a client could present.
/// </summary>
internal static class SecretTokens
{
    /// <summary>The length of a stored hash: SHA-256 in hexadecimal.</summary>
    public const int HashLength = 64;

    private const int TokenBytes = 32;

    /// <summary>Makes a new token of 256 random bits, in Base64url.</summary>
    public static string New() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(TokenBytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Hashes a token for storage and lookup.</summary>
    /// <param name="token">The token as the client presents it.</param>
    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
