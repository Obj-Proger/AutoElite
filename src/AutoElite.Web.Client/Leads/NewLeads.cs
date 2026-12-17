using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Realtime;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Leads;

/// <summary>
/// The number of leads waiting for the signed-in manager or administrator, which the menu shows by «Заявки»: the new
/// leads they can see and the leads to contact by the end of today, a manager's own ones. Read when the user moves to
/// another page, at most every 20 seconds, at once when a notification arrives, since a new lead and a contact due
/// notify the managers, and after a page changes a lead.
/// </summary>
public sealed class NewLeads : IDisposable
{
    private static readonly TimeSpan _rereadAfter = TimeSpan.FromSeconds(20);
    private readonly Func<AutoEliteApiClient> _createApi;
    private readonly RealtimeConnection _realtime;
    private readonly TimeProvider _time;

    // When the number was last read, so that moving between pages reads it at most every 20 seconds.
    private DateTimeOffset? _readAt;

    /// <summary>Initializes a new instance of the <see cref="NewLeads"/> class.</summary>
    /// <param name="createApi">Creates the client of the API.</param>
    /// <param name="realtime">The connection to the hub of the API, which the bell of the frame opens.</param>
    /// <param name="time">The clock.</param>
    public NewLeads(Func<AutoEliteApiClient> createApi, RealtimeConnection realtime, TimeProvider time)
    {
        _createApi = createApi;
        _realtime = realtime;
        _time = time;
        _realtime.NotificationReceived += OnNotificationReceived;
    }

    /// <summary>Occurs when the number of new leads changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets the number of new leads and leads to contact today, zero until it is read.</summary>
    public int Count { get; private set; }

    // The manager whose own contacts count, or none for an administrator, who counts every contact.
    private Guid? _managerId;

    /// <summary>Reads the number again unless it was read in the last 20 seconds.</summary>
    /// <param name="managerId">The signed-in manager, whose own contacts count; none for an administrator.</param>
    /// <returns>A task that completes when the number is read.</returns>
    public async Task FollowAsync(Guid? managerId)
    {
        if (managerId != _managerId)
        {
            _managerId = managerId;
            _readAt = null;
        }

        if (_readAt is not { } readAt || _time.GetUtcNow() - readAt >= _rereadAfter)
            await RefreshAsync();
    }

    /// <summary>Reads the number again at once, as after a page took a lead on or created one.</summary>
    /// <returns>A task that completes when the number is read.</returns>
    public async Task RefreshAsync()
    {
        try
        {
            var news = _createApi().Api.V1.Leads.GetAsync(request =>
            {
                request.QueryParameters.Status = LeadStatus.New;
                request.QueryParameters.PageSize = 1;
            });
            var contacts = _createApi().Api.V1.Leads.GetAsync(request =>
            {
                request.QueryParameters.NextContactBeforeUtc = LeadContacts.EndOfToday(_time);
                request.QueryParameters.ManagerId = _managerId;
                request.QueryParameters.PageSize = 1;
            });
            var count = ((await news)?.TotalCount ?? 0) + ((await contacts)?.TotalCount ?? 0);
            _readAt = _time.GetUtcNow();
            Set(count);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            // The number stays as it was and is read again on the next page.
        }
    }

    /// <summary>Forgets the number, as when the user signs out.</summary>
    public void Reset()
    {
        _readAt = null;
        _managerId = null;
        Set(0);
    }

    /// <inheritdoc />
    public void Dispose() => _realtime.NotificationReceived -= OnNotificationReceived;

    private void Set(int count)
    {
        if (count == Count)
            return;

        Count = count;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // A notification arrived, which may be about a new lead; the number is read only once it has been read before,
    // that is for a user who sees the leads.
    private async void OnNotificationReceived(object? sender, NotificationSignal signal)
    {
        if (_readAt is not null)
            await RefreshAsync();
    }
}
