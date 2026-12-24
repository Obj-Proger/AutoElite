using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>An entry of the journal of a vehicle: a service, a repair, an accident or a change of the tyres.</summary>
/// <remarks>The photos and bills are documents attached to the entry.</remarks>
public sealed class VehicleEvent : AuditableEntity
{
    /// <summary>The longest comment.</summary>
    public const int MaxCommentLength = 2000;

    /// <summary>Gets the identifier of the vehicle.</summary>
    public Guid VehicleId { get; private set; }

    /// <summary>Gets what happened.</summary>
    public VehicleEventKind Kind { get; private set; }

    /// <summary>Gets the kind of work, an item of <see cref="SchoolList.VehicleWorks"/>, if chosen.</summary>
    public Guid? WorkId { get; private set; }

    /// <summary>Gets the day it happened.</summary>
    public DateOnly HappenedOn { get; private set; }

    /// <summary>Gets the mileage then, if written down.</summary>
    public int? OdometerKm { get; private set; }

    /// <summary>Gets what it cost, if known.</summary>
    public Money? Cost { get; private set; }

    /// <summary>Gets the details, if given.</summary>
    public string? Comment { get; private set; }

    /// <summary>Gets who wrote the entry.</summary>
    public Guid RecordedByUserId { get; private set; }

    private VehicleEvent(Guid id, Guid vehicleId, Guid recordedByUserId) : base(id)
    {
        VehicleId = vehicleId;
        RecordedByUserId = recordedByUserId;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private VehicleEvent()
    {
    }

    /// <summary>Writes an entry.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="content">What happened.</param>
    /// <param name="recordedByUserId">Who writes it.</param>
    /// <param name="today">The current day.</param>
    /// <param name="id">The identifier, when the client chose it, or <see langword="null"/> for a new one.</param>
    /// <returns>The entry, or the first validation failure encountered.</returns>
    public static Result<VehicleEvent> Record(
        Guid vehicleId, VehicleEventContent content, Guid recordedByUserId, DateOnly today, Guid? id = null)
    {
        if (id == Guid.Empty)
            return Result.Failure<VehicleEvent>(DomainErrors.VehicleEvent.IdEmpty);

        var vehicleResult = Guard.NotEmpty(vehicleId, DomainErrors.VehicleEvent.VehicleIdEmpty);
        if (vehicleResult.IsFailure)
            return Result.Failure<VehicleEvent>(vehicleResult.Error);

        var entry = new VehicleEvent(id ?? Guid.CreateVersion7(), vehicleId, recordedByUserId);
        var contentResult = entry.Update(content, today);

        return contentResult.IsSuccess ? entry : Result.Failure<VehicleEvent>(contentResult.Error);
    }

    /// <summary>Changes the entry.</summary>
    /// <param name="content">The new content.</param>
    /// <param name="today">The current day.</param>
    /// <returns>A failure if a value is out of range, the day is ahead or a planned service has no kind of work.</returns>
    public Result Update(VehicleEventContent content, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(content);

        var kindResult = Guard.DefinedEnum(content.Kind, DomainErrors.VehicleEvent.KindNotDefined);
        if (kindResult.IsFailure)
            return Result.Failure(kindResult.Error);

        if (content.WorkId == Guid.Empty || (content.WorkId is null && content.Kind == VehicleEventKind.Maintenance))
            return Result.Failure(DomainErrors.VehicleEvent.WorkRequired);

        if (content.HappenedOn > today)
            return Result.Failure(DomainErrors.Vehicle.EventInFuture);

        if (content.OdometerKm is < 0 or > Vehicle.MaxOdometerKm)
            return Result.Failure(DomainErrors.Vehicle.OdometerOutOfRange);

        var commentResult = Guard.OptionalText(content.Comment, MaxCommentLength, DomainErrors.VehicleEvent.CommentTooLong);
        if (commentResult.IsFailure)
            return Result.Failure(commentResult.Error);

        Kind = content.Kind;
        WorkId = content.WorkId;
        HappenedOn = content.HappenedOn;
        OdometerKm = content.OdometerKm;
        Cost = content.Cost;
        Comment = commentResult.Value;

        return Result.Success();
    }
}
