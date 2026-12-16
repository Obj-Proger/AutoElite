using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeSignInChallenges : ISignInChallenges
{
    private readonly Dictionary<string, (Guid UserId, DateTime ExpiresAtUtc, bool Closed)> _challenges = [];

    public IReadOnlyDictionary<string, (Guid UserId, DateTime ExpiresAtUtc, bool Closed)> Challenges => _challenges;

    public Task<IssuedToken> CreateAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var token = new IssuedToken($"challenge-{_challenges.Count + 1}", utcNow + ISignInChallenges.Lifetime);
        _challenges.Add(token.Value, (userId, token.ExpiresAtUtc, false));

        return Task.FromResult(token);
    }

    public Task<Guid?> FindUserAsync(string challenge, DateTime utcNow, CancellationToken cancellationToken = default) =>
        Task.FromResult(_challenges.TryGetValue(challenge, out var open) && !open.Closed && open.ExpiresAtUtc > utcNow
            ? open.UserId
            : (Guid?)null);

    public Task CloseAsync(string challenge, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (_challenges.TryGetValue(challenge, out var open))
            _challenges[challenge] = open with { Closed = true };

        return Task.CompletedTask;
    }
}
