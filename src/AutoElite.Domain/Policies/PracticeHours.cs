using AutoElite.Domain.Entities;

namespace AutoElite.Domain.Policies;

/// <summary>The driving hours of a contract: how many there are and what became of them.</summary>
/// <param name="Planned">The hours of the course and those bought on top.</param>
/// <param name="Driven">The hours driven.</param>
/// <param name="Booked">The hours booked ahead.</param>
/// <param name="Burned">The hours written off for missed lessons.</param>
public sealed record PracticeHours(decimal Planned, decimal Driven, decimal Booked, decimal Burned)
{
    /// <summary>Gets the hours the student can still book.</summary>
    public decimal Left => Math.Max(0m, Planned - Spent);

    /// <summary>Gets the hours driven, booked and written off.</summary>
    public decimal Spent => Driven + Booked + Burned;

    /// <summary>Counts the hours of a contract.</summary>
    /// <param name="contract">The contract.</param>
    /// <param name="courseHours">The driving hours of the course.</param>
    /// <param name="booked">The hours booked ahead.</param>
    /// <returns>The hours.</returns>
    public static PracticeHours Of(Contract contract, int courseHours, decimal booked)
    {
        ArgumentNullException.ThrowIfNull(contract);

        return new(courseHours + contract.ExtraPracticeHours, contract.CompletedPracticeHours, booked, contract.BurnedPracticeHours);
    }
}
