using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeTrustedDevices : ITrustedDevices
{
    private readonly Dictionary<string, (Guid UserId, DateTime ExpiresAtUtc, bool Forgotten)> _devices = [];

    public IReadOnlyDictionary<string, (Guid UserId, DateTime ExpiresAtUtc, bool Forgotten)> Devices => _devices;

    public Task<IssuedToken> TrustAsync(
        Guid userId, string? deviceName, DateTime utcNow, TimeSpan lifetime, CancellationToken cancellationToken = default)
    {
        var token = new IssuedToken($"device-{_devices.Count + 1}", utcNow + lifetime);
        _devices.Add(token.Value, (userId, token.ExpiresAtUtc, false));

        return Task.FromResult(token);
    }

    public Task<bool> IsTrustedAsync(Guid userId, string? token, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Task.FromResult(token is not null
            && _devices.TryGetValue(token, out var device)
            && device.UserId == userId
            && !device.Forgotten
            && device.ExpiresAtUtc > utcNow);

    public Task ForgetAllAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        foreach (var key in _devices.Where(pair => pair.Value.UserId == userId).Select(pair => pair.Key).ToList())
            _devices[key] = _devices[key] with { Forgotten = true };

        return Task.CompletedTask;
    }
}
