using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;

namespace AutoElite.Testing;

/// <summary>
/// Computes the code an authenticator app shows for a key (RFC 6238 with SHA-1, six digits and 30 seconds), so that
/// the tests can sign in with a code as a person with the app would.
/// </summary>
[SuppressMessage("Security", "CA5350", Justification = "Authenticator apps compute the codes with HMAC-SHA1, as RFC 6238 defines.")]
internal static class TestTotp
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>Computes the code of the key for the current time.</summary>
    /// <param name="key">The key in Base32, as the setup shows it.</param>
    public static string Code(string key) => Code(key, DateTimeOffset.UtcNow);

    /// <summary>Computes the code of the key for a time.</summary>
    /// <param name="key">The key in Base32, as the setup shows it.</param>
    /// <param name="time">The time the code is for.</param>
    public static string Code(string key, DateTimeOffset time)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, time.ToUnixTimeSeconds() / 30);
        var hash = HMACSHA1.HashData(Base32Decode(key), counter);
        var offset = hash[^1] & 0x0F;
        var number = (BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset)) & 0x7FFFFFFF) % 1_000_000;

        return number.ToString("D6", CultureInfo.InvariantCulture);
    }

    private static byte[] Base32Decode(string key)
    {
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (var symbol in key.ToUpperInvariant().Where(symbol => symbol is not ' ' and not '='))
        {
            var value = Base32Alphabet.IndexOf(symbol, StringComparison.Ordinal);
            if (value < 0)
                throw new FormatException($"'{symbol}' is not a Base32 symbol.");

            buffer = (buffer << 5) | value;
            bits += 5;
            if (bits < 8)
                continue;

            bits -= 8;
            bytes.Add((byte)(buffer >> bits));
            buffer &= (1 << bits) - 1;
        }

        return [.. bytes];
    }
}
