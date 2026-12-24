namespace AutoElite.Application.Places.ReactivatePlace;

/// <summary>Reactivates the place.</summary>
internal sealed class ReactivatePlaceCommandHandler(IRepository<Place> placeRepository)
    : ICommandHandler<ReactivatePlaceCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ReactivatePlaceCommand command, CancellationToken cancellationToken)
    {
        var place = await placeRepository.GetByIdAsync(command.PlaceId, cancellationToken);

        return place is null ? Result.Failure(ApplicationErrors.NotFound<Place>()) : place.Reactivate();
    }
}
