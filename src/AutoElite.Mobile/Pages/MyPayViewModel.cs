using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The state of the page with the hours of the user for a month and, when the school shows it, what they are paid, with the
/// lessons that are not marked yet and so not counted.
/// </summary>
public sealed class MyPayViewModel : ViewModel
{
    private readonly OwnWork _work;
    private readonly DateOnly _last;
    private DateOnly _month;

    /// <summary>Initializes a new instance of the <see cref="MyPayViewModel"/> class.</summary>
    /// <param name="work">The own work of the user.</param>
    /// <param name="timeProvider">The clock.</param>
    public MyPayViewModel(OwnWork work, TimeProvider timeProvider)
    {
        _work = work;
        var today = timeProvider.Today();
        _last = _month = new DateOnly(today.Year, today.Month, 1);
        PreviousCommand = new Command(async () => await ShowAsync(_month.AddMonths(-1)));
        NextCommand = new Command(async () => await ShowAsync(_month.AddMonths(1)), () => _month < _last);
        MarkCommand = new Command(async () => await Routes.GoToAsync(Routes.Schedule));
    }

    /// <summary>Gets the name of the month.</summary>
    public string Month => DayTexts.Month(_month);

    /// <summary>Gets a value indicating whether a later month can be shown.</summary>
    public bool HasNext => _month < _last;

    /// <summary>Gets what the user is paid for the month, or <see langword="null"/> when the school does not show it.</summary>
    public string? Total
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasTotal));
        }
    }

    /// <summary>Gets a value indicating whether the pay is shown.</summary>
    public bool HasTotal => Total is not null;

    /// <summary>Gets whether the month is closed, so that its amounts no longer change.</summary>
    public string? State
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the lines of the month.</summary>
    public IReadOnlyList<PayLineEntry> Lines
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasLines));
        }
    } = [];

    /// <summary>Gets a value indicating whether the month has lines.</summary>
    public bool HasLines => Lines.Count > 0;

    /// <summary>Gets that nothing has been counted for the month, or <see langword="null"/>.</summary>
    public string? EmptyText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets how many past lessons are not marked, or <see langword="null"/>.</summary>
    public string? Unmarked
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasUnmarked));
        }
    }

    /// <summary>Gets a value indicating whether there are lessons to mark.</summary>
    public bool HasUnmarked => Unmarked is not null;

    /// <summary>Gets why the month is not shown as it is now, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that shows the month before.</summary>
    public Command PreviousCommand { get; }

    /// <summary>Gets the command that shows the month after.</summary>
    public Command NextCommand { get; }

    /// <summary>Gets the command that opens the schedule to mark the lessons.</summary>
    public Command MarkCommand { get; }

    /// <summary>Reads the month.</summary>
    /// <returns>A task that completes when the month is shown.</returns>
    public async Task LoadAsync()
    {
        var month = _month;
        try
        {
            var pay = await _work.ReadPayAsync(month, CancellationToken.None);
            if (month != _month)
                return;

            Show(pay.Value);
            Notice = pay.IsFromCache
                ? AppTexts.Format("Fleet.Offline", pay.SavedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            if (month == _month)
                Notice = ProblemTexts.Of(exception);
        }
    }

    private async Task ShowAsync(DateOnly month)
    {
        _month = month > _last ? _last : month;
        (Total, State, Unmarked, EmptyText, Notice) = (null, null, null, null, null);
        Lines = [];
        OnPropertyChanged(nameof(Month));
        OnPropertyChanged(nameof(HasNext));
        NextCommand.ChangeCanExecute();
        await LoadAsync();
    }

    private void Show(MyPay pay)
    {
        var sheet = pay.Sheet ?? new PaySheet();
        Total = sheet.Total is { } total ? ContractsViewModel.MoneyOf(total, pay.Currency) : null;
        State = pay.ClosedAtUtc is null ? AppTexts.Get("Salary.Open") : AppTexts.Get("Salary.Closed");
        Lines = sheet.Total is null ? HoursOf(sheet) : [.. (sheet.Lines ?? []).Select((line, index) => new PayLineEntry(
            PayTexts.NameOf(line), PayTexts.DetailsOf(line, pay.Currency), ContractsViewModel.MoneyOf(line.Amount, pay.Currency), index > 0))];
        EmptyText = Lines.Count == 0 ? AppTexts.Get("Salary.Nothing") : null;
        Unmarked = sheet.UnmarkedLessons is > 0 and var count ? AppTexts.Format("Salary.Unmarked", AppCounts.Lessons(count)) : null;
    }

    private static IReadOnlyList<PayLineEntry> HoursOf(PaySheet sheet)
    {
        (PayLineKind Kind, double? Hours)[] parts =
        [
            (PayLineKind.Driving, sheet.DrivingHours),
            (PayLineKind.Theory, sheet.TheoryHours),
            (PayLineKind.Exam, sheet.ExamHours),
            (PayLineKind.Burnt, sheet.BurntHours)
        ];

        return
        [
            .. parts.Where(part => part.Hours > 0)
                .Select((part, index) => new PayLineEntry(PayTexts.WorkName(part.Kind), null, PayTexts.HoursOf(part.Hours, part.Kind), index > 0))
        ];
    }
}
