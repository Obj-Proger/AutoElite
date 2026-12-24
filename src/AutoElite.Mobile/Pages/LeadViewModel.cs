using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A lead for a manager: who the person is, how to reach them, what they wrote, the advertisement it came from, where the
/// lead is in the funnel, when the person is to be contacted next and the journal of notes and contacts, read from the
/// API or, without a network, from the device; while the lead is open, a warning when an earlier lead or a student has
/// the same phone number or email address, which opens the first of them. The manager calls or writes to the person,
/// takes a new lead on, which makes them its manager when it has none and which their limit of leads in progress may not
/// allow, writes a note, marks an open lead lost with the reason and opens a lost one again; these need the network. The
/// next contact is planned in a panel from the bottom, with quick choices, and recorded as done or taken back through
/// the offline queue: a change that waits to be sent shows at once, marked as waiting. After a contact is done the panel
/// opens again to plan the next one. The contract of a lead is drawn up on the website, which the page opens on the
/// lead.
/// </summary>
public sealed class LeadViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="LeadRequest"/>.</summary>
    public const string LeadParameter = "lead";

    private readonly LeadBook _leads;
    private readonly Website _website;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly OfflineQueue _queue;
    private readonly TimeProvider _timeProvider;
    private Guid _leadId;
    private DateTimeOffset? _nextContactAt;
    private string? _nextContactNote;
    private Func<Task>? _openMatch;
    private string? _phone;
    private string? _email;

    /// <summary>Initializes a new instance of the <see cref="LeadViewModel"/> class.</summary>
    /// <param name="leads">The leads of the school.</param>
    /// <param name="website">The website of the school, where the contract is drawn up.</param>
    /// <param name="synchronizer">Sends the changes of the next contact, at once or once the API can be reached.</param>
    /// <param name="queue">The changes waiting to be sent, which the page shows before they are.</param>
    /// <param name="timeProvider">The clock.</param>
    public LeadViewModel(
        LeadBook leads, Website website, OfflineSynchronizer synchronizer, OfflineQueue queue, TimeProvider timeProvider)
    {
        _leads = leads;
        _website = website;
        _synchronizer = synchronizer;
        _queue = queue;
        _timeProvider = timeProvider;
        Plan = new ContactPlan(timeProvider);
        PlanCommand = new Command(OpenPlan);
        ClosePlanCommand = new Command(() => IsPlanning = false);
        SavePlanCommand = new Command(async () => await SavePlanAsync());
        ContactedCommand = new Command(async () => await MarkContactedAsync());
        RemoveContactCommand = new Command(async () => await RemoveContactAsync());
        OpenMatchCommand = new Command(async () => await (_openMatch?.Invoke() ?? Task.CompletedTask));
        ContractCommand = new Command(async () => await OpenContractAsync());
        CallCommand = new Command(async () => await CallAsync(), () => HasPhone);
        EmailCommand = new Command(async () => await EmailAsync(), () => HasEmail);
        TakeCommand = new Command(async () => await RunAsync(TakeAsync), () => !IsBusy);
        LoseCommand = new Command(async () => await RunAsync(LoseAsync), () => !IsBusy);
        ReopenCommand = new Command(async () => await RunAsync(ReopenAsync), () => !IsBusy);
        AddNoteCommand = new Command(async () => await RunAsync(AddNoteAsync), () => !IsBusy);
    }

    /// <summary>Gets the name the person gave.</summary>
    public string Name
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the phone number and the email address of the person.</summary>
    public string Contacts
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets where the lead came from, the licence category wanted and when it arrived.</summary>
    public string Details
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the advertisement the lead came from with its page on the website, or <see langword="null"/>.</summary>
    public string? Advertisement
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasAdvertisement));
        }
    }

    /// <summary>Gets a value indicating whether the lead came from an advertisement.</summary>
    public bool HasAdvertisement => Advertisement is not null;

    /// <summary>Gets the warning that the person may have come before, with whom, or <see langword="null"/>.</summary>
    public string? MatchText
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasMatch));
        }
    }

    /// <summary>Gets a value indicating whether an earlier lead or a student has the same contacts.</summary>
    public bool HasMatch => MatchText is not null;

    /// <summary>Gets when the person is to be contacted next, with whether it is overdue, or <see langword="null"/>.</summary>
    public string? NextContactWhen
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(HasNextContact));
            OnPropertyChanged(nameof(HasNoNextContact));
        }
    }

    /// <summary>Gets what the next contact is about, if anything.</summary>
    public string? NextContactNote
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNextContactNote));
        }
    }

    /// <summary>Gets a value indicating whether the next contact has a note.</summary>
    public bool HasNextContactNote => !string.IsNullOrWhiteSpace(NextContactNote);

    /// <summary>Gets a value indicating whether a next contact is planned.</summary>
    public bool HasNextContact => NextContactWhen is not null;

    /// <summary>Gets a value indicating whether no next contact is planned, so that the card offers to plan one.</summary>
    public bool HasNoNextContact => NextContactWhen is null;

    /// <summary>Gets a value indicating whether the planned contact has passed, which shows its time in red.</summary>
    public bool IsContactOverdue
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether a change of the next contact waits to be sent.</summary>
    public bool IsContactWaiting
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets when the next contact is planned in the panel at the bottom.</summary>
    public ContactPlan Plan { get; }

    /// <summary>Gets a value indicating whether the panel that plans the next contact is open.</summary>
    public bool IsPlanning
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what the person wrote, if anything.</summary>
    public string? Comment
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasComment));
        }
    }

    /// <summary>Gets a value indicating whether the person wrote something.</summary>
    public bool HasComment => !string.IsNullOrWhiteSpace(Comment);

    /// <summary>Gets the status of the lead, such as New, for its pill.</summary>
    public string Status
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets what the status tells, which gives the color of its pill.</summary>
    public StatusTone StatusTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the manager of the lead, with the reason of a lost one.</summary>
    public string State
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets how many leads the user works on of how many they may, under taking a new one, or <see langword="null"/>.</summary>
    public string? Workload
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the notes of the lead and the entries of its journal, such as a contact planned, the latest first.</summary>
    public IReadOnlyList<string> Notes
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNotes));
        }
    } = [];

    /// <summary>Gets a value indicating whether the lead has notes.</summary>
    public bool HasNotes => Notes.Count > 0;

    /// <summary>Gets or sets the note being written.</summary>
    public string NoteText
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the person has a phone number to call.</summary>
    public bool HasPhone
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                CallCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets a value indicating whether the person has an email address to write to.</summary>
    public bool HasEmail
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                EmailCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets a value indicating whether the lead is new, so that it can be taken on.</summary>
    public bool IsNew
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasMainAction));
        }
    }

    /// <summary>
    /// Gets a value indicating whether the lead is open, new or in progress, so that it can be marked lost and its next
    /// contact planned.
    /// </summary>
    public bool IsOpen
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the lead is lost, so that it can be opened again.</summary>
    public bool IsLost
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasMainAction));
        }
    }

    /// <summary>Gets a value indicating whether the bar at the bottom offers taking the lead on or opening it again.</summary>
    public bool HasMainAction => IsNew || IsLost;

    /// <summary>Gets that the lead is from the device, or why it could not be read or an action failed.</summary>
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

    /// <summary>Gets a value indicating whether an action is being sent.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            TakeCommand.ChangeCanExecute();
            LoseCommand.ChangeCanExecute();
            ReopenCommand.ChangeCanExecute();
            AddNoteCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that calls the person.</summary>
    public Command CallCommand { get; }

    /// <summary>Gets the command that writes an email to the person.</summary>
    public Command EmailCommand { get; }

    /// <summary>Gets the command that takes a new lead on.</summary>
    public Command TakeCommand { get; }

    /// <summary>Gets the command that marks an open lead lost, asking for the reason.</summary>
    public Command LoseCommand { get; }

    /// <summary>Gets the command that opens the lead on the website, to draw up its contract.</summary>
    public Command ContractCommand { get; }

    /// <summary>Gets the command that opens a lost lead again.</summary>
    public Command ReopenCommand { get; }

    /// <summary>Gets the command that writes the note.</summary>
    public Command AddNoteCommand { get; }

    /// <summary>Gets the command that opens the panel that plans the next contact, or changes the planned one.</summary>
    public Command PlanCommand { get; }

    /// <summary>Gets the command that closes the panel without a change.</summary>
    public Command ClosePlanCommand { get; }

    /// <summary>Gets the command that plans the next contact as chosen in the panel.</summary>
    public Command SavePlanCommand { get; }

    /// <summary>Gets the command that records that the person was contacted as planned, then opens the panel for the next.</summary>
    public Command ContactedCommand { get; }

    /// <summary>Gets the command that takes the planned contact back.</summary>
    public Command RemoveContactCommand { get; }

    /// <summary>Gets the command that opens the first earlier lead or student with the same contacts.</summary>
    public Command OpenMatchCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(LeadParameter, out var value) || value is not LeadRequest request)
            return;

        _leadId = request.LeadId;
        Name = request.Name;
    }

    /// <summary>Reads the lead.</summary>
    /// <returns>A task that completes when the page shows it.</returns>
    public async Task LoadAsync()
    {
        try
        {
            var lead = await _leads.ReadAsync(_leadId, CancellationToken.None);
            Show(lead.Value);
            await ShowNextContactAsync();
            Workload = IsNew ? await WorkloadAsync() : null;
            await FindMatchesAsync(lead.IsFromCache);
            Notice = lead.IsFromCache
                ? AppTexts.Format("Leads.Offline", lead.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
    }

    // The leads the user works on of how many they may, which a new one would add to; without a network nothing.
    private async Task<string?> WorkloadAsync()
    {
        try
        {
            var workload = (await _leads.ReadWorkloadAsync(CancellationToken.None)).Value;

            return AppTexts.Format("Leads.MineOf", workload.InProgress ?? 0, workload.Limit ?? 0);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    private static string NoteOf(LeadNoteItem note) =>
        LessonTexts.DetailsOf(
            note.WrittenAtUtc?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture), note.AuthorName, note.Text);

    private static string? ActivityLineOf(LeadActivityItem activity) =>
        LeadTexts.ActivityOf(activity) is { } text
            ? LessonTexts.DetailsOf(
                activity.OccurredAtUtc?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture), activity.ByName, text)
            : null;

    private void Show(LeadDetails lead)
    {
        Name = lead.ContactName ?? string.Empty;
        _phone = string.IsNullOrWhiteSpace(lead.Phone) ? null : lead.Phone;
        _email = string.IsNullOrWhiteSpace(lead.Email) ? null : lead.Email;
        HasPhone = _phone is not null;
        HasEmail = _email is not null;
        Contacts = LessonTexts.DetailsOf(lead.Phone, lead.Email);
        Details = LeadTexts.DetailsOf(lead.SourceName, lead.DesiredCategory, lead.CreatedAtUtc);
        Comment = lead.Comment;
        Advertisement = LeadTexts.AdvertisementOf(lead.Attribution) is { } advertisement
            ? AppTexts.Format("Lead.Advertisement", advertisement)
            : null;
        _nextContactAt = lead.NextContactAtUtc;
        _nextContactNote = lead.NextContactNote;
        var status = LeadTexts.StatusOf(lead.Status);
        Status = string.Concat(status[..1].ToUpper(CultureInfo.CurrentCulture), status[1..]);
        StatusTone = lead.Status switch
        {
            LeadStatus.New => StatusTone.Accent,
            LeadStatus.Converted => StatusTone.Success,
            LeadStatus.Lost => StatusTone.Danger,
            _ => StatusTone.Neutral
        };
        State = LessonTexts.DetailsOf(
            lead.Status == LeadStatus.Lost ? lead.LostReasonName : null,
            lead.Status == LeadStatus.Lost ? lead.LostComment : null,
            lead.ManagerName is { } manager ? AppTexts.Format("Lead.Manager", manager) : AppTexts.Get("Lead.NoManager"));
        var notes = (lead.Notes ?? []).OfType<LeadNoteItem>().Select(note => (At: note.WrittenAtUtc, Text: NoteOf(note)));
        var activities = (lead.Activities ?? []).OfType<LeadActivityItem>()
            .Select(activity => (At: activity.OccurredAtUtc, Text: ActivityLineOf(activity)))
            .Where(entry => entry.Text is not null)
            .Select(entry => (entry.At, Text: entry.Text!));
        Notes = [.. notes.Concat(activities).OrderByDescending(entry => entry.At).Select(entry => entry.Text)];
        IsNew = lead.Status == LeadStatus.New;
        IsOpen = lead.Status is LeadStatus.New or LeadStatus.InProgress;
        IsLost = lead.Status == LeadStatus.Lost;
    }

    // The next contact as the API last told it, with the changes still waiting in the queue applied on top, the latest
    // last, so that a contact planned without a network shows at once.
    private async Task ShowNextContactAsync()
    {
        var at = _nextContactAt;
        var note = _nextContactNote;
        var isWaiting = false;
        foreach (var action in (await _queue.ListAsync(CancellationToken.None)).Where(action => !action.IsRejected))
        {
            switch (action.Action)
            {
                case ScheduleLeadContact planned when planned.LeadId == _leadId:
                    (at, note, isWaiting) = (planned.ContactAtUtc, planned.Note, true);
                    break;
                case MarkLeadContacted contacted when contacted.LeadId == _leadId:
                case RemoveLeadContact removed when removed.LeadId == _leadId:
                    (at, note, isWaiting) = (null, null, true);
                    break;
            }
        }

        var now = _timeProvider.GetUtcNow();
        _nextContactAt = at;
        _nextContactNote = note;
        NextContactWhen = at is { } moment ? LeadTexts.ContactWhenOf(moment, now) : null;
        NextContactNote = at is null ? null : note;
        IsContactOverdue = at < now;
        IsContactWaiting = isWaiting;
    }

    // The earlier leads and students with the same contacts, while the lead is open and the network is there.
    private async Task FindMatchesAsync(bool isOffline)
    {
        MatchText = null;
        _openMatch = null;
        if (!IsOpen || isOffline || (_phone is null && _email is null))
            return;

        try
        {
            var warning = MatchWarning.Of(await _leads.FindMatchesAsync(_phone, _email, _leadId, CancellationToken.None));
            MatchText = warning?.Text;
            _openMatch = warning?.OpenAsync;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The warning is a help, not a step: without it the lead is worked on as usual.
        }
    }

    // The panel opens on the planned contact, or on tomorrow morning, the usual choice, when none is planned.
    private void OpenPlan()
    {
        Plan.Open(_nextContactAt, _nextContactNote);
        if (!Plan.IsSet)
            Plan.Set(Plan.Choices[1].At);

        IsPlanning = true;
    }

    private async Task SavePlanAsync()
    {
        if (Plan.MomentUtc is not { } moment)
            return;

        IsPlanning = false;
        await SubmitAsync(new ScheduleLeadContact(_leadId, moment, Plan.NoteToSend));
    }

    // The contact is done; the panel opens at once for the next one, with nothing planned yet but the usual choice.
    private async Task MarkContactedAsync()
    {
        await SubmitAsync(new MarkLeadContacted(_leadId));
        Plan.Open();
        Plan.Set(Plan.Choices[1].At);
        IsPlanning = true;
    }

    private async Task RemoveContactAsync()
    {
        IsPlanning = false;
        await SubmitAsync(new RemoveLeadContact(_leadId));
    }

    // The change goes through the queue: it is sent at once when the API can be reached, else once it can; the lead is
    // read again either way, and a change still waiting shows on top of it.
    private async Task SubmitAsync(OfflineAction action)
    {
        await _synchronizer.SubmitAsync(action, CancellationToken.None);
        await LoadAsync();
    }

    private async Task OpenContractAsync()
    {
        if (!await _website.OpenAsync(string.Create(CultureInfo.InvariantCulture, $"leads/{_leadId}")))
            Notice = AppTexts.Get("Website.Unavailable");
    }

    // Sends an action, then reads the lead again; a failure is shown on the page.
    private async Task RunAsync(Func<Task<bool>> action)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        try
        {
            if (await action())
                await LoadAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Notice = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // The API makes a manager who takes on a lead without a manager its manager, within their limit of leads in progress.
    private async Task<bool> TakeAsync()
    {
        await _leads.StartAsync(_leadId, CancellationToken.None);

        return true;
    }

    private async Task<bool> LoseAsync()
    {
        // The reason comes from the school's list, so that the statistics of losses count alike reasons together; a
        // comment may say more.
        var reasons = (await _leads.ReadOptionsAsync(SchoolList.LostReasons, CancellationToken.None)).Value
            .Where(option => option.IsHidden != true && option.Id is not null)
            .ToList();
        var chosen = await Shell.Current.DisplayActionSheetAsync(
            AppTexts.Get("Lead.LostReason"),
            AppTexts.Get("Common.Cancel"),
            null,
            [.. reasons.Select(option => option.Name ?? string.Empty)]);
        var reason = reasons.FirstOrDefault(option => option.Name == chosen);
        if (reason?.Id is not { } reasonId)
            return false;

        var comment = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Lead.LostTitle"),
            AppTexts.Get("Lead.LostComment"),
            AppTexts.Get("Lead.MarkLost"),
            AppTexts.Get("Common.Cancel"),
            maxLength: 500);
        if (comment is null)
            return false;

        await _leads.MarkLostAsync(_leadId, reasonId, string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(), CancellationToken.None);

        return true;
    }

    private async Task<bool> ReopenAsync()
    {
        await _leads.ReopenAsync(_leadId, CancellationToken.None);

        return true;
    }

    private async Task<bool> AddNoteAsync()
    {
        var text = NoteText.Trim();
        if (text.Length == 0)
            return false;

        await _leads.AddNoteAsync(_leadId, text, CancellationToken.None);
        NoteText = string.Empty;

        return true;
    }

    private async Task CallAsync()
    {
        if (_phone is { } phone && !await PhoneCalls.CallAsync(phone))
            Notice = AppTexts.Format("Student.PhoneCopied", phone);
    }

    private async Task EmailAsync()
    {
        if (_email is { } email && !await Launcher.Default.TryOpenAsync(new Uri("mailto:" + email)))
        {
            await Clipboard.Default.SetTextAsync(email);
            Notice = AppTexts.Format("Lead.EmailCopied", email);
        }
    }
}
