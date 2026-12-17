using System.Net;
using System.Text;

namespace AutoElite.Infrastructure.Tests.Payments;

/// <summary>Answers the calls to a payment service with queued responses and records what was sent.</summary>
internal sealed class FakeServiceHttp : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();

    /// <summary>Gets the requests sent so far, in order.</summary>
    public List<SentRequest> Requests { get; } = [];

    /// <summary>Queues a response with a JSON body.</summary>
    /// <param name="status">The status code.</param>
    /// <param name="json">The body.</param>
    public FakeServiceHttp Answer(HttpStatusCode status, string json)
    {
        _responses.Enqueue(() => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") });

        return this;
    }

    /// <summary>Queues a failure to reach the service.</summary>
    public FakeServiceHttp Unreachable()
    {
        _responses.Enqueue(() => throw new HttpRequestException("Connection refused."));

        return this;
    }

    /// <summary>Makes a client with the base address of the service.</summary>
    /// <param name="baseAddress">The base address.</param>
    public HttpClient Client(string baseAddress) => new(this, disposeHandler: false) { BaseAddress = new Uri(baseAddress) };

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = request.Headers.ToDictionary(header => header.Key, header => string.Join(",", header.Value));
        Requests.Add(new SentRequest(request.Method, request.RequestUri!, request.Headers.Authorization?.ToString(), headers, body));

        return _responses.Count > 0 ? _responses.Dequeue()() : new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    /// <summary>A request sent to the service.</summary>
    /// <param name="Method">The HTTP method.</param>
    /// <param name="Uri">The full address.</param>
    /// <param name="Authorization">The authorization header, if any.</param>
    /// <param name="Headers">The request headers.</param>
    /// <param name="Body">The body, empty if none.</param>
    public sealed record SentRequest(
        HttpMethod Method, Uri Uri, string? Authorization, IReadOnlyDictionary<string, string> Headers, string Body);
}
