using System.Net;
using AutoElite.Client.Offline;

namespace AutoElite.API.Tests.Client.Offline;

/// <summary>Tests that a request that cannot reach the API fails soon.</summary>
public sealed class NetworkHandlerTests
{
    private static readonly Uri _address = new("http://school.example/");

    [Fact]
    public async Task Send_WithoutNetwork_FailsWithoutTheRequest()
    {
        var server = new Server(TimeSpan.Zero);
        using var client = new HttpClient(new NetworkHandler(() => false, TimeSpan.FromSeconds(30)) { InnerHandler = server });

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(_address, TestContext.Current.CancellationToken));

        Assert.Equal(0, server.Requests);
    }

    [Fact]
    public async Task Send_ReadWithoutAnswerInTime_Fails()
    {
        using var client = ClientOf(new Server(Timeout.InfiniteTimeSpan));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(_address, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Send_ReadCancelledByTheCaller_IsCancelled()
    {
        using var client = new HttpClient(
            new NetworkHandler(() => true, TimeSpan.FromMinutes(1)) { InnerHandler = new Server(Timeout.InfiniteTimeSpan) });
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetAsync(_address, cancellation.Token));
    }

    [Fact]
    public async Task Send_ChangeThatTakesLonger_IsWaitedFor()
    {
        using var client = ClientOf(new Server(TimeSpan.FromMilliseconds(400)));

        using var response = await client.PostAsync(_address, null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static HttpClient ClientOf(Server server) =>
        new(new NetworkHandler(() => true, TimeSpan.FromMilliseconds(100)) { InnerHandler = server });

    private sealed class Server(TimeSpan delay) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            await Task.Delay(delay, cancellationToken);

            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
