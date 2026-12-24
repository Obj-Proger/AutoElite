using AutoElite.Application.Settings;

namespace AutoElite.Application.DrivingPractice;

/// <summary>
/// Chooses the own instructor of a student: the student, if the school lets them, or the office. The student and both
/// instructors are notified; booked lessons stay as they are.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="InstructorId">The driving instructor.</param>
/// <param name="Reason">Why, if the caller wants to say.</param>
[RequireRoles(UserRole.Student, UserRole.Manager, UserRole.Administrator)]
public sealed record ChooseOwnInstructorCommand(Guid ContractId, Guid InstructorId, string? Reason = null) : ICommand;

/// <summary>Handles <see cref="ChooseOwnInstructorCommand"/>.</summary>
internal sealed class ChooseOwnInstructorCommandHandler(
    DrivingContractAccess contractAccess,
    DrivingInstructors instructors,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<ChooseOwnInstructorCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ChooseOwnInstructorCommand command, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return accessResult;

        var (contract, _, caller) = accessResult.Value;
        if (caller == PracticeCaller.Student && !(await settingsProvider.GetAsync(cancellationToken)).StudentChangesInstructor)
            return Result.Failure(ApplicationErrors.DrivingPractice.InstructorChangeOff);

        if (contract.Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.DrivingSlot.ContractNotActive);

        var instructorResult = await instructors.CheckAsync(command.InstructorId, contract.BranchId, cancellationToken);
        if (instructorResult.IsFailure)
            return instructorResult;

        var profile = await contractAccess.ProfileAsync(contract, cancellationToken);

        return profile.ChooseInstructor(
            command.InstructorId, currentUser.GetRequiredUserId(), command.Reason, timeProvider.GetUtcNow().UtcDateTime);
    }
}

/// <summary>Makes the signed-in driving instructor the own instructor of a student who has none.</summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.DrivingInstructor)]
public sealed record TakeStudentCommand(Guid ContractId) : ICommand;

/// <summary>Handles <see cref="TakeStudentCommand"/>.</summary>
internal sealed class TakeStudentCommandHandler(
    Contracts.IContractRepository contractRepository,
    DrivingContractAccess contractAccess,
    DrivingInstructors instructors,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<TakeStudentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(TakeStudentCommand command, CancellationToken cancellationToken)
    {
        var contract = await contractRepository.GetByIdAsync(command.ContractId, cancellationToken);
        if (contract is null || !DataScope.For(currentUser).Includes(contract.BranchId))
            return Result.Failure(ApplicationErrors.NotFound<Contract>());

        if (contract.Status != ContractStatus.Active)
            return Result.Failure(DomainErrors.DrivingSlot.ContractNotActive);

        var callerId = currentUser.GetRequiredUserId();
        var instructorResult = await instructors.CheckAsync(callerId, contract.BranchId, cancellationToken);
        if (instructorResult.IsFailure)
            return instructorResult;

        var profile = await contractAccess.ProfileAsync(contract, cancellationToken);

        return profile.InstructorId is { } taken && taken != callerId
            ? Result.Failure(ApplicationErrors.DrivingPractice.StudentHasInstructor)
            : profile.ChooseInstructor(callerId, callerId, null, timeProvider.GetUtcNow().UtcDateTime);
    }
}

/// <summary>
/// Leaves a student without an own instructor, with a reason: the instructor refuses the student, or the office does it.
/// The student and the managers are notified.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="Reason">Why. Required.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record ReleaseStudentCommand(Guid ContractId, string? Reason) : ICommand;

/// <summary>Handles <see cref="ReleaseStudentCommand"/>.</summary>
internal sealed class ReleaseStudentCommandHandler(
    DrivingContractAccess contractAccess, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<ReleaseStudentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ReleaseStudentCommand command, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return accessResult;

        var (_, profile, caller) = accessResult.Value;
        var callerId = currentUser.GetRequiredUserId();
        if (profile?.InstructorId is null)
            return Result.Failure(DomainErrors.PracticeProfile.NoInstructor);

        if (caller != PracticeCaller.Office && profile.InstructorId != callerId)
            return Result.Failure(ApplicationErrors.DrivingPractice.NotYourStudent);

        return profile.ReleaseInstructor(callerId, command.Reason, timeProvider.GetUtcNow().UtcDateTime);
    }
}

/// <summary>Gets the driving instructors a contract can choose from.</summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Student, UserRole.Manager, UserRole.Administrator)]
public sealed record GetInstructorOptionsQuery(Guid ContractId) : IQuery<IReadOnlyList<InstructorOption>>;

/// <summary>
/// Handles <see cref="GetInstructorOptionsQuery"/>: the instructors with free windows for the contract come first.
/// </summary>
internal sealed class GetInstructorOptionsQueryHandler(
    DrivingContractAccess contractAccess,
    IDrivingPracticeReader reader,
    SchoolSettingsProvider settingsProvider,
    TimeProvider timeProvider) : IQueryHandler<GetInstructorOptionsQuery, IReadOnlyList<InstructorOption>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<InstructorOption>>> Handle(
        GetInstructorOptionsQuery query, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(query.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return Result.Failure<IReadOnlyList<InstructorOption>>(accessResult.Error);

        var contract = accessResult.Value.Contract;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var horizon = (await settingsProvider.GetAsync(cancellationToken)).BookingHorizonDays;
        var options = await reader.GetInstructorOptionsAsync(
            contract.BranchId, contract.Category, contract.Transmission, utcNow, utcNow.AddDays(horizon), cancellationToken);

        return Result.Success<IReadOnlyList<InstructorOption>>(
            [.. options.OrderBy(option => option.FreeWindows == 0).ThenBy(option => option.Name, StringComparer.CurrentCulture)]);
    }
}

/// <summary>Gets the students of the signed-in driving instructor.</summary>
/// <param name="WithoutInstructor">
/// <see langword="true"/> for the students of the branch who have no own instructor and can be taken.
/// </param>
[RequireRoles(UserRole.DrivingInstructor)]
public sealed record GetMyPracticeStudentsQuery(bool WithoutInstructor = false) : IQuery<IReadOnlyList<PracticeStudentItem>>;

/// <summary>Handles <see cref="GetMyPracticeStudentsQuery"/>.</summary>
internal sealed class GetMyPracticeStudentsQueryHandler(
    IDrivingPracticeReader reader, ICurrentUser currentUser, TimeProvider timeProvider)
    : IQueryHandler<GetMyPracticeStudentsQuery, IReadOnlyList<PracticeStudentItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<PracticeStudentItem>>> Handle(
        GetMyPracticeStudentsQuery query, CancellationToken cancellationToken)
    {
        // Own students are shown whatever branch they moved to; the ones to take are those of the instructor's branches.
        var students = query.WithoutInstructor
            ? await reader.GetStudentsAsync(null, DataScope.For(currentUser), timeProvider.GetUtcNow().UtcDateTime, cancellationToken)
            : await reader.GetStudentsAsync(
                currentUser.GetRequiredUserId(), DataScope.SchoolWide, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        return Result.Success(students);
    }
}
