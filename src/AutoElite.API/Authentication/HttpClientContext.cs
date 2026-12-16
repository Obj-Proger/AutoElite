namespace AutoElite.API.Authentication;

/// <summary>
/// The client of the current HTTP request. The address is the one the forwarded headers of a known proxy give, or the
/// one of the connection; outside a request there is no client.
/// </summary>
/// <param name="httpContextAccessor">The accessor of the HTTP context of the request, if any.</param>
internal sealed class HttpClientContext(IHttpContextAccessor httpContextAccessor) : IClientContext
{
    /// <summary>The longest User-Agent kept; longer ones are cut, as no browser needs more to be told apart.</summary>
    private const int MaxUserAgentLength = 512;

    /// <inheritdoc />
    public string? Address =>
        httpContextAccessor.HttpContext?.Connection.RemoteIpAddress is { } address
            ? (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString()
            : null;

    /// <inheritdoc />
    public string? UserAgent =>
        httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString() is { Length: > 0 } userAgent
            ? userAgent[..Math.Min(userAgent.Length, MaxUserAgentLength)]
            : null;
}
