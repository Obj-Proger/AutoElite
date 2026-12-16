using System.Collections.Concurrent;

namespace AutoElite.Client.Authentication;

/// <summary>Keeps the tokens of a trusted device in memory, for applications that cannot keep them, and for tests.</summary>
/// <param name="timeProvider">The clock.</param>
public sealed class InMemoryTrustedDeviceStore(TimeProvider timeProvider) : ITrustedDeviceStore
{
    private readonly ConcurrentDictionary<string, TrustedDeviceToken> _tokens = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public ValueTask<string?> GetAsync(string email, CancellationToken cancellationToken) =>
        ValueTask.FromResult(
            _tokens.TryGetValue(email.Trim(), out var kept) && kept.ExpiresAt > timeProvider.GetUtcNow() ? kept.Token : null);

    /// <inheritdoc />
    public ValueTask SaveAsync(string email, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken)
    {
        _tokens[email.Trim()] = new TrustedDeviceToken(token, expiresAt);

        return ValueTask.CompletedTask;
    }
}
