namespace AutoElite.Infrastructure.Authentication;

/// <summary>
/// A sign-in that waits for the code from the authenticator app: the password was right, and the client holds the
/// challenge whose hash is stored here. It completes once, or expires.
/// </summary>
internal sealed class SignInChallenge
{
    private SignInChallenge()
    {
    }

    /// <summary>Gets the identifier of the challenge.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the user signing in.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets the hash of the challenge (<see cref="SecretTokens"/>).</summary>
    public string TokenHash { get; private set; } = null!;

    /// <summary>Gets the UTC time the password was right.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Gets the UTC time after which the challenge is rejected.</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>Gets the UTC time the challenge was closed, if it was.</summary>
    public DateTime? ClosedAtUtc { get; private set; }

    /// <summary>Creates a challenge.</summary>
    /// <param name="userId">The user signing in.</param>
    /// <param name="tokenHash">The hash of the challenge given to the client.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="lifetime">How long the challenge waits for the code.</param>
    public static SignInChallenge Create(Guid userId, string tokenHash, DateTime utcNow, TimeSpan lifetime) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = userId,
        TokenHash = tokenHash,
        CreatedAtUtc = utcNow,
        ExpiresAtUtc = utcNow + lifetime
    };

    /// <summary>Determines whether the challenge still waits for the code.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public bool IsOpen(DateTime utcNow) => ClosedAtUtc is null && utcNow < ExpiresAtUtc;

    /// <summary>Closes the challenge unless it was closed already.</summary>
    /// <param name="utcNow">The current UTC time.</param>
    public void Close(DateTime utcNow) => ClosedAtUtc ??= utcNow;
}
