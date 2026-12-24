using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The rules of the practice within its section: how much a student books at once and for how long ahead, with whom,
/// what a missed lesson costs, and the waiting list. The ranges are those of the API.
/// </summary>
public sealed partial class PracticeSettingsViewModel
{
    private static readonly InstructorChoice[] _choices =
        [InstructorChoice.OwnFirst, InstructorChoice.OwnUnlessFull, InstructorChoice.OwnOnly];

    private static readonly MissedLessonConsequence[] _consequences =
        [MissedLessonConsequence.BurnHours, MissedLessonConsequence.ChargeService, MissedLessonConsequence.Nothing];

    private List<AdditionalServiceDetails> _services = [];

    /// <summary>Gets how many lessons a student has booked ahead at a time.</summary>
    public SettingValue<string> Active { get; }

    /// <summary>Gets how many hours a student drives a day.</summary>
    public SettingValue<string> PerDay { get; }

    /// <summary>Gets how many hours a student drives a week.</summary>
    public SettingValue<string> PerWeek { get; }

    /// <summary>Gets for how many days ahead the booking is open.</summary>
    public SettingValue<string> Horizon { get; }

    /// <summary>Gets whether only the hours paid for are booked.</summary>
    public SettingValue<bool> OnlyPaid { get; }

    /// <summary>Gets whether a student with an overdue debt does not book.</summary>
    public SettingValue<bool> BlockOnDebt { get; }

    /// <summary>Gets the names of the rules of whom a student books with.</summary>
    public IReadOnlyList<string> ChoiceNames { get; } = [.. _choices.Select(SettingsTexts.InstructorChoiceName)];

    /// <summary>Gets with whom a student books, by its place among the rules.</summary>
    public SettingValue<int> Choice { get; }

    /// <summary>Gets whether students change their instructor themselves.</summary>
    public SettingValue<bool> StudentChanges { get; }

    /// <summary>Gets the names of what a missed lesson costs.</summary>
    public IReadOnlyList<string> MissedNames { get; } = [.. _consequences.Select(SettingsTexts.MissedLessonName)];

    /// <summary>Gets what a missed lesson costs, by its place among the consequences.</summary>
    public SettingValue<int> Missed { get; }

    /// <summary>Gets a value indicating whether a missed lesson is charged, so that its service is chosen.</summary>
    public bool ChargesService => Missed.Value == Array.IndexOf(_consequences, MissedLessonConsequence.ChargeService);

    /// <summary>Gets a value indicating whether the service of a missed lesson is to be chosen and there is one.</summary>
    public bool ChoosesService => ChargesService && _services.Count > 0;

    /// <summary>Gets a value indicating whether a missed lesson is charged but the school sells no fitting service.</summary>
    public bool HasNoServices => ChargesService && _services.Count == 0;

    /// <summary>Gets the names of the services a missed lesson can be charged with.</summary>
    public IReadOnlyList<string> ServiceNames
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the service of a missed lesson, by its place among the services.</summary>
    public SettingValue<int> Service { get; }

    /// <summary>Gets whether the waiting list works.</summary>
    public SettingValue<bool> Waiting { get; }

    /// <summary>Gets for how many minutes a window is held for a student who waits.</summary>
    public SettingValue<string> Hold { get; }

    /// <summary>Gets how many hours before its start a window is shown to everybody at once.</summary>
    public SettingValue<string> OpenToAll { get; }

    private IReadOnlyList<SettingValue<string>> Rules { get; }

    private IReadOnlyList<SettingValue<bool>> Switches { get; }

    // The rules of a school that has changed nothing, the same as the API's defaults.
    private static PracticeRulesDetails StandardRules() => new()
    {
        MaxActiveBookings = 2,
        MaxHoursPerDay = 3,
        MaxHoursPerWeek = 6,
        BookingHorizonDays = 14,
        OnlyPaidHours = false,
        BlockOnOverdueDebt = false,
        InstructorChoice = InstructorChoice.OwnFirst,
        StudentChangesInstructor = true,
        MissedLesson = MissedLessonConsequence.BurnHours,
        WaitingList = true,
        HoldMinutes = 30,
        OpenToAllHours = 3
    };

    private static string TextOf(int? number) => number?.ToString(CultureInfo.CurrentCulture) ?? string.Empty;

    private static int? NumberOf(SettingValue<string> value) =>
        int.TryParse(value.Value, NumberStyles.Integer, CultureInfo.CurrentCulture, out var number) ? number : null;

    private SettingValue<string> Text() => new(string.Empty, text => text, Recount);

    private SettingValue<bool> OnOff() => new(false, SettingsTexts.OnOff, Recount);

