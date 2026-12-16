using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AutoElite.Client.Authentication;

/// <summary>
/// Keeps the tokens of a trusted device in the secret storage of the device, one entry per account. The entry is named
/// after a hash of the email address, so that the list of entries does not tell who signed in here.
/// </summary>
/// <param name="secrets">The secret storage of the device.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class SecretTrustedDeviceStore(ISecretStore secrets, TimeProvider timeProvider) : ITrustedDeviceStore
{
    /// <summary>The start of the names of the entries.</summary>
    public const string KeyPrefix = "autoelite.device.";

    /// <inheritdoc />
    public async ValueTask<string?> GetAsync(string email, CancellationToken cancellationToken)
    {
        var key = KeyOf(email);
        if (await secrets.GetAsync(key) is not { } json)
            return null;

        try
        {
            var kept = JsonSerializer.Deserialize(json, ClientJsonContext.Default.TrustedDeviceToken);
            if (kept is not null && kept.ExpiresAt > timeProvider.GetUtcNow())
                return kept.Token;
        }
        catch (JsonException)
        {
            // An entry that cannot be read is dropped like an expired one.
        }

        secrets.Remove(key);

        return null;
    }

    /// <inheritdoc />
    public async ValueTask SaveAsync(string email, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken) =>
        await secrets.SetAsync(
            KeyOf(email), JsonSerializer.Serialize(new TrustedDeviceToken(token, expiresAt), ClientJsonContext.Default.TrustedDeviceToken));

    private static string KeyOf(string email) =>
        KeyPrefix + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToUpperInvariant())));
}

/// <summary>A token of a trusted device and when it expires.</summary>
/// <param name="Token">The token.</param>
/// <param name="ExpiresAt">When the token expires.</param>
public sealed record TrustedDeviceToken(string Token, DateTimeOffset ExpiresAt);
