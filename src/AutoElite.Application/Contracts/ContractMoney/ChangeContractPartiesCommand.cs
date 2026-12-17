using AutoElite.Application.AccessLog;

namespace AutoElite.Application.Contracts.ContractMoney;

/// <summary>
/// Changes who orders and pays for the training and who represents a minor student, or corrects their details; allowed
/// in any status. The student's date of birth can be given at the same time.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Parties">The parties; empty when the student orders and pays alone.</param>
/// <param name="StudentBirthDate">The student's date of birth, to record or correct; empty to keep it.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[PersonalDataAccess(PersonalDataAction.ChangeContractParties, RecordProperty = nameof(ContractId))]
public sealed record ChangeContractPartiesCommand(
    Guid ContractId, ContractPartiesData? Parties, DateOnly? StudentBirthDate = null) : ICommand;

/// <summary>Records the date of birth and replaces the parties.</summary>
internal sealed class ChangeContractPartiesCommandHandler(
    ContractAccess contractAccess, IRepository<User> userRepository, LocalTimes localTimes, TimeProvider timeProvider)
    : ICommandHandler<ChangeContractPartiesCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ChangeContractPartiesCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return contractResult;

        var contract = contractResult.Value;
        var student = await userRepository.GetByIdAsync(contract.StudentId, cancellationToken);
        if (student is null)
            return Result.Failure(ApplicationErrors.NotFound<User>());

        var today = await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, contract.BranchId, cancellationToken);
        if (command.StudentBirthDate is { } birthDate)
        {
            var birthDateResult = student.SetBirthDate(birthDate, today);
            if (birthDateResult.IsFailure)
                return birthDateResult;
        }

        var partiesResult = ContractPartiesFactory.Create(command.Parties, today);

        return partiesResult.IsFailure ? partiesResult : contract.ChangeParties(partiesResult.Value, student);
    }
}
