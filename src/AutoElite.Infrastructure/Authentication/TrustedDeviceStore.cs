using AutoElite.Application.Users.Authentication;
using AutoElite.Infrastructure.Persistence;

namespace AutoElite.Infrastructure.Authentication;

/// <summary>Keeps the devices users marked as their own; the changes are saved by the unit of work.</summary>
internal sealed class TrustedDeviceStore(AutoEliteDbContext dbContext) : ITrustedDevices
{
    private DbSet<TrustedDevice> Devices => dbContext.Set<TrustedDevice>();

    /// <inheritdoc />
    public Task<IssuedToken> TrustAsync(
        Guid userId, string? deviceName, DateTime utcNow, TimeSpan lifetime, CancellationToken cancellationToken = default)
    {
        var value = SecretTokens.New();
        var device = TrustedDevice.Create(userId, SecretTokens.Hash(value), deviceName, utcNow, lifetime);
        Devices.Add(device);

        return Task.FromResult(new IssuedToken(value, device.ExpiresAtUtc));
    }

    /// <inheritdoc />
    public async Task<bool> IsTrustedAsync(Guid userId, string? token, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
            return false;

        var hash = SecretTokens.Hash(token);
        var device = await Devices.AsNoTracking()
            .FirstOrDefaultAsync(stored => stored.TokenHash == hash && stored.UserId == userId, cancellationToken);

        return device?.IsTrusted(utcNow) == true;
    }

    /// <inheritdoc />
    public async Task ForgetAllAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var devices = await Devices
            .Where(stored => stored.UserId == userId && stored.RevokedAtUtc == null && stored.ExpiresAtUtc > utcNow)
            .ToListAsync(cancellationToken);

        foreach (var device in devices)
            device.Revoke(utcNow);
    }
}
