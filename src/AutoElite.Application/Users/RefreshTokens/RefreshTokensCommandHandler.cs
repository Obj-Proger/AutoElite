using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.RefreshTokens;

/// <summary>Redeems the refresh token and issues new tokens of the same session to a user who is still active.</summary>
internal sealed class RefreshTokensCommandHandler(
    IUserRepository userRepository,
    IRefreshTokenStore refreshTokenStore,
    SessionIssuer sessionIssuer,
    TimeProvider timeProvider) : ICommandHandler<RefreshTokensCommand, AuthTokens>
{
    /// <inheritdoc />
    public async Task<Result<AuthTokens>> Handle(RefreshTokensCommand command, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        var session = await refreshTokenStore.RedeemAsync(command.RefreshToken!, utcNow, cancellationToken);
        var user = session is not null ? await userRepository.GetByIdAsync(session.UserId, cancellationToken) : null;

        if (session is null || user is not { IsActive: true })
            return Result.Failure<AuthTokens>(ApplicationErrors.Account.RefreshTokenInvalid);

        return await sessionIssuer.RenewAsync(user, session, utcNow, cancellationToken);
    }
}
