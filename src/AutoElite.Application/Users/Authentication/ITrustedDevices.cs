namespace AutoElite.Application.Users.Authentication;

/// <summary>
/// The devices a user marked as their own when entering the code, which are not asked for it again for the time the
/// school sets. The device keeps a token; only its hash is stored.
/// </summary>
/// <remarks>Issuing and forgetting are tracked changes saved by <see cref="IUnitOfWork"/>.</remarks>
public interface ITrustedDevices
{
    /// <summary>Marks the device as the user's own.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="deviceName">The name of the device, if known.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="lifetime">How long the device is spared the code.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The token the device presents at sign-in.</returns>
    Task<IssuedToken> TrustAsync(
        Guid userId, string? deviceName, DateTime utcNow, TimeSpan lifetime, CancellationToken cancellationToken = default);

    /// <summary>Determines whether the device of the token is one the user marked and that is still spared the code.</summary>
    /// <param name="userId">The identifier of the user signing in.</param>
    /// <param name="token">The token the device presents, if any.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> IsTrustedAsync(Guid userId, string? token, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Forgets every device of the user: each is asked for the code again.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task ForgetAllAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);
}
