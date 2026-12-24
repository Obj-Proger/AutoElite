namespace AutoElite.Client.Offline;

/// <summary>
/// Makes a request that cannot reach the API fail soon, so that what is kept on the device is shown in its place: without
/// a network a request fails at once, and a read fails when the API has not answered in time, as happens on a connection
/// that died with the network. A request that changes something keeps its time, because the API may be carrying it out.
/// </summary>
/// <param name="hasNetwork">Tells whether the device has a network.</param>
/// <param name="readTimeout">How long a read waits for the answer to begin.</param>
public sealed class NetworkHandler(Func<bool> hasNetwork, TimeSpan readTimeout) : DelegatingHandler
{
    /// <inheritdoc />
    /// <exception cref="HttpRequestException">There is no network, or the API did not answer a read in time.</exception>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!hasNetwork())
            throw new HttpRequestException(HttpRequestError.ConnectionError, "The device has no network.");

        if (request.Method != HttpMethod.Get)
            return await base.SendAsync(request, cancellationToken);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(readTimeout);
        try
        {
            return await base.SendAsync(request, timeout.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new HttpRequestException(HttpRequestError.ConnectionError, "The API did not answer in time.", exception);
        }
    }
}
