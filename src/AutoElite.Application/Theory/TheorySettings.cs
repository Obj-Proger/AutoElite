using AutoElite.Application.Settings;

namespace AutoElite.Application.Theory;

/// <summary>The school's rules of the theory, as the settings page shows and edits them.</summary>
/// <param name="AcademicHourMinutes">The length of an academic hour, in minutes.</param>
/// <param name="BreakMinutes">The break between the academic hours of a lesson, in minutes.</param>
/// <param name="JoinLeadMinutes">How many minutes before an online lesson students may join it.</param>
/// <param name="SelfStudyCredit">Whether a missed topic can be made up by self-study and a test.</param>
/// <param name="SelfStudyPassPercent">The share of right answers that passes the test, in percent.</param>
/// <param name="GroupMakeUp">Whether a missed topic can be made up with another group, as a guest.</param>
/// <param name="IndividualMakeUp">Whether the instructor can count a missed topic made up individually.</param>
/// <param name="MaterialVisibility">When students see the materials of a topic.</param>
public sealed record TheorySettingsDetails(
    int AcademicHourMinutes,
    int BreakMinutes,
    int JoinLeadMinutes,
    bool SelfStudyCredit,
    int SelfStudyPassPercent,
    bool GroupMakeUp,
    bool IndividualMakeUp,
    MaterialVisibility MaterialVisibility)
{
    /// <summary>Reads the rules of the settings.</summary>
    /// <param name="rules">The rules.</param>
    /// <returns>The details.</returns>
    public static TheorySettingsDetails From(TheoryRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        return new(
            rules.AcademicHourMinutes, rules.BreakMinutes, rules.JoinLeadMinutes, rules.SelfStudyCredit, rules.SelfStudyPassPercent,
            rules.GroupMakeUp, rules.IndividualMakeUp, rules.MaterialVisibility);
    }

    /// <summary>Makes the rules of the details.</summary>
    /// <returns>The rules.</returns>
    public TheoryRules ToRules() =>
        new(AcademicHourMinutes, BreakMinutes, JoinLeadMinutes, SelfStudyCredit, SelfStudyPassPercent, GroupMakeUp, IndividualMakeUp,
            MaterialVisibility);
}

/// <summary>Gets the school's rules of the theory; every signed-in user may read them.</summary>
public sealed record GetTheorySettingsQuery : IQuery<TheorySettingsDetails>;

/// <summary>Handles <see cref="GetTheorySettingsQuery"/>.</summary>
internal sealed class GetTheorySettingsQueryHandler(SchoolSettingsProvider settingsProvider)
    : IQueryHandler<GetTheorySettingsQuery, TheorySettingsDetails>
{
    /// <inheritdoc />
    public async Task<Result<TheorySettingsDetails>> Handle(GetTheorySettingsQuery query, CancellationToken cancellationToken) =>
        TheorySettingsDetails.From((await settingsProvider.GetAsync(cancellationToken)).TheoryRules);
}

/// <summary>Changes the school's rules of the theory.</summary>
/// <param name="Settings">The new rules.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateTheorySettingsCommand(TheorySettingsDetails Settings) : ICommand;

/// <summary>Handles <see cref="UpdateTheorySettingsCommand"/>.</summary>
internal sealed class UpdateTheorySettingsCommandHandler(SchoolSettingsProvider settingsProvider)
    : ICommandHandler<UpdateTheorySettingsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateTheorySettingsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Settings);
        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.UpdateTheory(command.Settings.ToRules());
    }
}
