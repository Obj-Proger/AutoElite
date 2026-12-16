namespace AutoElite.Application.Users.Access;

/// <summary>Opens sign-in to the account.</summary>
internal sealed class UnlockUserSignInCommandHandler(ManagedUsers managedUsers, IIdentityService identityService)
    : ICommandHandler<UnlockUserSignInCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UnlockUserSignInCommand command, CancellationToken cancellationToken)
    {
        var managedResult = await managedUsers.LoadAsync(command.UserId, cancellationToken);
        if (managedResult.IsFailure)
            return managedResult;

        await identityService.UnlockAsync(command.UserId, cancellationToken);

        return Result.Success();
    }
}
