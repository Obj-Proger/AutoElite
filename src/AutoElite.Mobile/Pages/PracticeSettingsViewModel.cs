using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The practice, a section of the settings of the school: the rules of booking, until when a student may cancel a driving lesson, when the
/// participants of a lesson are reminded, how many recent grades the quality of an instructor is judged by, and which
/// rating of a lesson alerts the managers. The standard values come back with one command and are saved like any change.
/// </summary>
public sealed partial class PracticeSettingsViewModel : SettingsSectionViewModel
{
    /// <summary>How many reminders a lesson may have.</summary>
    public const int MaxReminders = 3;

    // The standard values: a day's notice, reminders a day and two hours before, ten lessons, two stars or lower.
    private const int StandardNotice = 1440;
    private const int StandardWindow = 10;
    private const int StandardLowRating = 2;
    private const int MinWindow = 1;
    private const int MaxWindow = 50;
    private const int MaxLowRating = 4;
    private static readonly int[] _standardReminders = [1440, 120];

    private readonly SchoolAdministration _school;
    private IReadOnlyList<int> _notices = SettingsTexts.NoticeChoices;
    private IReadOnlyList<int> _reminders = SettingsTexts.ReminderChoices;

    /// <summary>Initializes a new instance of the <see cref="PracticeSettingsViewModel"/> class.</summary>
    /// <param name="school">The settings of the school.</param>
    public PracticeSettingsViewModel(SchoolAdministration school)
    {
        _school = school;
        LowRatingChoices = [.. Enumerable.Range(1, MaxLowRating).Select(grade => AppTexts.Format("Settings.LowRatingValue", grade))];
        Notice = new SettingValue<int>(0, index => NameOf(NoticeChoices, index), Recount);
        Reminders = [.. Enumerable.Range(0, MaxReminders).Select(_ => new SettingValue<int>(0, index => NameOf(ReminderChoices, index), Recount))];
        Window = new SettingValue<string>(string.Empty, text => text, Recount);
        LowRating = new SettingValue<int>(0, index => NameOf(LowRatingChoices, index), Recount);
        StandardCommand = new Command(PutStandard);
        Rules =
        [
            Active = Text(), PerDay = Text(), PerWeek = Text(), Horizon = Text(), Hold = Text(), OpenToAll = Text()
        ];
        Switches = [OnlyPaid = OnOff(), BlockOnDebt = OnOff(), StudentChanges = OnOff(), Waiting = OnOff()];
        Choice = new SettingValue<int>(0, index => NameOf(ChoiceNames, index), Recount);
        Missed = new SettingValue<int>(0, index => NameOf(MissedNames, index), RecountMissed);
        Service = new SettingValue<int>(-1, index => NameOf(ServiceNames, index), Recount);
    }

    /// <summary>Gets the choices of the cancellation notice, in words.</summary>
    public IReadOnlyList<string> NoticeChoices
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the cancellation notice, by its position among <see cref="NoticeChoices"/>.</summary>
    public SettingValue<int> Notice { get; }

    /// <summary>Gets the choices of a reminder in words, a dash for none first.</summary>
    public IReadOnlyList<string> ReminderChoices
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the reminders, each by its position among <see cref="ReminderChoices"/>; none at 0.</summary>
    public IReadOnlyList<SettingValue<int>> Reminders { get; }

    /// <summary>Gets how many recent lessons the quality of an instructor is judged by, as typed.</summary>
    public SettingValue<string> Window { get; }

    /// <summary>Gets the choices of the low rating, in words.</summary>
    public IReadOnlyList<string> LowRatingChoices { get; }

    /// <summary>Gets the low rating, by its position among <see cref="LowRatingChoices"/>: one star at 0.</summary>
    public SettingValue<int> LowRating { get; }

    /// <summary>Gets a value indicating whether a reminder is changed, which marks the row of the reminders.</summary>
    public bool AreRemindersChanged => Reminders.Any(reminder => reminder.IsChanged);

    /// <summary>Gets what the reminders were, such as «Изменено, было: за 24 ч, за 2 ч».</summary>
    public string RemindersWas => AppTexts.Format("Settings.Was", RemindersText(Reminders.Select(reminder => reminder.Saved)));

    /// <summary>Gets the command that puts the standard values in place of the chosen ones.</summary>
    public Command StandardCommand { get; }

