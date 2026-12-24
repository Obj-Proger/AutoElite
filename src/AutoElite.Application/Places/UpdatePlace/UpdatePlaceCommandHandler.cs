namespace AutoElite.Application.Places.UpdatePlace;

/// <summary>Applies the details and checks the branch when the place moves to another one.</summary>
internal sealed class UpdatePlaceCommandHandler(
    IRepository<Place> placeRepository,
    IRepository<Branch> branchRepository) : ICommandHandler<UpdatePlaceCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdatePlaceCommand command, CancellationToken cancellationToken)
    {
        var place = await placeRepository.GetByIdAsync(command.PlaceId, cancellationToken);
        if (place is null)
            return Result.Failure(ApplicationErrors.NotFound<Place>());

        var addressResult = Address.Create(command.City, command.Street);
        if (addressResult.IsFailure)
            return Result.Failure(addressResult.Error);

        var previousBranchId = place.BranchId;
        var updateResult = place.UpdateDetails(
            command.Name, command.Kind, addressResult.Value, command.MapLink, command.Description, command.BranchId);
        if (updateResult.IsFailure || place.BranchId == previousBranchId)
            return updateResult;

        // A place can stay in a branch that has since closed; only a move is checked. Only administrators manage the
        // places, and they see every branch.
        return await BranchChecks.CheckAsync(branchRepository, place.BranchId, DataScope.SchoolWide, cancellationToken);
    }
}
