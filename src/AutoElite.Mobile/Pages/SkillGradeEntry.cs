using System.Globalization;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A driving skill on the completion page, which the instructor grades from 1 to 5 or leaves ungraded, and opens to the
/// student or keeps from them.
/// </summary>
public sealed class SkillGradeEntry : ViewModel
{
    /// <summary>Initializes a new instance of the <see cref="SkillGradeEntry"/> class.</summary>
    public SkillGradeEntry()
    {
        Marks = [.. Enumerable.Range(1, 5).Select(value => new SkillMark(this, value))];
        ToggleCommand = new Command(() => IsOpen = !IsOpen);
    }

    /// <summary>Gets the skill.</summary>
    public required Guid SkillId { get; init; }

    /// <summary>Gets the name of the skill, as the school calls it.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the grades to choose from.</summary>
    public IReadOnlyList<SkillMark> Marks { get; }

    /// <summary>Gets the command that opens the skill to the student or closes it.</summary>
    public Command ToggleCommand { get; }

    /// <summary>Gets or sets the grade, or 0 when the skill is not graded.</summary>
    public int Grade
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
                return;

            foreach (var mark in Marks)
                mark.Show();
        }
    }

    /// <summary>Gets or sets a value indicating whether the student sees the grades of the skill.</summary>
    public bool IsOpen
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(AccessIcon));
            OnPropertyChanged(nameof(AccessText));
        }
    }

    /// <summary>Gets the icon of the access: an eye for an open skill, a lock for a closed one.</summary>
    public string AccessIcon => IsOpen ? "eye" : "lock";

    /// <summary>Gets what pressing the icon does, for a screen reader.</summary>
    public string AccessText => IsOpen ? AppTexts.Format("Skills.Close", Name) : AppTexts.Format("Skills.Open", Name);
}

/// <summary>A grade of a skill to press; pressing the chosen one again takes it back.</summary>
public sealed class SkillMark : ViewModel
{
    private readonly SkillGradeEntry _skill;

    /// <summary>Initializes a new instance of the <see cref="SkillMark"/> class.</summary>
    /// <param name="skill">The skill.</param>
    /// <param name="value">The grade, from 1 to 5.</param>
    internal SkillMark(SkillGradeEntry skill, int value)
    {
        _skill = skill;
        Value = value;
        Text = value.ToString(CultureInfo.CurrentCulture);
        ChooseCommand = new Command(() => _skill.Grade = IsChosen ? 0 : Value);
    }

    /// <summary>Gets the grade.</summary>
    public int Value { get; }

    /// <summary>Gets the grade as text.</summary>
    public string Text { get; }

    /// <summary>Gets a value indicating whether the grade is chosen.</summary>
    public bool IsChosen => _skill.Grade == Value;

    /// <summary>Gets the command that chooses the grade or takes it back.</summary>
    public Command ChooseCommand { get; }

    /// <summary>Tells the page that the choice has changed.</summary>
    internal void Show() => OnPropertyChanged(nameof(IsChosen));
}
