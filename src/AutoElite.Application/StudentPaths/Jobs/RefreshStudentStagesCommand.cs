namespace AutoElite.Application.StudentPaths.Jobs;

/// <summary>
/// Works out the stage of every contract that may still move on: active, or completed before the licence. It picks up
/// what changes with time alone, such as a part of the schedule becoming overdue, and the attendance of theory lessons.
/// </summary>
/// <remarks>A scheduled job sends it every hour; runs must not overlap.</remarks>
[SystemRequest]
public sealed record RefreshStudentStagesCommand : ICommand;

/// <summary>Refreshes the stages contract by contract.</summary>
internal sealed class RefreshStudentStagesCommandHandler(
    IStudentPathReader reader, Contracts.IContractRepository contractRepository, StudentPaths paths)
    : ICommandHandler<RefreshStudentStagesCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RefreshStudentStagesCommand command, CancellationToken cancellationToken)
    {
        foreach (var contractId in await reader.GetOpenContractIdsAsync(cancellationToken))
        {
            if (await contractRepository.GetByIdAsync(contractId, cancellationToken) is { } contract)
                await paths.RefreshAsync(contract, cancellationToken);
        }

        return Result.Success();
    }
}
