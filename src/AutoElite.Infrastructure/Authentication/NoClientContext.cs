namespace AutoElite.Infrastructure.Authentication;

/// <summary>
/// The client of work that no request started, such as a scheduled job or a tool: nothing is known of it. A host that
/// serves requests registers its own <see cref="IClientContext"/> instead.
/// </summary>
internal sealed class NoClientContext : IClientContext
{
    /// <inheritdoc />
    public string? Address => null;

    /// <inheritdoc />
    public string? UserAgent => null;
}
