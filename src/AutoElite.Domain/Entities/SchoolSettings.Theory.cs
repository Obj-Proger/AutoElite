using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;

namespace AutoElite.Domain.Entities;

/// <summary>The rules of the school for the theory: lessons, making up missed topics and study materials.</summary>
public sealed partial class SchoolSettings
{
    /// <summary>Gets the length of an academic hour, in minutes.</summary>
    public int AcademicHourMinutes { get; private set; } = TheoryRules.Default.AcademicHourMinutes;

    /// <summary>Gets the break between two academic hours of a lesson, in minutes.</summary>
    public int AcademicBreakMinutes { get; private set; } = TheoryRules.Default.BreakMinutes;

    /// <summary>Gets how many minutes before an online lesson the students may join it.</summary>
    public int OnlineJoinLeadMinutes { get; private set; } = TheoryRules.Default.JoinLeadMinutes;

    /// <summary>Gets a value indicating whether a student may make up a topic on their own, by its materials and test.</summary>
    public bool SelfStudyCredit { get; private set; } = TheoryRules.Default.SelfStudyCredit;

    /// <summary>Gets the share of right answers that passes the test of a topic, in percent.</summary>
    public int SelfStudyPassPercent { get; private set; } = TheoryRules.Default.SelfStudyPassPercent;

    /// <summary>Gets a value indicating whether a student may make up a topic as a guest of another group.</summary>
    public bool GroupMakeUp { get; private set; } = TheoryRules.Default.GroupMakeUp;

    /// <summary>Gets a value indicating whether an instructor may mark a topic made up with the student.</summary>
    public bool IndividualMakeUp { get; private set; } = TheoryRules.Default.IndividualMakeUp;

    /// <summary>Gets when the students of a group see the materials of a topic.</summary>
    public MaterialVisibility MaterialVisibility { get; private set; } = TheoryRules.Default.MaterialVisibility;

    /// <summary>Gets the rules of the theory as one value.</summary>
    public TheoryRules TheoryRules => new(
        AcademicHourMinutes,
        AcademicBreakMinutes,
        OnlineJoinLeadMinutes,
        SelfStudyCredit,
        SelfStudyPassPercent,
        GroupMakeUp,
        IndividualMakeUp,
        MaterialVisibility);

    /// <summary>Replaces the rules of the theory.</summary>
    /// <param name="rules">The new rules.</param>
    /// <returns>A failure if a value is out of range.</returns>
    public Result UpdateTheory(TheoryRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (!rules.IsValid())
            return Result.Failure(DomainErrors.SchoolSettings.TheoryRulesOutOfRange);

        AcademicHourMinutes = rules.AcademicHourMinutes;
        AcademicBreakMinutes = rules.BreakMinutes;
        OnlineJoinLeadMinutes = rules.JoinLeadMinutes;
        SelfStudyCredit = rules.SelfStudyCredit;
        SelfStudyPassPercent = rules.SelfStudyPassPercent;
        GroupMakeUp = rules.GroupMakeUp;
        IndividualMakeUp = rules.IndividualMakeUp;
        MaterialVisibility = rules.MaterialVisibility;

        return Result.Success();
    }
}