    /// <inheritdoc />
    protected override async Task<DateTimeOffset?> ReadAsync(CancellationToken cancellationToken)
    {
        var settings = await _school.ReadSettingsAsync(cancellationToken);
        var saved = settings.Value;
        var notice = saved.StudentCancellationNoticeMinutes ?? StandardNotice;
        var reminders = (saved.LessonReminderLeadTimeMinutes ?? []).OfType<int>().Take(MaxReminders).ToList();
        _notices = SettingsTexts.WithCurrent(SettingsTexts.NoticeChoices, notice);
        _reminders = reminders.Aggregate(SettingsTexts.ReminderChoices, SettingsTexts.WithCurrent);
        NoticeChoices = [.. _notices.Select(minutes => AppTexts.Format("Settings.NoticeValue", SettingsTexts.Duration(minutes)))];
        ReminderChoices = ["—", .. _reminders.Select(minutes => AppTexts.Format("Settings.ReminderValue", SettingsTexts.Duration(minutes)))];
        Notice.Reset(_notices.ToList().IndexOf(notice));
        for (var place = 0; place < MaxReminders; place++)
            Reminders[place].Reset(place < reminders.Count ? _reminders.ToList().IndexOf(reminders[place]) + 1 : 0);

        Window.Reset((saved.QualityWindowSize ?? StandardWindow).ToString(CultureInfo.CurrentCulture));
        LowRating.Reset(Math.Clamp((saved.LowRatingThreshold ?? StandardLowRating) - 1, 0, MaxLowRating - 1));

        await ReadRulesAsync(cancellationToken);

        return settings.IsFromCache ? settings.SavedAt : null;
    }

    /// <inheritdoc />
    protected override int CountChanges()
    {
        OnPropertyChanged(nameof(AreRemindersChanged));
        OnPropertyChanged(nameof(RemindersWas));

        return (Notice.IsChanged ? 1 : 0) + (AreRemindersChanged ? 1 : 0) + (Window.IsChanged ? 1 : 0) + (LowRating.IsChanged ? 1 : 0)
            + CountRules();
    }

    /// <inheritdoc />
    protected override void CancelChanges()
    {
        Notice.Cancel();
        foreach (var reminder in Reminders)
            reminder.Cancel();

        Window.Cancel();
        LowRating.Cancel();
        CancelRules();
    }

    /// <inheritdoc />
    protected override string? Validate()
    {
        var chosen = ChosenReminders().ToList();
        if (chosen.Distinct().Count() != chosen.Count)
            return AppTexts.Get("SchoolSettings.RepeatedReminder");

        return WindowSize() is >= MinWindow and <= MaxWindow ? ValidateRules() : AppTexts.Get("SchoolSettings.WindowRange");
    }

    /// <inheritdoc />
    protected override async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (CountRules() > 0)
            await _school.SavePracticeRulesAsync(ChosenRules(), cancellationToken);

        await _school.SavePracticeAsync(
            new UpdatePracticeSettingsCommand
            {
                StudentCancellationNoticeMinutes = _notices[Math.Max(0, Notice.Value)],
                LessonReminderLeadTimeMinutes = [.. ChosenReminders().OrderDescending().Cast<int?>()],
                QualityWindowSize = WindowSize(),
                LowRatingThreshold = LowRating.Value + 1
            },
            cancellationToken);
    }

    private static string NameOf(IReadOnlyList<string> choices, int index) => index >= 0 && index < choices.Count ? choices[index] : "—";

    private IEnumerable<int> ChosenReminders() =>
        Reminders.Where(reminder => reminder.Value > 0 && reminder.Value <= _reminders.Count).Select(reminder => _reminders[reminder.Value - 1]);

    private int? WindowSize() =>
        int.TryParse(Window.Value, NumberStyles.Integer, CultureInfo.CurrentCulture, out var size) ? size : null;

    // Such as «за 24 ч, за 2 ч», or «Не отправляются».
    private string RemindersText(IEnumerable<int> places)
    {
        var names = places.Where(place => place > 0).Select(place => NameOf(ReminderChoices, place)).ToList();

        return names.Count > 0 ? string.Join(", ", names) : AppTexts.Get("Settings.NoReminders");
    }

    // The standard values; the minutes that are not among the choices yet join them.
    private void PutStandard()
    {
        if (!_notices.Contains(StandardNotice) || _standardReminders.Any(minutes => !_reminders.Contains(minutes)))
            return;

        Notice.Value = _notices.ToList().IndexOf(StandardNotice);
        for (var place = 0; place < MaxReminders; place++)
            Reminders[place].Value = place < _standardReminders.Length ? _reminders.ToList().IndexOf(_standardReminders[place]) + 1 : 0;

        Window.Value = StandardWindow.ToString(CultureInfo.CurrentCulture);
        LowRating.Value = StandardLowRating - 1;
        PutStandardRules();
    }
}
