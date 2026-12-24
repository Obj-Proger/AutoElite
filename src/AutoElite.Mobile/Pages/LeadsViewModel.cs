using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The leads of a manager in four views, «Today» first: the open leads whose next contact is due by the end of today,
/// the overdue first, with what the contact is about and its time, in red once it has passed; the new ones of their
/// branch scope, which anyone may take on; those in progress, with how many of them their limit allows; and every lead.
/// A manager sees their own leads of today and in progress, an administrator every one. The leads are read from the API
/// or, without a network, from the device; each opens the lead. A lead that comes by phone or in person is recorded from
/// here.
/// </summary>
/// <param name="leads">The leads of the school.</param>
/// <param name="session">The user of the application, whose leads are theirs.</param>
/// <param name="timeProvider">The clock, which tells when today ends.</param>
public sealed class LeadsViewModel(LeadBook leads, UserSession session, TimeProvider timeProvider) : ViewModel
{
    private IReadOnlyList<LeadListItem> _today = [];
    private IReadOnlyList<LeadListItem> _new = [];
    private IReadOnlyList<LeadListItem> _inProgress = [];
    private IReadOnlyList<LeadListItem>? _all;
    private DateTimeOffset? _savedAt;
    private Command? _refresh;
    private Command? _newLead;
    private Command? _show;

