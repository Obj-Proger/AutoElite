namespace AutoElite.Application.Users.Authentication;

/// <summary>
/// The second step of signing in with a code: once the password is right, the client gets a short-lived challenge
/// instead of a session, and presents it with the code from the authenticator app or a recovery code. Only a hash of
/// each challenge is stored, and a challenge completes once.
/// </summary>
/// <remarks>Creating and completing are tracked changes saved by <see cref="IUnitOfWork"/>.</remarks>
public interface ISignInChallenges
{
    /// <summary>How long a challenge waits for the code.</summary>
    static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    /// <summary>Creates a challenge for a user whose password was right.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="utcNow">The current UTC time, from which the lifetime is counted.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IssuedToken> CreateAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Finds the user of an open challenge.</summary>
    /// <param name="challenge">The challenge presented by the client.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The identifier of the user, or <see langword="null"/> if the challenge is unknown, expired or completed.</returns>
    Task<Guid?> FindUserAsync(string challenge, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Closes a challenge, after the right code or once sign-in closed; it cannot be presented again.</summary>
    /// <param name="challenge">The challenge presented by the client.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task CloseAsync(string challenge, DateTime utcNow, CancellationToken cancellationToken = default);
}
