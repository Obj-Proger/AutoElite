using AutoElite.Application.Settings;
using AutoElite.Application.SignatureAgreements;
using AutoElite.Application.Users.Authentication;

namespace AutoElite.Application.Users.Access;

/// <summary>Combines the lockout and the code of the account with the active sessions and the school's requirements.</summary>
internal sealed class GetUserAccessQueryHandler(
    ManagedUsers managedUsers,
    IIdentityService identityService,
    IRefreshTokenStore refreshTokenStore,
    SchoolSettingsProvider settingsProvider,
    SignatureAgreementStatuses signatureAgreements,
    TimeProvider timeProvider) : IQueryHandler<GetUserAccessQuery, UserAccess>
{
    /// <inheritdoc />
    public async Task<Result<UserAccess>> Handle(GetUserAccessQuery query, CancellationToken cancellationToken)
    {
        var managedResult = await managedUsers.LoadAsync(query.UserId, cancellationToken);
        if (managedResult.IsFailure)
            return Result.Failure<UserAccess>(managedResult.Error);

        var (user, roles) = managedResult.Value;
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var lockout = await identityService.GetLockoutAsync(user.Id, cancellationToken);
        var twoFactor = await identityService.GetTwoFactorAsync(user.Id, cancellationToken);
        var sessions = await refreshTokenStore.GetActiveSessionsAsync(
            user.Id, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        var required = settings.RequiresTwoFactor(roles);

        return new UserAccess(
            lockout.LockedUntilUtc,
            lockout.FailedSignIns,
            lockout.LastFailedAtUtc,
            lockout.LastFailedAddress,
            twoFactor.Enabled,
            twoFactor.EnabledAtUtc,
            required,
            required && !twoFactor.Enabled && twoFactor.GraceSignInsUsed > settings.TwoFactorGraceSignIns,
            sessions.Count,
            sessions.Count == 0 ? null : sessions.Max(session => session.LastActiveAtUtc),
            await signatureAgreements.GetAsync(user.Id, cancellationToken));
    }
}
