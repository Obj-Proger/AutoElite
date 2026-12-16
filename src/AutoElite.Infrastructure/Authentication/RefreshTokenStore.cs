using AutoElite.Application.Users.Authentication;
using AutoElite.Infrastructure.Persistence;

namespace AutoElite.Infrastructure.Authentication;

/// <summary>
/// Issues and redeems refresh tokens and keeps the sessions they renew. A token is 256 random bits; only its hash is
/// stored, and the lookup is by that hash (<see cref="SecretTokens"/>). The changes are tracked and saved by the unit of
/// work, except the revocation after reuse.
/// </summary>
/// <remarks>
/// A token presented after it was used is a sign that it was stolen, because the rightful client got a new one. All
/// of the user's tokens are then revoked straight in the database, so the revocation holds although the request fails.
/// Two requests that redeem the same token at the same time conflict on the row version of the token, so only one
/// of them gets new tokens. A session is active while it has a usable token: at most one, as renewing uses the old one.
/// </remarks>
internal sealed class RefreshTokenStore(AutoEliteDbContext dbContext) : IRefreshTokenStore
{
    private DbSet<RefreshToken> Tokens => dbContext.Set<RefreshToken>();

    /// <inheritdoc />
    public Task<IssuedToken> IssueAsync(
        RefreshTokenSession session, DateTime utcNow, TimeSpan lifetime, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        var value = SecretTokens.New();
        var token = RefreshToken.Create(session, SecretTokens.Hash(value), utcNow, lifetime);
        Tokens.Add(token);

        return Task.FromResult(new IssuedToken(value, token.ExpiresAtUtc));
    }

    /// <inheritdoc />
    public async Task<RefreshTokenSession?> RedeemAsync(string token, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var stored = await FindAsync(token, cancellationToken);
        if (stored is null)
            return null;

        if (stored.UsedAtUtc is not null)
        {
            await RevokeAllNowAsync(stored.UserId, utcNow, cancellationToken);

            return null;
        }

        if (!stored.IsUsable(utcNow))
            return null;

        stored.MarkUsed(utcNow);

        return stored.Session;
    }

    /// <inheritdoc />
    public async Task RevokeAsync(string token, DateTime utcNow, CancellationToken cancellationToken = default) =>
        (await FindAsync(token, cancellationToken))?.Revoke(utcNow);

    /// <inheritdoc />
    public async Task RevokeAllAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        foreach (var stored in await ActiveTokens(userId, utcNow).ToListAsync(cancellationToken))
            stored.Revoke(utcNow);
    }

    /// <inheritdoc />
    public async Task<bool> RevokeSessionAsync(
        Guid userId, Guid sessionId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var tokens = await ActiveTokens(userId, utcNow)
            .Where(stored => stored.SessionId == sessionId)
            .ToListAsync(cancellationToken);

        var wasActive = tokens.Any(stored => stored.UsedAtUtc == null);
        foreach (var stored in tokens)
            stored.Revoke(utcNow);

        return wasActive;
    }

    /// <inheritdoc />
    public async Task RevokeOtherSessionsAsync(
        Guid userId, Guid keptSessionId, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var others = await ActiveTokens(userId, utcNow)
            .Where(stored => stored.SessionId != keptSessionId)
            .ToListAsync(cancellationToken);

        foreach (var stored in others)
            stored.Revoke(utcNow);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ActiveSession>> GetActiveSessionsAsync(
        Guid userId, DateTime utcNow, CancellationToken cancellationToken = default) =>
        await ActiveTokens(userId, utcNow)
            .Where(stored => stored.UsedAtUtc == null)
            .OrderByDescending(stored => stored.CreatedAtUtc)
            .Select(stored => new ActiveSession(
                stored.SessionId, stored.DeviceName, stored.Address, stored.SessionStartedAtUtc, stored.CreatedAtUtc))
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    // The tokens that are neither revoked nor expired; a used one among them is revoked too, so that a stolen copy of it
    // cannot end every session of the user after the user ended them.
    private IQueryable<RefreshToken> ActiveTokens(Guid userId, DateTime utcNow) =>
        Tokens.Where(stored => stored.UserId == userId && stored.RevokedAtUtc == null && stored.ExpiresAtUtc > utcNow);

    private Task<RefreshToken?> FindAsync(string token, CancellationToken cancellationToken)
    {
        var hash = SecretTokens.Hash(token);

        return Tokens.FirstOrDefaultAsync(stored => stored.TokenHash == hash, cancellationToken);
    }

    private Task<int> RevokeAllNowAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken) =>
        Tokens
            .Where(stored => stored.UserId == userId && stored.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(stored => stored.RevokedAtUtc, (DateTime?)utcNow), cancellationToken);
}
