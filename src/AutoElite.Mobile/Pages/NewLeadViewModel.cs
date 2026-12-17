using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A lead that a manager records while the person is still on the phone or at the desk: the name, the phone number as
/// it is dictated, an email address if the person prefers it, where they came from, the licence category they want if
/// they know it, what they asked and when to contact them next. While the phone number or the email address is typed, the
/// earlier leads and the students with the same one are looked up, and a warning names them, with the first to open and,
/// when it is a lost lead, to take back into work in place of a new one. The sources are the ones the school offers, in
/// its order, as last read; the lead goes to the manager, who takes it on at once, and its page opens in place of this
/// one. Recording needs the network.
/// </summary>
public sealed class NewLeadViewModel : ViewModel
{
    private static readonly LicenseCategory[] _categories = Enum.GetValues<LicenseCategory>();

    // How long the typing pauses before the contacts are looked up.
    private static readonly TimeSpan _lookUpPause = TimeSpan.FromMilliseconds(600);

    private readonly LeadBook _leads;
    // Counts the changes of the contacts, so that a look-up started before a later change is dropped.
    private int _lookUps;
    private MatchWarning? _match;

    /// <summary>Initializes a new instance of the <see cref="NewLeadViewModel"/> class.</summary>
    /// <param name="leads">The leads of the school.</param>
    /// <param name="timeProvider">The clock, for the next contact.</param>
    public NewLeadViewModel(LeadBook leads, TimeProvider timeProvider)
    {
        _leads = leads;
        Plan = new ContactPlan(timeProvider);
        Plan.Open();
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
        OpenMatchCommand = new Command(async () => await (_match?.OpenAsync() ?? Task.CompletedTask));
        ReopenMatchCommand = new Command(async () => await ReopenMatchAsync(), () => !IsBusy);
    }

    /// <summary>Gets or sets the name the person gave.</summary>
    public string Name
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the phone number as typed; a pause in the typing looks it up.</summary>
    public string Phone
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                LookUpSoon();
        }
    } = string.Empty;

    /// <summary>Gets or sets the email address, if the person gave one; a pause in the typing looks it up.</summary>
    public string Email
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
                LookUpSoon();
        }
    } = string.Empty;

    /// <summary>Gets the warning that the person may have come before, or <see langword="null"/>.</summary>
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

    /// <summary>Gets a value indicating whether the first match is a lost lead, which can be taken back into work.</summary>
    public bool CanReopenMatch
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets when to contact the person next, if planned.</summary>
    public ContactPlan Plan { get; }

    // The sources the school offers for new leads, as the picker lists them.
    private IReadOnlyList<ListItemOption> _sources = [];

    /// <summary>Gets the names of the sources a lead may come from, in the language of the user.</summary>
    public IReadOnlyList<string> Sources
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets or sets the position of the source chosen; none is chosen until the manager asks where the person came from.</summary>
    public int SourceIndex
    {
        get;
        set => SetProperty(ref field, value);
    } = -1;

    /// <summary>Gets the licence categories, after the choice that the person does not know yet.</summary>
    public IReadOnlyList<string> Categories { get; } =
        [AppTexts.Get("NewLead.AnyCategory"), .. _categories.Select(CategoryNames.Of)];

    /// <summary>Gets or sets the position of the category chosen; the first one leaves it open.</summary>
    public int CategoryIndex
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets what the person asked, such as when to call back.</summary>
    public string Comment
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the lead cannot be recorded.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the lead is being recorded.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            SaveCommand.ChangeCanExecute();
            ReopenMatchCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that records the lead and opens it.</summary>
    public Command SaveCommand { get; }

    /// <summary>Gets the command that opens the first earlier lead or student with the same contacts.</summary>
    public Command OpenMatchCommand { get; }

    /// <summary>Gets the command that takes the lost lead found back into work in place of a new one, and opens it.</summary>
    public Command ReopenMatchCommand { get; }

    /// <summary>Reads the sources the school offers, from the API or, without a network, as last read.</summary>
    /// <returns>A task that completes when the sources are listed.</returns>
    public async Task LoadAsync()
    {
        if (_sources.Count > 0)
            return;

        try
        {
            var options = await _leads.ReadOptionsAsync(SchoolList.LeadSources, CancellationToken.None);
            _sources = [.. options.Value.Where(option => option.IsHidden != true)];
            Sources = [.. _sources.Select(option => option.Name ?? string.Empty)];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    private static string? Optional(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private async Task SaveAsync()
    {
        var phone = PhoneNumbers.Normalize(Phone);
        var email = Optional(Email);
        if (string.IsNullOrWhiteSpace(Name))
        {
            Message = AppTexts.Get("NewLead.NoName");

            return;
        }

        if (phone.Length == 0 && email is null)
        {
            Message = AppTexts.Get("NewLead.NoContact");

            return;
        }

        if (SourceIndex < 0 || SourceIndex >= _sources.Count || _sources[SourceIndex].Id is not { } sourceId)
        {
            Message = AppTexts.Get("NewLead.NoSource");

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            var name = Name.Trim();
            var leadId = await _leads.CreateAsync(
                new CreateLeadCommand
                {
                    ContactName = name,
                    Phone = phone.Length == 0 ? null : phone,
                    Email = email,
                    SourceId = sourceId,
                    DesiredCategory = CategoryIndex > 0 ? _categories[Math.Min(CategoryIndex - 1, _categories.Length - 1)] : null,
                    Comment = Optional(Comment),
                    NextContactAtUtc = Plan.MomentUtc,
                    NextContactNote = Plan.MomentUtc is null ? null : Plan.NoteToSend
                },
                CancellationToken.None);
            await TakeOnAsync(leadId);
            await Routes.ReplaceAsync(
                Routes.Lead, new Dictionary<string, object> { [LeadViewModel.LeadParameter] = new LeadRequest(leadId, name) });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // The contacts are looked up once the typing pauses; a later change drops the look-up of an earlier one.
    private async void LookUpSoon()
    {
        var lookUp = ++_lookUps;
        await Task.Delay(_lookUpPause);
        if (lookUp == _lookUps)
            await LookUpAsync(lookUp);
    }

    private async Task LookUpAsync(int lookUp)
    {
        var phone = PhoneNumbers.Normalize(Phone);
        var email = Optional(Email);
        MatchWarning? match = null;
        if (phone.Length > 0 || email is not null)
        {
            try
            {
                match = MatchWarning.Of(
                    await _leads.FindMatchesAsync(phone.Length == 0 ? null : phone, email, null, CancellationToken.None));
            }
            catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
            {
                // The warning is a help, not a step: without the network the lead is recorded as usual.
            }
        }

        if (lookUp != _lookUps)
            return;

        _match = match;
        MatchText = match?.Text;
        CanReopenMatch = match?.LostLeadId is not null;
    }

    // The person is the one of a lost lead: that lead goes back into work and opens, and no new one is recorded.
    private async Task ReopenMatchAsync()
    {
        if (_match is not { LostLeadId: { } leadId } match)
            return;

        IsBusy = true;
        try
        {
            await _leads.ReopenAsync(leadId, CancellationToken.None);
            await Routes.ReplaceAsync(
                Routes.Lead,
                new Dictionary<string, object> { [LeadViewModel.LeadParameter] = new LeadRequest(leadId, match.LostLeadName ?? string.Empty) });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // The manager is talking to the person, so the lead is in progress at once; when their limit does not allow another
    // lead, it stays new and its page offers to take it on later.
    private async Task TakeOnAsync(Guid leadId)
    {
        try
        {
            await _leads.StartAsync(leadId, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The lead is recorded; taking it on is left to its page.
        }
    }
}
