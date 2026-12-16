using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.EndMySession;

/// <summary>Revokes the session if it is an active session of the user.</summary>
internal sealed class EndMySessionCommandHandler(
    IRefreshTokenStore refreshTokenStore,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<EndMySessionCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(EndMySessionCommand command, CancellationToken cancellationToken)
    {
        var ended = await refreshTokenStore.RevokeSessionAsync(
            currentUser.GetRequiredUserId(), command.SessionId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        return ended ? Result.Success() : Result.Failure(ApplicationErrors.Account.SessionNotFound);
    }
}
