using AutoElite.Client.Api;
using AutoElite.Client.Realtime;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Notifications;

/// <summary>
/// The number of unread notifications of the signed-in user, which the bell of the frame shows: read when the frame
/// appears, again when the user moves to another page, at most every 20 seconds, and at once when the hub of the API
/// tells of a new notification or a page reads notifications.
/// </summary>
public sealed class UnreadNotifications : IAsyncDisposable
{
    private static readonly TimeSpan _rereadAfter = TimeSpan.FromSeconds(20);
    private readonly Func<AutoEliteApiClient> _createApi;
    private readonly RealtimeConnection _realtime;
    private readonly TimeProvider _time;

    // When the number was last read, so that moving between pages reads it at most every 20 seconds.
    private DateTimeOffset? _readAt;

    /// <summary>Initializes a new instance of the <see cref="UnreadNotifications"/> class.</summary>
    /// <param name="createApi">Creates the client of the API.</param>
    /// <param name="realtime">The connection to the hub of the API.</param>
    /// <param name="time">The clock.</param>
    public UnreadNotifications(Func<AutoEliteApiClient> createApi, RealtimeConnection realtime, TimeProvider time)
    {
        _createApi = createApi;
        _realtime = realtime;
        _time = time;
        _realtime.NotificationReceived += OnNotificationReceived;
    }

    /// <summary>Occurs when the number of unread notifications changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets the number of unread notifications, zero until it is read.</summary>
    public int Count { get; private set; }

    /// <summary>
    /// Connects to the hub of the API, unless connected, and reads the number again unless it was read in the last 20
    /// seconds.
    /// </summary>
    /// <returns>A task that completes when the number is read.</returns>
    public async Task FollowAsync()
    {
        try
        {
            await _realtime.StartAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
        {
            // Without the hub the number is read as the user moves between pages.
        }

        if (_readAt is not { } readAt || _time.GetUtcNow() - readAt >= _rereadAfter)
            await RefreshAsync();
    }

    /// <summary>Reads the number again at once, as after the user read notifications.</summary>
    /// <returns>A task that completes when the number is read.</returns>
    public async Task RefreshAsync()
    {
        try
        {
            var count = await _createApi().Api.V1.Notifications.UnreadCount.GetAsync();
            _readAt = _time.GetUtcNow();
            Set(count?.Count ?? 0);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            // The number stays as it was and is read again on the next page.
        }
    }

    /// <summary>Disconnects from the hub and forgets the number, as when the user signs out.</summary>
    /// <returns>A task that completes when the connection is closed.</returns>
    public async Task StopAsync()
    {
        _readAt = null;
        Set(0);
        await _realtime.StopAsync(CancellationToken.None);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        _realtime.NotificationReceived -= OnNotificationReceived;
        return ValueTask.CompletedTask;
    }

    private void Set(int count)
    {
        if (count == Count)
            return;

        Count = count;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // A new notification arrived: the number is read at once, since another one may have been read meanwhile.
    private async void OnNotificationReceived(object? sender, NotificationSignal signal) => await RefreshAsync();
}
