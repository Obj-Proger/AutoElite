namespace AutoElite.Domain.Entities;

/// <summary>
/// Days on which the school has no theory lessons, from its own list: the schedule of a group skips them. Public holidays
/// are not added by themselves; the school enters the days it rests.
/// </summary>
public sealed class NonWorkingDay : AuditableEntity
{
    /// <summary>The longest name of the days.</summary>
    public const int MaxNameLength = 100;

    /// <summary>The longest stretch of days, so that a typo does not close the school for years.</summary>
    public const int MaxDays = 62;

    /// <summary>Gets the first of the days.</summary>
    public DateOnly StartDate { get; private set; }

    /// <summary>Gets the last of the days; the same as the first for a single day.</summary>
    public DateOnly EndDate { get; private set; }

    /// <summary>Gets what the days are, for example "Holidays", if given.</summary>
    public string? Name { get; private set; }

    private NonWorkingDay(Guid id) : base(id)
    {
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private NonWorkingDay()
    {
    }

    /// <summary>Adds days off.</summary>
    /// <param name="startDate">The first of the days.</param>
    /// <param name="endDate">The last of the days, or <see langword="null"/> for a single day.</param>
    /// <param name="name">What the days are, if given.</param>
    /// <returns>The days, or the first validation failure.</returns>
    public static Result<NonWorkingDay> Create(DateOnly startDate, DateOnly? endDate, string? name)
    {
        var days = new NonWorkingDay(Guid.CreateVersion7());
        var result = days.Update(startDate, endDate, name);

        return result.IsSuccess ? days : Result.Failure<NonWorkingDay>(result.Error);
    }

    /// <summary>Changes the days.</summary>
    /// <param name="startDate">The first of the days.</param>
    /// <param name="endDate">The last of the days, or <see langword="null"/> for a single day.</param>
    /// <param name="name">What the days are, if given.</param>
    /// <returns>A failure if the days are not valid.</returns>
    public Result Update(DateOnly startDate, DateOnly? endDate, string? name)
    {
        var last = endDate ?? startDate;
        if (last < startDate)
            return Result.Failure(DomainErrors.NonWorkingDay.EndBeforeStart);

        if (last.DayNumber - startDate.DayNumber + 1 > MaxDays)
            return Result.Failure(DomainErrors.NonWorkingDay.TooLong);

        var nameResult = Guard.OptionalText(name, MaxNameLength, DomainErrors.NonWorkingDay.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        StartDate = startDate;
        EndDate = last;
        Name = nameResult.Value;

        return Result.Success();
    }

    /// <summary>Tells whether a day is one of these days.</summary>
    /// <param name="day">The day.</param>
    /// <returns><see langword="true"/> if the school rests on the day.</returns>
    public bool Covers(DateOnly day) => day >= StartDate && day <= EndDate;
}
