using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.EndMyOtherSessions;

/// <summary>Revokes the other sessions of the user; a request without a session ends them all.</summary>
internal sealed class EndMyOtherSessionsCommandHandler(
    IRefreshTokenStore refreshTokenStore,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<EndMyOtherSessionsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(EndMyOtherSessionsCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.GetRequiredUserId();
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        if (currentUser.SessionId is { } sessionId)
            await refreshTokenStore.RevokeOtherSessionsAsync(userId, sessionId, utcNow, cancellationToken);
        else
            await refreshTokenStore.RevokeAllAsync(userId, utcNow, cancellationToken);

        return Result.Success();
    }
}
