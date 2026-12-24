namespace AutoElite.Application.Places.DeactivatePlace;

/// <summary>Deactivates the place.</summary>
internal sealed class DeactivatePlaceCommandHandler(IRepository<Place> placeRepository)
    : ICommandHandler<DeactivatePlaceCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeactivatePlaceCommand command, CancellationToken cancellationToken)
    {
        var place = await placeRepository.GetByIdAsync(command.PlaceId, cancellationToken);

        return place is null ? Result.Failure(ApplicationErrors.NotFound<Place>()) : place.Deactivate();
    }
}
