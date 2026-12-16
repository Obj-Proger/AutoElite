using AutoElite.Application.Users.Authentication;
using AutoElite.Application.Users.Sessions;

namespace AutoElite.Application.Users.GetMySessions;

/// <summary>Reads the active sessions of the user and marks the one of the request.</summary>
internal sealed class GetMySessionsQueryHandler(
    IRefreshTokenStore refreshTokenStore,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IQueryHandler<GetMySessionsQuery, IReadOnlyList<SessionDetails>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<SessionDetails>>> Handle(GetMySessionsQuery query, CancellationToken cancellationToken)
    {
        var sessions = await refreshTokenStore.GetActiveSessionsAsync(
            currentUser.GetRequiredUserId(), timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        return sessions
            .Select(session => new SessionDetails(
                session.SessionId,
                session.DeviceName,
                session.Address,
                session.StartedAtUtc,
                session.LastActiveAtUtc,
                session.SessionId == currentUser.SessionId))
            .OrderByDescending(session => session.IsCurrent)
            .ThenByDescending(session => session.LastActiveAtUtc)
            .ToList();
    }
}
