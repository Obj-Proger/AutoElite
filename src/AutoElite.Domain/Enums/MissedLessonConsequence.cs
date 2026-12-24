namespace AutoElite.Domain.Enums;

/// <summary>What follows when a student cancels a driving lesson late or does not come to it.</summary>
public enum MissedLessonConsequence
{
    /// <summary>The hours of the lesson are written off the contract without counting as driven.</summary>
    BurnHours = 1,

    /// <summary>The hours stay, and a paid service is added to the contract.</summary>
    ChargeService = 2,

    /// <summary>Nothing follows; the lesson is only cancelled.</summary>
    Nothing = 3
}
