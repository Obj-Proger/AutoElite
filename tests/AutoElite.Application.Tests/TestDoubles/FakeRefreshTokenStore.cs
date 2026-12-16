using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeRefreshTokenStore : IRefreshTokenStore
{
    private readonly Dictionary<string, StoredToken> _tokens = [];

    public IReadOnlyDictionary<string, StoredToken> Tokens => _tokens;

    public Task<IssuedToken> IssueAsync(
        RefreshTokenSession session, DateTime utcNow, TimeSpan lifetime, CancellationToken cancellationToken = default)
    {
        var token = new IssuedToken($"refresh-{_tokens.Count + 1}", utcNow + lifetime);
        _tokens.Add(token.Value, new StoredToken(session, token.ExpiresAtUtc, utcNow));

        return Task.FromResult(token);
    }

    public Task<RefreshTokenSession?> RedeemAsync(string token, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (!_tokens.TryGetValue(token, out var stored) || stored.IsRevoked || stored.ExpiresAtUtc <= utcNow)
            return Task.FromResult<RefreshTokenSession?>(null);

        if (stored.IsUsed)
        {
            foreach (var other in _tokens.Values.Where(other => other.UserId == stored.UserId))
                other.IsRevoked = true;

            return Task.FromResult<RefreshTokenSession?>(null);
        }

        stored.IsUsed = true;

        return Task.FromResult<RefreshTokenSession?>(stored.Session);
    }

    public Task RevokeAsync(string token, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (_tokens.TryGetValue(token, out var stored))
            stored.IsRevoked = true;

        return Task.CompletedTask;
    }

    public Task RevokeAllAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        foreach (var stored in _tokens.Values.Where(stored => stored.UserId == userId))
            stored.IsRevoked = true;

        return Task.CompletedTask;
    }

    public Task<bool> RevokeSessionAsync(Guid userId, Guid sessionId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var ended = false;
        foreach (var stored in Active(userId, utcNow).Where(stored => stored.Session.SessionId == sessionId))
        {
            stored.IsRevoked = true;
            ended = true;
        }

        return Task.FromResult(ended);
    }

    public Task RevokeOtherSessionsAsync(
        Guid userId, Guid keptSessionId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        foreach (var stored in _tokens.Values.Where(stored => stored.UserId == userId && stored.Session.SessionId != keptSessionId))
            stored.IsRevoked = true;

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ActiveSession>> GetActiveSessionsAsync(
        Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ActiveSession> sessions =
        [
            .. Active(userId, utcNow)
                .OrderByDescending(stored => stored.IssuedAtUtc)
                .Select(stored => new ActiveSession(
                    stored.Session.SessionId,
                    stored.Session.DeviceName,
                    stored.Session.Address,
                    stored.Session.StartedAtUtc,
                    stored.IssuedAtUtc))
        ];

        return Task.FromResult(sessions);
    }

    private IEnumerable<StoredToken> Active(Guid userId, DateTime utcNow) =>
        _tokens.Values.Where(stored => stored.UserId == userId && !stored.IsRevoked && !stored.IsUsed && stored.ExpiresAtUtc > utcNow);

    internal sealed class StoredToken(RefreshTokenSession session, DateTime expiresAtUtc, DateTime issuedAtUtc)
    {
        public RefreshTokenSession Session { get; } = session;

        public Guid UserId => Session.UserId;

        public DateTime ExpiresAtUtc { get; } = expiresAtUtc;

        public DateTime IssuedAtUtc { get; } = issuedAtUtc;

        public bool IsUsed { get; set; }

        public bool IsRevoked { get; set; }
    }
}
