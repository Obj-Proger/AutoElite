namespace AutoElite.Application.Common.Behaviors;

/// <summary>
/// Rejects a request before validation if the caller is anonymous and the request is not open to anonymous callers,
/// if the caller must connect an authenticator app first and the request is not part of that, if the caller lacks
/// every role the request requires, if the request is reserved for the system and the caller is a person, or if the
/// request requires a permission that none of the caller's required roles holds. Requests are closed by default.
/// </summary>
internal sealed class AuthorizationBehavior<TRequest, TResponse>(ICurrentUser currentUser, IPermissions permissions)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    // Read once per request type, because each closed generic type has its own static field.
    private static readonly AuthorizationRequirement _requirement = AuthorizationRequirement.For(typeof(TRequest));

    /// <inheritdoc />
    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (_requirement.SystemOnly)
        {
            if (currentUser.IsSystem)
                return next();

            var error = currentUser.IsAuthenticated() ? ApplicationErrors.Auth.Forbidden : ApplicationErrors.Auth.Unauthenticated;

            return Fail(error);
        }

        if (_requirement.AllowsAnonymous)
            return next();

        if (!currentUser.IsAuthenticated())
            return Fail(ApplicationErrors.Auth.Unauthenticated);

        if (currentUser.MustSetUpTwoFactor && !_requirement.AllowsBeforeTwoFactorSetup)
            return Fail(ApplicationErrors.Auth.TwoFactorSetupRequired);

        if (_requirement.Roles.Count > 0 && !_requirement.Roles.Any(currentUser.IsInRole))
            return Fail(ApplicationErrors.Auth.Forbidden);

        return _requirement.Permission is { } permission
            ? CheckPermissionAsync(permission, next, cancellationToken)
            : next();
    }

    private async Task<TResponse> CheckPermissionAsync(
        Permission permission, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (await permissions.AllowsAsync(permission, _requirement.Roles, cancellationToken))
            return await next();

        return FailureResponseFactory<TResponse>.Create(ApplicationErrors.Auth.PermissionNotGranted);
    }

    private static Task<TResponse> Fail(Error error) => Task.FromResult(FailureResponseFactory<TResponse>.Create(error));
}