    /// <summary>Gets the view the page shows.</summary>
    public LeadsView View
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(ShowsToday));
            OnPropertyChanged(nameof(ShowsNew));
            OnPropertyChanged(nameof(ShowsInProgress));
            OnPropertyChanged(nameof(ShowsAll));
        }
    }

    /// <summary>Gets a value indicating whether the page shows the contacts due today.</summary>
    public bool ShowsToday => View == LeadsView.Today;

    /// <summary>Gets a value indicating whether the page shows the new leads.</summary>
    public bool ShowsNew => View == LeadsView.New;

    /// <summary>Gets a value indicating whether the page shows the leads in progress.</summary>
    public bool ShowsInProgress => View == LeadsView.InProgress;

    /// <summary>Gets a value indicating whether the page shows every lead.</summary>
    public bool ShowsAll => View == LeadsView.All;

    /// <summary>Gets the name of the view of today, with the number of contacts due.</summary>
    public string TodayTitle
    {
        get;
        private set => SetProperty(ref field, value);
    } = AppTexts.Get("Leads.Today");

    /// <summary>Gets the name of the view of the new leads, with their number.</summary>
    public string NewTitle
    {
        get;
        private set => SetProperty(ref field, value);
    } = AppTexts.Get("Leads.New");

    /// <summary>Gets the leads of the view.</summary>
    public IReadOnlyList<LeadEntry> Entries
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets how many leads the user works on of the number their limit allows, over the leads in progress.</summary>
    public string? Workload
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasWorkload));
        }
    }

    /// <summary>Gets a value indicating whether the view shows the workload of the user.</summary>
    public bool HasWorkload => Workload is not null && View == LeadsView.InProgress;

    /// <summary>Gets what the page says when the view has no leads, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets that the leads are from the device, or why they could not be read.</summary>
    public string? Notice
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNotice));
        }
    }

    /// <summary>Gets a value indicating whether there is a notice to show.</summary>
    public bool HasNotice => Notice is not null;

    /// <summary>Gets or sets a value indicating whether the page is pulled down to read the leads again.</summary>
    public bool IsRefreshing
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that shows a view, given as the name of a <see cref="LeadsView"/>.</summary>
    public Command ShowCommand => _show ??= new Command<string>(async name => await ShowAsync(Enum.Parse<LeadsView>(name)));

    /// <summary>Gets the command that opens a new lead, for a call or a visit.</summary>
    public Command NewLeadCommand => _newLead ??= new Command(async () => await Routes.OpenAsync(Routes.NewLead));

    /// <summary>Gets the command that reads the leads again.</summary>
    public Command RefreshCommand => _refresh ??= new Command(async () => await RefreshAsync());

    /// <summary>Reads the leads of today, the new ones and those in progress, and every lead while that view is shown.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var profile = (await session.GetProfileAsync(CancellationToken.None)).Value;
            // A manager works on their own leads; an administrator sees those of every manager.
            var managerId = profile.Roles?.Contains(UserRole.Manager) == true ? profile.Id : null;
            var today = await leads.ReadDueAsync(managerId, EndOfToday(), CancellationToken.None);
            var fresh = await leads.ReadNewAsync(CancellationToken.None);
            var inProgress = await leads.ReadInProgressAsync(managerId, CancellationToken.None);
            _today = today.Value;
            _new = fresh.Value;
            _inProgress = inProgress.Value;
            _savedAt = OldestOf(today, fresh, inProgress);
            _all = View == LeadsView.All ? await ReadAllAsync() : null;
            Workload = managerId is null ? null : await WorkloadAsync();
            Show();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    private static DateTimeOffset? OldestOf(params Cached<IReadOnlyList<LeadListItem>>[] lists) =>
        lists.Where(list => list.IsFromCache).Select(list => (DateTimeOffset?)list.SavedAt).Min();

    // The lists are read when the page appears; choosing a view only shows another, except every lead, read once chosen.
    private async Task ShowAsync(LeadsView view)
    {
        View = view;
        OnPropertyChanged(nameof(HasWorkload));
        if (view == LeadsView.All && _all is null)
        {
            try
            {
                _all = await ReadAllAsync();
            }
            catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
            {
                Notice = ProblemTexts.Of(exception);

                return;
            }
        }

        Show();
    }

    private async Task<IReadOnlyList<LeadListItem>> ReadAllAsync()
    {
        var all = await leads.ReadAllAsync(CancellationToken.None);
        if (all.IsFromCache && (_savedAt is null || all.SavedAt < _savedAt))
            _savedAt = all.SavedAt;

        return all.Value;
    }

    private void Show()
    {
        TodayTitle = AppTexts.Format("Leads.WithCount", AppTexts.Get("Leads.Today"), _today.Count);
        NewTitle = AppTexts.Format("Leads.WithCount", AppTexts.Get("Leads.New"), _new.Count);
        var now = timeProvider.GetUtcNow();
        Entries = View switch
        {
            LeadsView.Today => [.. _today.Select(lead => Entry(lead, now)).OfType<LeadEntry>()],
            LeadsView.New => [.. _new.Select(lead => Entry(lead, null)).OfType<LeadEntry>()],
            LeadsView.InProgress => [.. _inProgress.Select(lead => Entry(lead, null)).OfType<LeadEntry>()],
            _ => [.. (_all ?? []).Select(lead => Entry(lead, null)).OfType<LeadEntry>()]
        };
        EmptyText = Entries.Count > 0
            ? null
            : View switch
            {
                LeadsView.Today => AppTexts.Get("Leads.NoneToday"),
                LeadsView.New => AppTexts.Get("Leads.NoneNew"),
                LeadsView.InProgress => AppTexts.Get("Leads.NoneInProgress"),
                _ => AppTexts.Get("Leads.Empty")
            };
        Notice = _savedAt is { } saved
            ? AppTexts.Format("Leads.Offline", saved.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
            : null;
    }

    // The start of tomorrow in the time of the device, by which the contacts of today are due.
    private DateTimeOffset EndOfToday()
    {
        var tomorrow = timeProvider.GetLocalNow().Date.AddDays(1);

        return new DateTimeOffset(tomorrow, timeProvider.LocalTimeZone.GetUtcOffset(tomorrow));
    }

    // In the view of today the line tells what the contact is about and the time stands at the right; elsewhere the line
    // tells where the lead came from.
    private static LeadEntry? Entry(LeadListItem lead, DateTimeOffset? now)
    {
        if (lead.Id is not { } leadId)
            return null;

        var name = lead.ContactName ?? string.Empty;
        var isToday = now is not null;

        return new LeadEntry
        {
            Name = name,
            Contacts = LessonTexts.DetailsOf(lead.Phone, lead.Email),
            Details = isToday
                ? lead.NextContactNote ?? lead.Comment ?? LeadTexts.DetailsOf(lead.SourceName, lead.DesiredCategory, null)
                : LeadTexts.DetailsOf(lead.SourceName, lead.DesiredCategory, lead.CreatedAtUtc),
            Time = isToday && lead.NextContactAtUtc is { } at ? LeadTexts.ContactTimeOf(at, now!.Value) : null,
            IsOverdue = isToday && lead.NextContactAtUtc < now,
            OpenCommand = new Command(async () => await Routes.OpenAsync(
                Routes.Lead, new Dictionary<string, object> { [LeadViewModel.LeadParameter] = new LeadRequest(leadId, name) }))
        };
    }

    // The number in progress may be above the limit when an administrator gave the user more leads.
    private async Task<string?> WorkloadAsync()
    {
        try
        {
            var workload = (await leads.ReadWorkloadAsync(CancellationToken.None)).Value;

            return AppTexts.Format("Leads.MineOf", workload.InProgress ?? 0, workload.Limit ?? 0);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private async Task RefreshAsync()
    {
        try
        {
            _all = null;
            await LoadAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}