    private async Task ReadRulesAsync(CancellationToken cancellationToken)
    {
        var rules = (await _school.ReadPracticeRulesAsync(cancellationToken)).Value;
        // A missed lesson is charged once, so the services sold by the hour do not fit.
        _services =
        [
            .. (await _school.ReadServicesAsync(cancellationToken)).Where(service =>
                service.Id == rules.MissedLessonServiceId || (service.IsHidden != true && service.Unit != ServiceUnit.Hour))
        ];
        ServiceNames = [.. _services.Select(service => service.Name ?? string.Empty)];
        Put(rules, (value, saved) => value.Reset(saved), (value, saved) => value.Reset(saved), (value, saved) => value.Reset(saved));
        TellMissed();
    }

    private void PutStandardRules() => Put(
        StandardRules(), (value, saved) => value.Value = saved, (value, saved) => value.Value = saved, (value, saved) => value.Value = saved);

    private void Put(
        PracticeRulesDetails rules,
        Action<SettingValue<string>, string> text,
        Action<SettingValue<bool>, bool> isOn,
        Action<SettingValue<int>, int> place)
    {
        text(Active, TextOf(rules.MaxActiveBookings));
        text(PerDay, TextOf(rules.MaxHoursPerDay));
        text(PerWeek, TextOf(rules.MaxHoursPerWeek));
        text(Horizon, TextOf(rules.BookingHorizonDays));
        text(Hold, TextOf(rules.HoldMinutes));
        text(OpenToAll, TextOf(rules.OpenToAllHours));
        isOn(OnlyPaid, rules.OnlyPaidHours == true);
        isOn(BlockOnDebt, rules.BlockOnOverdueDebt == true);
        isOn(StudentChanges, rules.StudentChangesInstructor == true);
        isOn(Waiting, rules.WaitingList == true);
        place(Choice, Math.Max(0, Array.IndexOf(_choices, rules.InstructorChoice ?? InstructorChoice.OwnFirst)));
        place(Missed, Math.Max(0, Array.IndexOf(_consequences, rules.MissedLesson ?? MissedLessonConsequence.BurnHours)));
        place(Service, _services.FindIndex(service => service.Id == rules.MissedLessonServiceId));
    }

    private int CountRules() =>
        Rules.Count(value => value.IsChanged) + Switches.Count(value => value.IsChanged) + (Choice.IsChanged ? 1 : 0)
            + (Missed.IsChanged ? 1 : 0) + (ChargesService && Service.IsChanged ? 1 : 0);

    private void CancelRules()
    {
        foreach (var rule in Rules)
            rule.Cancel();

        foreach (var rule in Switches)
            rule.Cancel();

        Choice.Cancel();
        Missed.Cancel();
        Service.Cancel();
    }

    // The first rule out of its range, as the API sets the ranges.
    private string? ValidateRules()
    {
        if (NumberOf(Active) is not (>= 1 and <= 20))
            return AppTexts.Get("Settings.ActiveRange");

        if (NumberOf(PerDay) is not (>= 1 and <= 12))
            return AppTexts.Get("Settings.DayRange");

        if (NumberOf(PerWeek) is not (>= 1 and <= 60) || NumberOf(PerWeek) < NumberOf(PerDay))
            return AppTexts.Get("Settings.WeekRange");

        if (NumberOf(Horizon) is not (>= 1 and <= 90))
            return AppTexts.Get("Settings.HorizonRange");

        if (ChargesService && (Service.Value < 0 || Service.Value >= _services.Count))
            return AppTexts.Get("Settings.MissingService");

        if (NumberOf(Hold) is not (>= 5 and <= 240))
            return AppTexts.Get("Settings.HoldRange");

        return NumberOf(OpenToAll) is not (>= 0 and <= 48) ? AppTexts.Get("Settings.OpenToAllRange") : null;
    }

    // A service belongs to the rules only while a missed lesson is charged.
    private PracticeRulesDetails ChosenRules() => new()
    {
        MaxActiveBookings = NumberOf(Active),
        MaxHoursPerDay = NumberOf(PerDay),
        MaxHoursPerWeek = NumberOf(PerWeek),
        BookingHorizonDays = NumberOf(Horizon),
        OnlyPaidHours = OnlyPaid.Value,
        BlockOnOverdueDebt = BlockOnDebt.Value,
        InstructorChoice = _choices[Math.Max(0, Choice.Value)],
        StudentChangesInstructor = StudentChanges.Value,
        MissedLesson = _consequences[Math.Max(0, Missed.Value)],
        MissedLessonServiceId = ChoosesService ? _services[Service.Value].Id : null,
        WaitingList = Waiting.Value,
        HoldMinutes = NumberOf(Hold),
        OpenToAllHours = NumberOf(OpenToAll)
    };

    private void RecountMissed()
    {
        TellMissed();
        Recount();
    }

    private void TellMissed()
    {
        OnPropertyChanged(nameof(ChargesService));
        OnPropertyChanged(nameof(ChoosesService));
        OnPropertyChanged(nameof(HasNoServices));
    }
}
