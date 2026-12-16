using AutoElite.Application.Users.Sessions;

namespace AutoElite.Infrastructure.Authentication;

/// <summary>
/// A device the user marked as their own when entering the code: until it expires, signing in on it asks for the
/// password only. The device holds the token whose hash is stored here.
/// </summary>
internal sealed class TrustedDevice
{
    private TrustedDevice()
    {
    }

    /// <summary>Gets the identifier of the record.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the user the device belongs to.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets the hash of the token the device holds (<see cref="SecretTokens"/>).</summary>
    public string TokenHash { get; private set; } = null!;

    /// <summary>Gets the name of the device, if known.</summary>
    public string? DeviceName { get; private set; }

    /// <summary>Gets the UTC time the device was marked.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Gets the UTC time after which the device is asked for the code again.</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>Gets the UTC time the device was forgotten, if it was.</summary>
    public DateTime? RevokedAtUtc { get; private set; }

    /// <summary>Creates the record of a device.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="tokenHash">The hash of the token given to the device.</param>
    /// <param name="deviceName">The name of the device, if known.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="lifetime">How long the device is spared the code.</param>
    public static TrustedDevice Create(Guid userId, string tokenHash, string? deviceName, DateTime utcNow, TimeSpan lifetime)
    {
        return new TrustedDevice
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TokenHash = tokenHash,
            DeviceName = deviceName is { Length: > DeviceNames.MaxLength } ? deviceName[..DeviceNames.MaxLength] : deviceName,
            CreatedAtUtc = utcNow,
            ExpiresAtUtc = utcNow + lifetime
        };
    }

    /// <summary>Determines whether the device is still spared the code.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public bool IsTrusted(DateTime utcNow) => RevokedAtUtc is null && utcNow < ExpiresAtUtc;

    /// <summary>Forgets the device unless it was forgotten already.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public void Revoke(DateTime utcNow) => RevokedAtUtc ??= utcNow;
}
