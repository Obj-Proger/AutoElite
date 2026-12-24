using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Policies;

/// <summary>What the school does when a student cancels a driving lesson late or does not come.</summary>
/// <param name="Consequence">What follows.</param>
/// <param name="FreeCancellationNotice">How long before the start a student cancels without a consequence.</param>
/// <param name="Service">The service to add to the contract, when missed lessons are charged.</param>
public sealed record MissedLessonTerms(
    MissedLessonConsequence Consequence, TimeSpan FreeCancellationNotice, AdditionalService? Service = null)
{
    /// <summary>Gets the terms under which nothing follows.</summary>
    public static MissedLessonTerms None { get; } = new(MissedLessonConsequence.Nothing, TimeSpan.Zero);
}
