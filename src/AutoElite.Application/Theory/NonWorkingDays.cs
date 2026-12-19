namespace AutoElite.Application.Theory;

/// <summary>A day or a stretch of days the school rests.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="StartDate">The first day.</param>
/// <param name="EndDate">The last day.</param>
/// <param name="Name">What the days are, such as a holiday, if given.</param>
public sealed record NonWorkingDayItem(Guid Id, DateOnly StartDate, DateOnly EndDate, string? Name)
{
    /// <summary>Reads a day off.</summary>
    /// <param name="day">The day off.</param>
    /// <returns>The item.</returns>
    public static NonWorkingDayItem From(NonWorkingDay day)
    {
        ArgumentNullException.ThrowIfNull(day);

        return new(day.Id, day.StartDate, day.EndDate, day.Name);
    }
}

/// <summary>Gets the school's days off that touch a period, or all of them.</summary>
/// <param name="From">The first day, or <see langword="null"/> for no bound.</param>
/// <param name="To">The last day, or <see langword="null"/> for no bound.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record GetNonWorkingDaysQuery(DateOnly? From = null, DateOnly? To = null) : IQuery<IReadOnlyList<NonWorkingDayItem>>;

/// <summary>Handles <see cref="GetNonWorkingDaysQuery"/>.</summary>
internal sealed class GetNonWorkingDaysQueryHandler(INonWorkingDayRepository dayRepository)
    : IQueryHandler<GetNonWorkingDaysQuery, IReadOnlyList<NonWorkingDayItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<NonWorkingDayItem>>> Handle(GetNonWorkingDaysQuery query, CancellationToken cancellationToken)
    {
        var days = await dayRepository.GetAsync(query.From, query.To, cancellationToken);

        return Result.Success<IReadOnlyList<NonWorkingDayItem>>([.. days.Select(NonWorkingDayItem.From)]);
    }
}

/// <summary>Adds a day or a stretch of days the school rests.</summary>
/// <param name="StartDate">The first day.</param>
/// <param name="EndDate">The last day, or <see langword="null"/> for one day.</param>
/// <param name="Name">What the days are, if given.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record CreateNonWorkingDayCommand(DateOnly StartDate, DateOnly? EndDate, string? Name) : ICommand<Guid>;

/// <summary>Handles <see cref="CreateNonWorkingDayCommand"/>.</summary>
internal sealed class CreateNonWorkingDayCommandHandler(INonWorkingDayRepository dayRepository)
    : ICommandHandler<CreateNonWorkingDayCommand, Guid>
{
    /// <inheritdoc />
    public Task<Result<Guid>> Handle(CreateNonWorkingDayCommand command, CancellationToken cancellationToken)
    {
        var dayResult = NonWorkingDay.Create(command.StartDate, command.EndDate, command.Name);
        if (dayResult.IsFailure)
            return Task.FromResult(Result.Failure<Guid>(dayResult.Error));

        dayRepository.Add(dayResult.Value);

        return Task.FromResult(Result.Success(dayResult.Value.Id));
    }
}

/// <summary>Changes a day off.</summary>
/// <param name="DayId">The day off.</param>
/// <param name="StartDate">The first day.</param>
/// <param name="EndDate">The last day, or <see langword="null"/> for one day.</param>
/// <param name="Name">What the days are, if given.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateNonWorkingDayCommand(Guid DayId, DateOnly StartDate, DateOnly? EndDate, string? Name) : ICommand;

/// <summary>Handles <see cref="UpdateNonWorkingDayCommand"/>.</summary>
internal sealed class UpdateNonWorkingDayCommandHandler(INonWorkingDayRepository dayRepository)
    : ICommandHandler<UpdateNonWorkingDayCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateNonWorkingDayCommand command, CancellationToken cancellationToken)
    {
        var day = await dayRepository.GetByIdAsync(command.DayId, cancellationToken);

        return day is null
            ? Result.Failure(ApplicationErrors.NotFound<NonWorkingDay>())
            : day.Update(command.StartDate, command.EndDate, command.Name);
    }
}

/// <summary>Deletes a day off; lessons already planned stay where they are.</summary>
/// <param name="DayId">The day off.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record DeleteNonWorkingDayCommand(Guid DayId) : ICommand;

/// <summary>Handles <see cref="DeleteNonWorkingDayCommand"/>.</summary>
internal sealed class DeleteNonWorkingDayCommandHandler(INonWorkingDayRepository dayRepository)
    : ICommandHandler<DeleteNonWorkingDayCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteNonWorkingDayCommand command, CancellationToken cancellationToken)
    {
        var day = await dayRepository.GetByIdAsync(command.DayId, cancellationToken);
        if (day is null)
            return Result.Failure(ApplicationErrors.NotFound<NonWorkingDay>());

        dayRepository.Remove(day);

        return Result.Success();
    }
}
