using AutoElite.Application.AccessLog;
using AutoElite.Application.Payments.Online;

namespace AutoElite.Application.Contracts.GetContractMoney;

/// <summary>
/// Reads the money of a contract: the price with its discount and services, the schedule with what is paid of each
/// part, and the parties. Staff read contracts of their branches; a student reads their own.
/// </summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.Student)]
[PersonalDataAccess(PersonalDataAction.ViewContract, RecordProperty = nameof(ContractId))]
public sealed record GetContractMoneyQuery(Guid ContractId) : IQuery<ContractMoneyDetails>;

/// <summary>Loads the contract and works out the state of its schedule on the school's current day.</summary>
internal sealed class GetContractMoneyQueryHandler(
    IContractRepository contractRepository,
    IRepository<User> userRepository,
    PaymentGatewaySettingsProvider gatewaySettingsProvider,
    ICurrentUser currentUser,
    LocalTimes localTimes,
    TimeProvider timeProvider) : IQueryHandler<GetContractMoneyQuery, ContractMoneyDetails>
{
    /// <inheritdoc />
    public async Task<Result<ContractMoneyDetails>> Handle(GetContractMoneyQuery query, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(query.ContractId, cancellationToken);
        if (contract is null || !MayRead(contract))
            return Result.Failure<ContractMoneyDetails>(ApplicationErrors.NotFound<Contract>());

        var student = await userRepository.GetByIdAsync(contract.StudentId, cancellationToken);
        var today = await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, contract.BranchId, cancellationToken);
        var gateway = await gatewaySettingsProvider.GetAsync(cancellationToken);
        var discount = contract.Discount is { } given
            ? new ContractDiscountDetails(given.DiscountId, given.Name, given.Kind, given.Value, given.Scope)
            : null;

        return new ContractMoneyDetails(
            contract.Id,
            contract.Number,
            contract.Status,
            contract.Price.Currency.Code,
            contract.CoursePrice.Amount,
            discount,
            contract.DiscountAmount.Amount,
            [.. contract.Services.Select(line => new ContractServiceDetails(
                line.Id, line.ServiceId, line.Name, line.Unit, line.UnitPrice.Amount, line.Quantity, line.Total.Amount, line.IsProvided))],
            contract.ServicesTotal.Amount,
            contract.Price.Amount,
            contract.PaidAmount.Amount,
            contract.Debt.Amount,
            [.. contract.ScheduleOn(today).Select(InstallmentDetails.From)],
            new ContractPartiesDetails(
                contract.CustomerKind,
                ContractPersonData.From(contract.CustomerPerson),
                ContractOrganizationData.From(contract.CustomerOrganization),
                ContractPersonData.From(contract.Representative),
                contract.IsStudentMinor,
                student?.BirthDate),
            contract.TheoryShare,
            gateway.IsReady && contract.Status == ContractStatus.Active && contract.Debt.IsPositive);
    }

    private bool MayRead(Contract contract) =>
        currentUser.IsInAnyRole(UserRole.Administrator, UserRole.Manager) && DataScope.For(currentUser).Includes(contract.BranchId)
            || contract.StudentId == currentUser.UserId;
}
