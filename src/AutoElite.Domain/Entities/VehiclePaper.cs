using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>A paper of a vehicle, such as its insurance or its technical inspection.</summary>
public sealed class VehiclePaper : TermPaper
{
    /// <summary>Gets the identifier of the vehicle.</summary>
    public Guid VehicleId { get; private set; }

    private VehiclePaper(Guid id, Guid vehicleId, Guid kindId) : base(id, kindId) => VehicleId = vehicleId;

    /// <summary>Required by EF Core for entity materialization.</summary>
    private VehiclePaper()
    {
    }

    /// <summary>Adds a paper to a vehicle.</summary>
    /// <param name="vehicleId">The vehicle.</param>
    /// <param name="kindId">
    /// The kind of the paper, an item of <see cref="SchoolList.VehiclePapers"/>; checking that it is in the list is up to the caller.
    /// </param>
    /// <param name="content">The number, the term and the note.</param>
    /// <returns>The paper, or the first validation failure encountered.</returns>
    public static Result<VehiclePaper> Add(Guid vehicleId, Guid kindId, PaperContent content)
    {
        var ownerResult = Guard.NotEmpty(vehicleId, DomainErrors.VehiclePaper.VehicleIdEmpty);
        if (ownerResult.IsFailure)
            return Result.Failure<VehiclePaper>(ownerResult.Error);

        var kindResult = Guard.NotEmpty(kindId, DomainErrors.TermPaper.KindIdEmpty);
        if (kindResult.IsFailure)
            return Result.Failure<VehiclePaper>(kindResult.Error);

        var paper = new VehiclePaper(Guid.CreateVersion7(), vehicleId, kindId);
        var contentResult = paper.Update(content);

        return contentResult.IsSuccess ? paper : Result.Failure<VehiclePaper>(contentResult.Error);
    }
}
