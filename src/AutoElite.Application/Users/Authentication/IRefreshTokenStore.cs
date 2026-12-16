namespace AutoElite.Application.Users.Authentication;

/// <summary>
/// Issues and checks refresh tokens, and keeps the sessions they renew. Only a hash of each token is stored, and every
/// token can be used once: redeeming it is part of rotating it, and the new token carries on the same session.
/// </summary>
/// <remarks>
/// Issuing, redeeming and revoking are tracked changes saved by <see cref="IUnitOfWork"/>. When a token that was already
/// used is presented again, it was probably stolen: the implementation revokes all tokens of that user and saves this at
/// once, so the revocation holds even though the request fails.
/// </remarks>
public interface IRefreshTokenStore
{
    /// <summary>Issues a new refresh token for a session, new or renewed.</summary>
    /// <param name="session">The session the token renews.</param>
    /// <param name="utcNow">The current UTC time, from which the lifetime is counted.</param>
    /// <param name="lifetime">How long the token can be used: how long the session lives unused.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IssuedToken> IssueAsync(
        RefreshTokenSession session, DateTime utcNow, TimeSpan lifetime, CancellationToken cancellationToken = default);

    /// <summary>Marks the token as used if it is valid.</summary>
    /// <param name="token">The token presented by the client.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The session of the token, or <see langword="null"/> if the token is unknown, expired, revoked or used.</returns>
    Task<RefreshTokenSession?> RedeemAsync(string token, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Revokes the token, for example when the user signs out. An unknown token is ignored.</summary>
    /// <param name="token">The token presented by the client.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task RevokeAsync(string token, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Revokes every token of the user, which ends all of the user's sessions.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task RevokeAllAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Ends one session of the user: its device has to sign in again.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="sessionId">The identifier of the session.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="false"/> if the user has no such active session.</returns>
    Task<bool> RevokeSessionAsync(Guid userId, Guid sessionId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Ends every session of the user but one, the one of the device the user acts from.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="keptSessionId">The session that goes on.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task RevokeOtherSessionsAsync(Guid userId, Guid keptSessionId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Lists the sessions of the user that can still be renewed, the most recently active first.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<ActiveSession>> GetActiveSessionsAsync(
        Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
}
