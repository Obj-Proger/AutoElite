namespace AutoElite.Mobile.Session;

/// <summary>
/// The installation of the application in the push service of its platform, which the API sends notifications to by
/// its identifier.
/// </summary>
public interface IPushInstallation
{
    /// <summary>
    /// Asks the user, where the platform needs it, to allow notifications, then registers the installation with the push
    /// service.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>
    /// The identifier of the installation in the push service, or <see langword="null"/> where push notifications are
    /// not set up.
    /// </returns>
    Task<string?> RegisterAsync(CancellationToken cancellationToken);
}

/// <summary>The installation on a platform without push notifications, such as Windows: it is never registered.</summary>
internal sealed class NoPushInstallation : IPushInstallation
{
    /// <inheritdoc />
    public Task<string?> RegisterAsync(CancellationToken cancellationToken) => Task.FromResult<string?>(null);
}
