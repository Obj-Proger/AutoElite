using AutoElite.Application.Users.Authentication;
using AutoElite.Infrastructure.Persistence;

namespace AutoElite.Infrastructure.Authentication;

/// <summary>Keeps the challenges of sign-ins that wait for a code; the changes are saved by the unit of work.</summary>
internal sealed class SignInChallengeStore(AutoEliteDbContext dbContext) : ISignInChallenges
{
    private DbSet<SignInChallenge> Challenges => dbContext.Set<SignInChallenge>();

    /// <inheritdoc />
    public Task<IssuedToken> CreateAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var value = SecretTokens.New();
        var challenge = SignInChallenge.Create(userId, SecretTokens.Hash(value), utcNow, ISignInChallenges.Lifetime);
        Challenges.Add(challenge);

        return Task.FromResult(new IssuedToken(value, challenge.ExpiresAtUtc));
    }

    /// <inheritdoc />
    public async Task<Guid?> FindUserAsync(string challenge, DateTime utcNow, CancellationToken cancellationToken = default) =>
        await FindAsync(challenge, cancellationToken) is { } stored && stored.IsOpen(utcNow) ? stored.UserId : null;

    /// <inheritdoc />
    public async Task CloseAsync(string challenge, DateTime utcNow, CancellationToken cancellationToken = default) =>
        (await FindAsync(challenge, cancellationToken))?.Close(utcNow);

    private Task<SignInChallenge?> FindAsync(string challenge, CancellationToken cancellationToken)
    {
        var hash = SecretTokens.Hash(challenge);

        return Challenges.FirstOrDefaultAsync(stored => stored.TokenHash == hash, cancellationToken);
    }
}
