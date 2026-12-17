using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// When the person of a lead is to be contacted next and what about, as a manager plans it: a quick choice, such as in
/// two hours or tomorrow morning, or a date and a time of their own, in the time of the device, with a note. A new lead
/// may have no contact planned; a planned one can be taken back.
/// </summary>
public sealed class ContactPlan : ViewModel
{
    // The hour of the morning choices, when the office is open.
    private const int MorningHour = 10;

    // «In two hours» is rounded up to a quarter of an hour.
    private const int QuarterMinutes = 15;

    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a new instance of the <see cref="ContactPlan"/> class, with no contact planned.</summary>
    /// <param name="timeProvider">The clock, whose time zone is that of the device.</param>
    public ContactPlan(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        _timeProvider = timeProvider;
        Choices = [];
        ClearCommand = new Command(Clear);
        Date = timeProvider.GetLocalNow().Date;
        Time = TimeSpan.FromHours(MorningHour);
        IsSet = false;
    }

    /// <summary>Gets the quick choices, made anew each time the plan is opened, so that «in two hours» counts from now.</summary>
    public IReadOnlyList<ContactChoice> Choices
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets the date of the contact, in the time of the device; choosing one plans the contact.</summary>
    public DateTime Date
    {
        get;
        set
        {
            if (!SetProperty(ref field, value.Date))
                return;

            IsSet = true;
            Changed();
        }
    }

    /// <summary>Gets or sets the time of day of the contact; choosing one plans the contact.</summary>
    public TimeSpan Time
    {
        get;
        set
        {
            if (!SetProperty(ref field, new TimeSpan(value.Hours, value.Minutes, 0)))
                return;

            IsSet = true;
            Changed();
        }
    }

    /// <summary>Gets the earliest date that can be chosen: today.</summary>
    public DateTime Today => _timeProvider.GetLocalNow().Date;

    /// <summary>Gets or sets what the contact is about, if anything.</summary>
    public string Note
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether a contact is planned, by a quick choice or by its date and time.</summary>
    public bool IsSet
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that takes the planned contact back, so that none is planned.</summary>
    public Command ClearCommand { get; }

    /// <summary>
    /// Gets the moment of the contact, or <see langword="null"/> when none is planned; a time the clocks skip, when
    /// summer time starts, is moved an hour later as the time zone of the device has it.
    /// </summary>
    public DateTimeOffset? MomentUtc
    {
        get
        {
            if (!IsSet)
                return null;

            var local = DateTime.SpecifyKind(Date + Time, DateTimeKind.Unspecified);
            var zone = _timeProvider.LocalTimeZone;
            if (zone.IsInvalidTime(local))
                local = local.AddHours(1);

            return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
        }
    }

    /// <summary>Gets the note to send: <see langword="null"/> when it is blank.</summary>
    public string? NoteToSend => string.IsNullOrWhiteSpace(Note) ? null : Note.Trim();

    /// <summary>Opens the plan with the quick choices from now, at a moment already planned or with none.</summary>
    /// <param name="planned">The moment planned, if any.</param>
    /// <param name="note">The note of the planned contact, if any.</param>
    public void Open(DateTimeOffset? planned = null, string? note = null)
    {
        var now = _timeProvider.GetLocalNow().DateTime;
        var soon = now.AddHours(2);
        var morning = now.Date.AddHours(MorningHour);
        Choices =
        [
            Choice(
                AppTexts.Get("NextContact.InTwoHours"),
                soon.Date.AddMinutes(Math.Ceiling(soon.TimeOfDay.TotalMinutes / QuarterMinutes) * QuarterMinutes)),
            Choice(AppTexts.Get("NextContact.TomorrowMorning"), morning.AddDays(1)),
            Choice(AppTexts.Get("NextContact.InThreeDays"), morning.AddDays(3)),
            Choice(AppTexts.Get("NextContact.InAWeek"), morning.AddDays(7))
        ];
        OnPropertyChanged(nameof(Today));
        Note = note ?? string.Empty;
        if (planned is { } moment)
        {
            Set(TimeZoneInfo.ConvertTime(moment, _timeProvider.LocalTimeZone).DateTime);
        }
        else
        {
            IsSet = false;
            Changed();
        }
    }

    /// <summary>Plans the contact at a local time.</summary>
    /// <param name="at">The local time.</param>
    public void Set(DateTime at)
    {
        Date = at.Date;
        Time = at.TimeOfDay;
        IsSet = true;
        Changed();
    }

    /// <summary>Takes the planned contact back, with its note.</summary>
    public void Clear()
    {
        IsSet = false;
        Note = string.Empty;
        Changed();
    }

    private ContactChoice Choice(string name, DateTime at) =>
        new() { Name = name, At = at, ChooseCommand = new Command(() => Set(at)) };

    // A date or a time chosen in the pickers plans the contact; the choice that matches it is marked.
    private void Changed()
    {
        foreach (var choice in Choices)
            choice.IsChosen = IsSet && choice.At == Date + Time;

        OnPropertyChanged(nameof(MomentUtc));
    }
}
