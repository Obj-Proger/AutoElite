using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>A day of the typical week with the starts of its windows, one of which can be added at a time.</summary>
public sealed class TypicalDay : ViewModel
{
    private readonly TypicalWeekViewModel _week;
    private List<TimeSpan> _starts = [];

    /// <summary>Initializes a new instance of the <see cref="TypicalDay"/> class.</summary>
    /// <param name="day">The day of the week.</param>
    /// <param name="week">The week the day belongs to.</param>
    internal TypicalDay(DayOfWeekObject day, TypicalWeekViewModel week)
    {
        Day = day;
        _week = week;
        Name = CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(Enum.Parse<DayOfWeek>(day.ToString()));
        AddText = AppTexts.Format("TypicalWeek.AddTo", Name);
        CopyText = AppTexts.Format("TypicalWeek.CopyOf", Name);
        StartAddingCommand = new Command(() =>
        {
            NewStart = _week.NextStart(_starts);
            IsAdding = !IsAdding;
        });
        AddCommand = new Command(Add);
        CopyCommand = new Command(async () => await _week.CopyAsync(this));
    }

    /// <summary>Gets the day of the week.</summary>
    public DayOfWeekObject Day { get; }

    /// <summary>Gets the name of the day.</summary>
    public string Name { get; }

    /// <summary>Gets what the button that adds a time does, for a screen reader.</summary>
    public string AddText { get; }

    /// <summary>Gets what the button that copies the day does, for a screen reader.</summary>
    public string CopyText { get; }

    /// <summary>Gets the windows of the day, each removed by pressing it.</summary>
    public IReadOnlyList<ChoiceEntry> Times
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(IsDayOff));
            OnPropertyChanged(nameof(HasTimes));
        }
    } = [];

    /// <summary>Gets a value indicating whether the day has windows.</summary>
    public bool HasTimes => Times.Count > 0;

    /// <summary>Gets a value indicating whether the day has no windows and none is being added.</summary>
    public bool IsDayOff => Times.Count == 0 && !IsAdding;

    /// <summary>Gets a value indicating whether a time is being added.</summary>
    public bool IsAdding
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(IsDayOff));
        }
    }

    /// <summary>Gets or sets the time being added.</summary>
    public TimeSpan NewStart
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that shows or hides the field of a new time.</summary>
    public Command StartAddingCommand { get; }

    /// <summary>Gets the command that adds the time.</summary>
    public Command AddCommand { get; }

    /// <summary>Gets the command that copies the windows into other days.</summary>
    public Command CopyCommand { get; }

    /// <summary>Gets the starts of the windows, the earliest first.</summary>
    internal IReadOnlyList<TimeSpan> Starts => _starts;

    /// <summary>Replaces the windows of the day.</summary>
    /// <param name="starts">The starts of the windows.</param>
    internal void Show(IEnumerable<TimeSpan> starts)
    {
        _starts = [.. starts.Order()];
        Times =
        [
            .. _starts.Select(start => new ChoiceEntry
            {
                Name = TimeOnly.FromTimeSpan(start).ToString("t", CultureInfo.CurrentCulture),
                ChooseCommand = new Command(() => Remove(start))
            })
        ];
    }

    private void Add()
    {
        if (!_week.Fits(_starts, NewStart))
            return;

        Show(_starts.Append(NewStart).ToList());
        IsAdding = false;
        _week.Preview();
    }

    private void Remove(TimeSpan start)
    {
        Show(_starts.Where(other => other != start).ToList());
        _week.Preview();
    }
}
