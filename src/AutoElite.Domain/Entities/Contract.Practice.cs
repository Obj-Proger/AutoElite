using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Entities;

/// <summary>The driving hours of the contract that were written off, and those bought on top of the course.</summary>
public sealed partial class Contract
{
    /// <summary>
    /// Gets the hours written off for lessons the student missed. They are spent but not driven, so they do not count
    /// towards the admission to the exam.
    /// </summary>
    public decimal BurnedPracticeHours { get; private set; }

    /// <summary>Gets the driving hours bought on top of the course: the services of the contract priced by the hour.</summary>
    public int ExtraPracticeHours => _services.Where(line => line.Unit == ServiceUnit.Hour).Sum(line => line.Quantity);

    /// <summary>Writes off the hours of a missed lesson.</summary>
    /// <param name="hours">The length of the lesson, greater than 0 and at most <see cref="MaxLessonHours"/>.</param>
    /// <returns>A failure if the contract is not active or the hours are out of range.</returns>
    public Result BurnPracticeHours(decimal hours)
    {
        if (Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.Contract.NotActive);

        if (hours <= 0m || hours > MaxLessonHours)
            return Result.Failure(DomainErrors.Contract.LessonHoursOutOfRange);

        BurnedPracticeHours += hours;

        return Result.Success();
    }

    /// <summary>Returns hours written off before.</summary>
    /// <param name="hours">The hours to return, no more than were written off.</param>
    /// <returns>A failure if the contract is not active or fewer hours were written off.</returns>
    public Result ReturnPracticeHours(decimal hours)
    {
        if (Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.Contract.NotActive);

        if (hours <= 0m || hours > BurnedPracticeHours)
            return Result.Failure(DomainErrors.Contract.LessonHoursOutOfRange);

        BurnedPracticeHours -= hours;

        return Result.Success();
    }

    /// <summary>Adds the service the school charges for a missed lesson; it counts as provided at once.</summary>
    /// <param name="service">The service.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The new line, or a failure as in <see cref="AddService"/>.</returns>
    internal Result<ContractServiceLine> Charge(AdditionalService service, DateTime utcNow)
    {
        var lineResult = AddService(service, 1, utcNow);
        if (lineResult.IsSuccess)
            MarkServiceProvided(lineResult.Value.Id, true);

        return lineResult;
    }

    /// <summary>Takes the service charged for a missed lesson off the contract.</summary>
    /// <param name="lineId">The line of the service.</param>
    /// <returns>A failure if the contract is not active or there is no such line; the line then stays provided.</returns>
    internal Result TakeOffCharge(Guid lineId)
    {
        var markResult = MarkServiceProvided(lineId, false);
        if (markResult.IsFailure)
            return markResult;

        var removeResult = RemoveService(lineId);
        if (removeResult.IsFailure)
            MarkServiceProvided(lineId, true);

        return removeResult;
    }
}
