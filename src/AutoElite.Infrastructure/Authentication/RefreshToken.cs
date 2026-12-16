using AutoElite.Application.Users.Authentication;
using AutoElite.Application.Users.Sessions;

namespace AutoElite.Infrastructure.Authentication;

/// <summary>
/// A refresh token as stored: only the hash of the value the client holds, so that a copy of the database cannot be
/// used to sign in. A token renews the session once; the new token replaces it and carries the session on, with its
/// identifier, start and device, so that the usable token of a session describes the session.
/// </summary>
internal sealed class RefreshToken
{
    /// <summary>The length of the stored hash.</summary>
    public const int HashLength = SecretTokens.HashLength;

    /// <summary>The longest IP address: an IPv6 address with an IPv4 tail.</summary>
    public const int MaxAddressLength = 45;

    private RefreshToken()
    {
    }

    /// <summary>Gets the identifier of the token.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the user the token renews the session of.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets the session the token renews, the same for every token of it.</summary>
    public Guid SessionId { get; private set; }

    /// <summary>Gets the UTC time the user signed in and the session started.</summary>
    public DateTime SessionStartedAtUtc { get; private set; }

    /// <summary>Gets the name of the device of the session, if known.</summary>
    public string? DeviceName { get; private set; }

    /// <summary>Gets the IP address the token was issued to, if known.</summary>
    public string? Address { get; private set; }

    /// <summary>Gets the SHA-256 hash of the token's value.</summary>
    public string TokenHash { get; private set; } = null!;

    /// <summary>Gets the UTC time the token was issued.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Gets the UTC time after which the token is rejected.</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>Gets the UTC time the token renewed the session, if it did.</summary>
    public DateTime? UsedAtUtc { get; private set; }

    /// <summary>Gets the UTC time the token was revoked, if it was.</summary>
    public DateTime? RevokedAtUtc { get; private set; }

    /// <summary>Creates a token record.</summary>
    /// <param name="session">The session the token renews.</param>
    /// <param name="tokenHash">The hash of the value given to the client.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="lifetime">How long the token can be used.</param>
    public static RefreshToken Create(RefreshTokenSession session, string tokenHash, DateTime utcNow, TimeSpan lifetime) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = session.UserId,
        SessionId = session.SessionId,
        SessionStartedAtUtc = session.StartedAtUtc,
        DeviceName = session.DeviceName is { Length: > DeviceNames.MaxLength } name ? name[..DeviceNames.MaxLength] : session.DeviceName,
        Address = session.Address is { Length: > MaxAddressLength } ? null : session.Address,
        TokenHash = tokenHash,
        CreatedAtUtc = utcNow,
        ExpiresAtUtc = utcNow + lifetime
    };

    /// <summary>Gets the session the token renews.</summary>
    public RefreshTokenSession Session => new(UserId, SessionId, SessionStartedAtUtc, DeviceName, Address);

    /// <summary>Determines whether the token can still renew the session: not used, revoked or expired.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public bool IsUsable(DateTime utcNow) => UsedAtUtc is null && RevokedAtUtc is null && utcNow < ExpiresAtUtc;

    /// <summary>Records that the token renewed the session.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public void MarkUsed(DateTime utcNow) => UsedAtUtc = utcNow;

    /// <summary>Revokes the token unless it was revoked already.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public void Revoke(DateTime utcNow) => RevokedAtUtc ??= utcNow;
}
