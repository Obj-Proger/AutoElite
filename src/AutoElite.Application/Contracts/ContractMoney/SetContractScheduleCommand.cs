namespace AutoElite.Application.Contracts.ContractMoney;

/// <summary>
/// Sets the payment schedule of an active contract: the parts given, or a plan from a template, from the first day of
/// training. What was paid covers the parts in order.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="ScheduleTemplateId">The template to plan from, when no parts are given; empty for the school's default.</param>
/// <param name="Parts">The parts, adding up to the price; empty to plan from the template.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record SetContractScheduleCommand(
    Guid ContractId, Guid? ScheduleTemplateId = null, IReadOnlyList<InstallmentInput>? Parts = null) : ICommand;

/// <summary>Plans or converts the parts and sets them.</summary>
internal sealed class SetContractScheduleCommandHandler(ContractAccess contractAccess, ContractPricing contractPricing)
    : ICommandHandler<SetContractScheduleCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetContractScheduleCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return contractResult;

        var contract = contractResult.Value;
        var planResult = command.Parts is { Count: > 0 } parts
            ? ContractPricing.ToPlanned(parts, contract.Price.Currency)
            : await contractPricing.PlanAsync(
                command.ScheduleTemplateId, contract.Price, contract.StartDate, contract.EndDate, cancellationToken);

        return planResult.IsFailure ? planResult : contract.SetSchedule(planResult.Value);
    }
}
