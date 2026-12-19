using AutoElite.Application.Branches;

namespace AutoElite.Application.Theory;

/// <summary>A classroom of a branch.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="BranchId">The branch.</param>
/// <param name="Name">The name.</param>
/// <param name="Capacity">How many students it seats.</param>
/// <param name="IsActive">Whether lessons are held in it.</param>
public sealed record ClassroomItem(Guid Id, Guid BranchId, string Name, int Capacity, bool IsActive)
{
    /// <summary>Reads a classroom.</summary>
    /// <param name="classroom">The classroom.</param>
    /// <returns>The item.</returns>
    public static ClassroomItem From(Classroom classroom)
    {
        ArgumentNullException.ThrowIfNull(classroom);

        return new(classroom.Id, classroom.BranchId, classroom.Name, classroom.Capacity, classroom.IsActive);
    }
}

/// <summary>Gets the classrooms, of one branch or of all.</summary>
/// <param name="BranchId">The branch, or <see langword="null"/> for all.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record GetClassroomsQuery(Guid? BranchId = null) : IQuery<IReadOnlyList<ClassroomItem>>;

/// <summary>Handles <see cref="GetClassroomsQuery"/>.</summary>
internal sealed class GetClassroomsQueryHandler(IClassroomRepository classroomRepository)
    : IQueryHandler<GetClassroomsQuery, IReadOnlyList<ClassroomItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ClassroomItem>>> Handle(GetClassroomsQuery query, CancellationToken cancellationToken)
    {
        var classrooms = await classroomRepository.GetAllAsync(query.BranchId, cancellationToken);

        return Result.Success<IReadOnlyList<ClassroomItem>>([.. classrooms.Select(ClassroomItem.From)]);
    }
}

/// <summary>Adds a classroom to a branch.</summary>
/// <param name="BranchId">The branch.</param>
/// <param name="Name">The name, unique within the branch.</param>
/// <param name="Capacity">How many students it seats.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record CreateClassroomCommand(Guid BranchId, string Name, int Capacity) : ICommand<Guid>;

/// <summary>Handles <see cref="CreateClassroomCommand"/>.</summary>
internal sealed class CreateClassroomCommandHandler(IClassroomRepository classroomRepository, IBranchRepository branchRepository)
    : ICommandHandler<CreateClassroomCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateClassroomCommand command, CancellationToken cancellationToken)
    {
        if (await branchRepository.GetByIdAsync(command.BranchId, cancellationToken) is null)
            return Result.Failure<Guid>(ApplicationErrors.NotFound<Branch>());

        var classroomResult = Classroom.Create(command.BranchId, command.Name, command.Capacity);
        if (classroomResult.IsFailure)
            return Result.Failure<Guid>(classroomResult.Error);

        var classroom = classroomResult.Value;
        if (await classroomRepository.NameTakenAsync(classroom.BranchId, classroom.Name, null, cancellationToken))
            return Result.Failure<Guid>(ApplicationErrors.Theory.ClassroomNameTaken);

        classroomRepository.Add(classroom);

        return classroom.Id;
    }
}

/// <summary>Renames a classroom or changes how many students it seats.</summary>
/// <param name="ClassroomId">The classroom.</param>
/// <param name="Name">The new name.</param>
/// <param name="Capacity">The new capacity.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateClassroomCommand(Guid ClassroomId, string Name, int Capacity) : ICommand;

/// <summary>Handles <see cref="UpdateClassroomCommand"/>.</summary>
internal sealed class UpdateClassroomCommandHandler(IClassroomRepository classroomRepository) : ICommandHandler<UpdateClassroomCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateClassroomCommand command, CancellationToken cancellationToken)
    {
        var classroom = await classroomRepository.GetByIdAsync(command.ClassroomId, cancellationToken);
        if (classroom is null)
            return Result.Failure(ApplicationErrors.NotFound<Classroom>());

        var name = command.Name?.Trim() ?? string.Empty;
        if (await classroomRepository.NameTakenAsync(classroom.BranchId, name, classroom.Id, cancellationToken))
            return Result.Failure(ApplicationErrors.Theory.ClassroomNameTaken);

        return classroom.Update(command.Name, command.Capacity);
    }
}

/// <summary>Takes a classroom out of use or back into it; lessons already in it stay.</summary>
/// <param name="ClassroomId">The classroom.</param>
/// <param name="IsActive">Whether lessons are held in it.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SetClassroomActiveCommand(Guid ClassroomId, bool IsActive) : ICommand;

/// <summary>Handles <see cref="SetClassroomActiveCommand"/>.</summary>
internal sealed class SetClassroomActiveCommandHandler(IClassroomRepository classroomRepository)
    : ICommandHandler<SetClassroomActiveCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetClassroomActiveCommand command, CancellationToken cancellationToken)
    {
        var classroom = await classroomRepository.GetByIdAsync(command.ClassroomId, cancellationToken);
        if (classroom is null)
            return Result.Failure(ApplicationErrors.NotFound<Classroom>());

        classroom.SetActive(command.IsActive);

        return Result.Success();
    }
}
