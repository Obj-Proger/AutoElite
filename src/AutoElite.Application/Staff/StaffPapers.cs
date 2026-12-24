using AutoElite.Application.Documents;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Lists;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Staff;

/// <summary>
/// Adds a paper to a member of the staff; it takes the place of an earlier one of the same kind, which stays as history.
/// </summary>
/// <param name="UserId">The staff member.</param>
/// <param name="KindId">The kind of the paper, an item of the school's list.</param>
/// <param name="Number">The number, if given.</param>
/// <param name="ValidFrom">The first day, if given.</param>
/// <param name="ValidUntil">The last day; empty for a paper without a term.</param>
/// <param name="Note">A note, if given.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record AddStaffPaperCommand(
    Guid UserId, Guid KindId, string? Number, DateOnly? ValidFrom, DateOnly? ValidUntil, string? Note) : ICommand<Guid>;

/// <summary>Handles <see cref="AddStaffPaperCommand"/>.</summary>
internal sealed class AddStaffPaperCommandHandler(
    StaffAccess access, IStaffPaperRepository paperRepository, IListItemRepository listRepository, StaffPapers papers)
    : ICommandHandler<AddStaffPaperCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(AddStaffPaperCommand command, CancellationToken cancellationToken)
    {
        var userResult = await access.LoadAsync(command.UserId, cancellationToken);
        if (userResult.IsFailure)
            return Result.Failure<Guid>(userResult.Error);

        var kindResult = await listRepository.LoadAsync(SchoolList.StaffPapers, command.KindId, cancellationToken);
        if (kindResult.IsFailure)
            return Result.Failure<Guid>(kindResult.Error);

        var paperResult = StaffPaper.Add(
            command.UserId, command.KindId,
            new PaperContent(command.Number, command.ValidFrom, command.ValidUntil, command.Note));
        if (paperResult.IsFailure)
            return Result.Failure<Guid>(paperResult.Error);

        paperRepository.Add(paperResult.Value);
        await papers.OnChangedAsync(paperResult.Value, isRemoved: false, cancellationToken);

        return paperResult.Value.Id;
    }
}

/// <summary>Changes a paper of a member of the staff.</summary>
/// <param name="PaperId">The paper.</param>
/// <param name="Number">The number, if given.</param>
/// <param name="ValidFrom">The first day, if given.</param>
/// <param name="ValidUntil">The last day; empty for a paper without a term.</param>
/// <param name="Note">A note, if given.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateStaffPaperCommand(
    Guid PaperId, string? Number, DateOnly? ValidFrom, DateOnly? ValidUntil, string? Note) : ICommand;

/// <summary>Handles <see cref="UpdateStaffPaperCommand"/>.</summary>
internal sealed class UpdateStaffPaperCommandHandler(IStaffPaperRepository paperRepository, StaffPapers papers)
    : ICommandHandler<UpdateStaffPaperCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateStaffPaperCommand command, CancellationToken cancellationToken)
    {
        if (await paperRepository.GetByIdAsync(command.PaperId, cancellationToken) is not { } paper)
            return Result.Failure(ApplicationErrors.NotFound<StaffPaper>());

        var result = paper.Update(new PaperContent(command.Number, command.ValidFrom, command.ValidUntil, command.Note));
        if (result.IsSuccess)
            await papers.OnChangedAsync(paper, isRemoved: false, cancellationToken);

        return result;
    }
}

/// <summary>Deletes a paper of a member of the staff recorded by mistake, with its files.</summary>
/// <param name="PaperId">The paper.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record DeleteStaffPaperCommand(Guid PaperId) : ICommand;

/// <summary>Handles <see cref="DeleteStaffPaperCommand"/>.</summary>
internal sealed class DeleteStaffPaperCommandHandler(
    IStaffPaperRepository paperRepository, StaffPapers papers, OwnedDocuments documents)
    : ICommandHandler<DeleteStaffPaperCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteStaffPaperCommand command, CancellationToken cancellationToken)
    {
        if (await paperRepository.GetByIdAsync(command.PaperId, cancellationToken) is not { } paper)
            return Result.Failure(ApplicationErrors.NotFound<StaffPaper>());

        await documents.DeleteAllAsync(EntityReference.Create(EntityKind.StaffPaper, paper.Id).Value, cancellationToken);
        paperRepository.Remove(paper);
        await papers.OnChangedAsync(paper, isRemoved: true, cancellationToken);

        return Result.Success();
    }
}

/// <summary>Follows a change of a driving licence through.</summary>
internal sealed class StaffPapers(
    StaffAccess access, InstructorAvailability availability, WindowSync windowSync, SchoolSettingsProvider settingsProvider)
{
    /// <summary>Closes and opens the windows of an instructor when the term of their driving licence changed.</summary>
    /// <param name="paper">The paper added, changed or removed, not saved yet.</param>
    /// <param name="isRemoved">Whether the paper was removed.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task OnChangedAsync(StaffPaper paper, bool isRemoved, CancellationToken cancellationToken)
    {
        if (paper.KindId != BuiltInListItems.DrivingLicence.Id
            || !(await settingsProvider.GetAsync(cancellationToken)).ExpiredLicenceClosesWindows
            || !await access.HoldsAsync(paper.UserId, UserRole.DrivingInstructor, cancellationToken))
            return;

        await windowSync.ApplyAsync(await availability.GetCalendarAsync(paper, isRemoved, cancellationToken), cancellationToken);
    }
}
