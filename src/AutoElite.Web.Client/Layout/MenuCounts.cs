using AutoElite.Client.Api;
using AutoElite.Client.Realtime;
using AutoElite.Web.Common;
using AutoElite.Web.Fleet;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Layout;

/// <summary>
/// The numbers that the menu shows by the sections besides the leads: the cars that need attention and the open tasks of
/// the user. Read when the user moves to another page, at most once a minute, after a page changes something they count, and
/// at once when a notification arrives, since a task and an ending term notify the staff.
/// </summary>
public sealed class MenuCounts : IDisposable
{
    private static readonly TimeSpan _rereadAfter = TimeSpan.FromMinutes(1);
    private readonly Func<AutoEliteApiClient> _createApi;
    private readonly RealtimeConnection _realtime;
    private readonly TimeProvider _time;
    private readonly Dictionary<SiteCounter, int> _counts = [];
    private readonly Dictionary<SiteCounter, DateTimeOffset> _readAt = [];

    /// <summary>Initializes a new instance of the <see cref="MenuCounts"/> class.</summary>
    /// <param name="createApi">Creates the client of the API.</param>
    /// <param name="realtime">The connection to the hub of the API, which the bell of the frame opens.</param>
    /// <param name="time">The clock.</param>
    public MenuCounts(Func<AutoEliteApiClient> createApi, RealtimeConnection realtime, TimeProvider time)
    {
        _createApi = createApi;
        _realtime = realtime;
        _time = time;
        _realtime.NotificationReceived += OnNotificationReceived;
    }

    /// <summary>Occurs when a number changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Gives the number of a section.</summary>
    /// <param name="counter">What is counted.</param>
    /// <returns>The number, zero until it is read.</returns>
    public int Of(SiteCounter counter) => _counts.GetValueOrDefault(counter);

    /// <summary>Reads the numbers that the menu of the user shows, unless they were read in the last minute.</summary>
    /// <param name="counters">What the menu counts.</param>
    /// <returns>A task that completes when the numbers are read.</returns>
    public async Task FollowAsync(IEnumerable<SiteCounter> counters)
    {
        var now = _time.GetUtcNow();
        var due = counters.Where(counter => counter is SiteCounter.Fleet or SiteCounter.Tasks)
            .Where(counter => !_readAt.TryGetValue(counter, out var readAt) || now - readAt >= _rereadAfter);
        await Task.WhenAll(due.Select(RefreshAsync));
    }

    /// <summary>Reads a number again at once, as after a page changed what it counts.</summary>
    /// <param name="counter">What is counted.</param>
    /// <returns>A task that completes when the number is read.</returns>
    public async Task RefreshAsync(SiteCounter counter)
    {
        _readAt[counter] = _time.GetUtcNow();
        try
        {
            var count = counter switch
            {
                SiteCounter.Tasks => (await _createApi().Api.V1.StaffTasks.Counts.GetAsync())?.Mine ?? 0,
                SiteCounter.Fleet => (await _createApi().Api.V1.Vehicles.Fleet.GetAsync(request => request.QueryParameters.IsActive = true))
                    ?.Count(item => FleetTexts.NeedsAttention(item, _time.Today())) ?? 0,
                _ => 0
            };
            if (count == Of(counter))
                return;

            _counts[counter] = count;
            Changed?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            // The number stays as it was and is read again on another page.
        }
    }

    /// <summary>Forgets the numbers, as when the user signs out.</summary>
    public void Reset()
    {
        _counts.Clear();
        _readAt.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose() => _realtime.NotificationReceived -= OnNotificationReceived;

    // The numbers are read only for a user whose menu shows them, that is once they have been read before.
    private async void OnNotificationReceived(object? sender, NotificationSignal signal) =>
        await Task.WhenAll(_readAt.Keys.ToList().Select(RefreshAsync));
}
