using AutoElite.Application.Settings;

namespace AutoElite.Application.DrivingPractice;

/// <summary>
/// Puts a student on the waiting list for driving windows, or changes what they wait for if they wait already. The
/// student joins by themselves; the office may do it for them.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="InstructorId">The instructor to wait for; empty for any suitable one.</param>
/// <param name="Days">The days of the week that suit.</param>
/// <param name="FromTime">The earliest local time a lesson may start.</param>
/// <param name="ToTime">The latest local time a lesson may end.</param>
/// <param name="UntilDate">The last day to wait for.</param>
[RequireRoles(UserRole.Student, UserRole.Manager, UserRole.Administrator)]
public sealed record JoinWaitingListCommand(
    Guid ContractId, Guid? InstructorId, IReadOnlyList<DayOfWeek> Days, TimeOnly FromTime, TimeOnly ToTime, DateOnly UntilDate)
    : ICommand;

/// <summary>Handles <see cref="JoinWaitingListCommand"/>.</summary>
internal sealed class JoinWaitingListCommandHandler(
    DrivingContractAccess contractAccess,
    IWaitingListRepository waitingListRepository,
    DrivingInstructors instructors,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    TimeProvider timeProvider) : ICommandHandler<JoinWaitingListCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(JoinWaitingListCommand command, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return accessResult;

        if (!(await settingsProvider.GetAsync(cancellationToken)).WaitingListEnabled)
            return Result.Failure(ApplicationErrors.DrivingPractice.WaitingListOff);

        var contract = accessResult.Value.Contract;
        if (command.InstructorId is { } instructorId)
        {
            var instructorResult = await instructors.CheckAsync(instructorId, contract.BranchId, cancellationToken);
            if (instructorResult.IsFailure)
                return instructorResult;
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var today = await localTimes.TodayAsync(utcNow, contract.BranchId, cancellationToken);
        var wish = new WaitingListWish(
            command.InstructorId, command.Days ?? [], command.FromTime, command.ToTime, command.UntilDate);
        if (await waitingListRepository.GetOpenOfContractAsync(contract.Id, cancellationToken) is { } entry)
            return entry.Change(wish, today);

        var joinResult = WaitingListEntry.Join(contract, wish, today, utcNow);
        if (joinResult.IsSuccess)
            waitingListRepository.Add(joinResult.Value);

        return joinResult;
    }
}

/// <summary>Takes a student off the waiting list.</summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Student, UserRole.Manager, UserRole.Administrator)]
public sealed record LeaveWaitingListCommand(Guid ContractId) : ICommand;

/// <summary>Handles <see cref="LeaveWaitingListCommand"/>.</summary>
internal sealed class LeaveWaitingListCommandHandler(
    DrivingContractAccess contractAccess, IWaitingListRepository waitingListRepository, WindowOffers windowOffers)
    : ICommandHandler<LeaveWaitingListCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(LeaveWaitingListCommand command, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return accessResult;

        if (await waitingListRepository.GetOpenOfContractAsync(command.ContractId, cancellationToken) is not { } entry)
            return Result.Failure(DomainErrors.WaitingList.NotWaiting);

        await windowOffers.PassAsync(entry, cancellationToken);

        return entry.Leave();
    }
}

/// <summary>Lets go of the window held for the student, who goes on waiting for another one.</summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Student, UserRole.Manager, UserRole.Administrator)]
public sealed record PassOfferedWindowCommand(Guid ContractId) : ICommand;

/// <summary>Handles <see cref="PassOfferedWindowCommand"/>.</summary>
internal sealed class PassOfferedWindowCommandHandler(
    DrivingContractAccess contractAccess, IWaitingListRepository waitingListRepository, WindowOffers windowOffers)
    : ICommandHandler<PassOfferedWindowCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PassOfferedWindowCommand command, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return accessResult;

        return await waitingListRepository.GetOpenOfContractAsync(command.ContractId, cancellationToken) is { } entry
            ? await windowOffers.PassAsync(entry, cancellationToken)
            : Result.Failure(DomainErrors.WaitingList.NotWaiting);
    }
}

/// <summary>Ends the waits that are over and offers the free windows to the students next in turn.</summary>
[SystemRequest]
public sealed record RunWaitingListCommand : ICommand;

/// <summary>Handles <see cref="RunWaitingListCommand"/>.</summary>
internal sealed class RunWaitingListCommandHandler(WindowOffers windowOffers) : ICommandHandler<RunWaitingListCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RunWaitingListCommand command, CancellationToken cancellationToken)
    {
        await windowOffers.RunAsync(cancellationToken);

        return Result.Success();
    }
}
