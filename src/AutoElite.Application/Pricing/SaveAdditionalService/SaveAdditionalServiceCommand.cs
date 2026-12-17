namespace AutoElite.Application.Pricing.SaveAdditionalService;

/// <summary>
/// Adds an additional service to the catalog or changes one; contracts that already have the service keep the name
/// and price they got. The price is in the school's default currency.
/// </summary>
/// <param name="ServiceId">The service to change; empty to add one.</param>
/// <param name="Name">The name. Required.</param>
/// <param name="Description">What the service is, if told.</param>
/// <param name="Unit">What the price is for.</param>
/// <param name="Price">The price of one unit, greater than zero.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SaveAdditionalServiceCommand(
    Guid? ServiceId, string? Name, string? Description, ServiceUnit Unit, decimal Price) : ICommand<Guid>;

/// <summary>Creates or updates the service.</summary>
internal sealed class SaveAdditionalServiceCommandHandler(
    IAdditionalServiceRepository repository, Settings.SchoolSettingsProvider settingsProvider)
    : ICommandHandler<SaveAdditionalServiceCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(SaveAdditionalServiceCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var priceResult = Money.Create(command.Price, settings.DefaultCurrency);
        if (priceResult.IsFailure)
            return Result.Failure<Guid>(priceResult.Error);

        if (command.ServiceId is not { } serviceId)
        {
            var created = AdditionalService.Create(command.Name, command.Description, command.Unit, priceResult.Value);
            if (created.IsFailure)
                return Result.Failure<Guid>(created.Error);

            repository.Add(created.Value);

            return created.Value.Id;
        }

        var service = await repository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
            return Result.Failure<Guid>(ApplicationErrors.NotFound<AdditionalService>());

        var updated = service.Update(command.Name, command.Description, command.Unit, priceResult.Value);

        return updated.IsFailure ? Result.Failure<Guid>(updated.Error) : service.Id;
    }
}
