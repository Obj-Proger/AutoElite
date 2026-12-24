using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>A driving skill of a student with its latest grade, and whether the student sees it.</summary>
public sealed class SkillEntry : ViewModel
{
    /// <summary>Gets the skill.</summary>
    public required Guid SkillId { get; init; }

    /// <summary>Gets the name of the skill.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the latest grade, or a dash before the first one.</summary>
    public required string Grade { get; init; }

    /// <summary>Gets the grades before the latest one, the earliest first, or <see langword="null"/> without them.</summary>
    public string? Earlier { get; init; }

    /// <summary>Gets a value indicating whether there are earlier grades.</summary>
    public bool HasEarlier => Earlier is not null;

    /// <summary>Gets the command that opens the skill for the student or closes it, for the instructor.</summary>
    public Command? ToggleCommand { get; init; }

    /// <summary>Gets or sets a value indicating whether the student sees the grades of the skill.</summary>
    public bool IsOpen
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(Icon));
            OnPropertyChanged(nameof(ToggleText));
        }
    }

    /// <summary>Gets the icon of the button: an eye for an open skill, a lock for a closed one.</summary>
    public string Icon => IsOpen ? "eye" : "lock";

    /// <summary>Gets what the button does, for a screen reader.</summary>
    public string ToggleText => IsOpen ? AppTexts.Format("Skills.Close", Name) : AppTexts.Format("Skills.Open", Name);

    /// <summary>Makes the entries of the skills a student sees and has grades of.</summary>
    /// <param name="skills">The skills of the contract.</param>
    /// <returns>The entries in the order of the school.</returns>
    public static IReadOnlyList<SkillEntry> GradedOf(IEnumerable<SkillProgressItem> skills) =>
    [
        .. (skills ?? []).Where(skill => skill is { SkillId: not null, IsOpen: true, Grades.Count: > 0 }).Select(skill => Of(skill))
    ];

    /// <summary>Makes the entry of a skill.</summary>
    /// <param name="skill">The skill with its grades.</param>
    /// <param name="toggle">Opens or closes the skill for the student, or <see langword="null"/> when only shown.</param>
    /// <returns>The entry.</returns>
    public static SkillEntry Of(SkillProgressItem skill, Func<SkillEntry, Task>? toggle = null)
    {
        ArgumentNullException.ThrowIfNull(skill);
        List<string> grades =
        [
            .. (skill.Grades ?? []).Where(grade => grade?.Grade is not null)
                .OrderBy(grade => grade!.LessonStartUtc)
                .Select(grade => grade!.Grade!.Value.ToString(CultureInfo.CurrentCulture))
        ];
        SkillEntry? entry = null;
        entry = new SkillEntry
        {
            SkillId = skill.SkillId ?? Guid.Empty,
            Name = skill.Name ?? string.Empty,
            Grade = grades.Count == 0 ? "–" : grades[^1],
            Earlier = grades.Count > 1 ? string.Join(" · ", grades.SkipLast(1).TakeLast(5)) : null,
            IsOpen = skill.IsOpen == true,
            ToggleCommand = toggle is null ? null : new Command(async () => await toggle(entry!))
        };

        return entry;
    }
}
