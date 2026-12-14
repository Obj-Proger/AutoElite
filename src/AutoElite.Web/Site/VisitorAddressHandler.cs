namespace AutoElite.Web.Site;

/// <summary>
/// Tells the API, in the X-Forwarded-For header, the address of the visitor for whom the host asks, so that the limits
/// of the API count each visitor apart. The API trusts the header only from the addresses it lists as its proxies, so
/// the address of this host goes there; otherwise every visitor shares the limits of the host.
/// </summary>
/// <param name="accessor">Gives the request of the visitor.</param>
internal sealed class VisitorAddressHandler(IHttpContextAccessor accessor) : DelegatingHandler
{
    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (accessor.HttpContext?.Connection.RemoteIpAddress is { } address)
            request.Headers.Add("X-Forwarded-For", address.ToString());

        return base.SendAsync(request, cancellationToken);
    }
}
