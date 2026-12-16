namespace AutoElite.Client.Authentication;

/// <summary>
/// Keeps the token that spares this device the sign-in code, one per account, so that it survives signing out: a user
/// who asked to be remembered here is not asked for the code again until the token expires.
/// </summary>
public interface ITrustedDeviceStore
{
    /// <summary>Reads the token of the account, if one is kept and has not expired.</summary>
    /// <param name="email">The email address of the account.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    ValueTask<string?> GetAsync(string email, CancellationToken cancellationToken);

    /// <summary>Keeps the token of the account in place of an earlier one.</summary>
    /// <param name="email">The email address of the account.</param>
    /// <param name="token">The token.</param>
    /// <param name="expiresAt">When the token expires.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    ValueTask SaveAsync(string email, string token, DateTimeOffset expiresAt, CancellationToken cancellationToken);
}
