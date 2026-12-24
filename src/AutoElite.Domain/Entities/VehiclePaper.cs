using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A paper of a vehicle that may have a term, such as its insurance or its technical inspection. A renewed paper is
/// added as a new one, so the earlier ones stay as history.
/// </summary>
/// <remarks>The scans are documents attached to the paper.</remarks>
public sealed class VehiclePaper : AuditableEntity
{
    /// <summary>The longest number of a paper.</summary>
    public const int MaxNumberLength = 50;

    /// <summary>The longest note.</summary>
    public const int MaxNoteLength = 500;

    /// <summary>Gets the identifier of the vehicle.</summary>
    public Guid VehicleId { get; private set; }

    /// <summary>Gets the kind of the paper, an item of <see cref="SchoolList.VehiclePapers"/>.</summary>
    public Guid KindId { get; private set; }

    /// <summary>Gets the number of the paper, if given.</summary>
    public string? Number { get; private set; }

    /// <summary>Gets the first day of the paper, if given.</summary>
    public DateOnly? ValidFrom { get; private set; }

    /// <summary>Gets the last day of the paper, or <see langword="null"/> if it has no term.</summary>
    public DateOnly? ValidUntil { get; private set; }

    /// <summary>Gets a note, if given.</summary>
    public string? Note { get; private set; }

    /// <summary>Gets the reminder already sent, as days before the end, or <see langword="null"/> if none was.</summary>
    public int? RemindedDaysBefore { get; private set; }

    private VehiclePaper(Guid id, Guid vehicleId, Guid kindId) : base(id)
    {
        VehicleId = vehicleId;
        KindId = kindId;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private VehiclePaper()
    {
    }

    /// <summary>Adds a paper to a vehicle.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="kindId">The kind of the paper; checking that it is in the list is up to the caller.</param>
    /// <param name="content">The number, the term and the note.</param>
    /// <returns>The paper, or the first validation failure encountered.</returns>
    public static Result<VehiclePaper> Add(Guid vehicleId, Guid kindId, PaperContent content)
    {
        var vehicleResult = Guard.NotEmpty(vehicleId, DomainErrors.VehiclePaper.VehicleIdEmpty);
        if (vehicleResult.IsFailure)
            return Result.Failure<VehiclePaper>(vehicleResult.Error);

        var kindResult = Guard.NotEmpty(kindId, DomainErrors.VehiclePaper.KindIdEmpty);
        if (kindResult.IsFailure)
            return Result.Failure<VehiclePaper>(kindResult.Error);

        var paper = new VehiclePaper(Guid.CreateVersion7(), vehicleId, kindId);
        var contentResult = paper.Update(content);

        return contentResult.IsSuccess ? paper : Result.Failure<VehiclePaper>(contentResult.Error);
    }

    /// <summary>Changes the number, the term and the note; a new term starts the reminders anew.</summary>
    /// <param name="content">The new content.</param>
    /// <returns>A failure if a text is too long or the paper ends before it starts.</returns>
    public Result Update(PaperContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var numberResult = Guard.OptionalText(content.Number, MaxNumberLength, DomainErrors.VehiclePaper.NumberTooLong);
        if (numberResult.IsFailure)
            return Result.Failure(numberResult.Error);

        var noteResult = Guard.OptionalText(content.Note, MaxNoteLength, DomainErrors.VehiclePaper.NoteTooLong);
        if (noteResult.IsFailure)
            return Result.Failure(noteResult.Error);

        if (content.ValidUntil < content.ValidFrom)
            return Result.Failure(DomainErrors.VehiclePaper.EndsBeforeStart);

        if (ValidUntil != content.ValidUntil)
            RemindedDaysBefore = null;

        Number = numberResult.Value;
        ValidFrom = content.ValidFrom;
        ValidUntil = content.ValidUntil;
        Note = noteResult.Value;

        return Result.Success();
    }

    /// <summary>
    /// Records that a reminder about the end of the paper is sent today, if one is due that has not been sent. After a
    /// pause of the reminders only the latest due one is sent.
    /// </summary>
    /// <param name="today">The current day.</param>
    /// <param name="rules">How many days before the end the reminders are sent.</param>
    /// <returns><see langword="true"/> if the caller must send the reminder.</returns>
    public bool TryRemind(DateOnly today, FleetRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        if (ValidUntil?.DayNumber - today.DayNumber is not (>= 0 and var daysLeft))
            return false;

        var due = rules.PaperReminderDays.Where(days => daysLeft <= days).Cast<int?>().Min();
        if (due is null || RemindedDaysBefore <= due)
            return false;

        RemindedDaysBefore = due;

        return true;
    }
}
