namespace AutoElite.Application.Pricing.SetAdditionalServiceHidden;

/// <summary>Stops offering an additional service for contracts, or offers it again; contracts that have it keep it.</summary>
/// <param name="ServiceId">The service.</param>
/// <param name="IsHidden">Whether to stop offering it.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SetAdditionalServiceHiddenCommand(Guid ServiceId, bool IsHidden) : ICommand;

/// <summary>Hides or shows the service.</summary>
internal sealed class SetAdditionalServiceHiddenCommandHandler(IAdditionalServiceRepository repository)
    : ICommandHandler<SetAdditionalServiceHiddenCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetAdditionalServiceHiddenCommand command, CancellationToken cancellationToken)
    {
        var service = await repository.GetByIdAsync(command.ServiceId, cancellationToken);
        if (service is null)
            return Result.Failure(ApplicationErrors.NotFound<AdditionalService>());

        if (command.IsHidden)
            service.Hide();
        else
            service.Show();

        return Result.Success();
    }
}
