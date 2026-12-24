namespace AutoElite.Application.Places.CreatePlace;

/// <summary>Checks the branch and adds the place.</summary>
internal sealed class CreatePlaceCommandHandler(
    IRepository<Place> placeRepository,
    IRepository<Branch> branchRepository) : ICommandHandler<CreatePlaceCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreatePlaceCommand command, CancellationToken cancellationToken)
    {
        var addressResult = Address.Create(command.City, command.Street);
        if (addressResult.IsFailure)
            return Result.Failure<Guid>(addressResult.Error);

        var placeResult = Place.Create(
            command.Name, command.Kind, addressResult.Value, command.MapLink, command.Description, command.BranchId);
        if (placeResult.IsFailure)
            return Result.Failure<Guid>(placeResult.Error);

        // Only administrators manage the places, and they see every branch.
        var branchResult = await BranchChecks.CheckAsync(branchRepository, command.BranchId, DataScope.SchoolWide, cancellationToken);
        if (branchResult.IsFailure)
            return Result.Failure<Guid>(branchResult.Error);

        placeRepository.Add(placeResult.Value);

        return placeResult.Value.Id;
    }
}
