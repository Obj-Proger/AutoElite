namespace AutoElite.Application.Users.GetMyProfile;

/// <summary>Reads the profile of the user the request runs for, with the permissions their roles hold.</summary>
internal sealed class GetMyProfileQueryHandler(IUserQueries userQueries, ICurrentUser currentUser, IPermissions permissions)
    : IQueryHandler<GetMyProfileQuery, UserProfile>
{
    /// <inheritdoc />
    public async Task<Result<UserProfile>> Handle(GetMyProfileQuery query, CancellationToken cancellationToken)
    {
        var profile = await userQueries.GetProfileAsync(currentUser.GetRequiredUserId(), cancellationToken);
        if (profile is null)
            return Result.Failure<UserProfile>(ApplicationErrors.NotFound<User>());

        return profile with { Permissions = await permissions.GrantedToAsync(profile.Roles, cancellationToken) };
    }
}
