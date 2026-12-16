using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.Access;

/// <summary>Revokes every refresh token of the user.</summary>
internal sealed class EndUserSessionsCommandHandler(
    ManagedUsers managedUsers,
    IRefreshTokenStore refreshTokenStore,
    TimeProvider timeProvider) : ICommandHandler<EndUserSessionsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(EndUserSessionsCommand command, CancellationToken cancellationToken)
    {
        var managedResult = await managedUsers.LoadAsync(command.UserId, cancellationToken);
        if (managedResult.IsFailure)
            return managedResult;

        await refreshTokenStore.RevokeAllAsync(command.UserId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        return Result.Success();
    }
}
