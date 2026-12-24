using AutoElite.Application.Documents;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Lists;

namespace AutoElite.Application.Vehicles;

/// <summary>Adds a paper to a vehicle; it takes the place of an earlier one of the same kind, which stays as history.</summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="KindId">The kind of the paper, an item of the school's list.</param>
/// <param name="Number">The number, if given.</param>
/// <param name="ValidFrom">The first day, if given.</param>
/// <param name="ValidUntil">The last day; empty for a paper without a term.</param>
/// <param name="Note">A note, if given.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record AddVehiclePaperCommand(
    Guid VehicleId, Guid KindId, string? Number, DateOnly? ValidFrom, DateOnly? ValidUntil, string? Note) : ICommand<Guid>;

/// <summary>Handles <see cref="AddVehiclePaperCommand"/>.</summary>
internal sealed class AddVehiclePaperCommandHandler(
    VehicleAccess access, IVehiclePaperRepository paperRepository, IListItemRepository listRepository, VehiclePapers papers)
    : ICommandHandler<AddVehiclePaperCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(AddVehiclePaperCommand command, CancellationToken cancellationToken)
    {
        var vehicleResult = await access.LoadAsync(command.VehicleId, cancellationToken);
        if (vehicleResult.IsFailure)
            return Result.Failure<Guid>(vehicleResult.Error);

        var kindResult = await listRepository.LoadAsync(SchoolList.VehiclePapers, command.KindId, cancellationToken);
        if (kindResult.IsFailure)
            return Result.Failure<Guid>(kindResult.Error);

        var paperResult = VehiclePaper.Add(
            command.VehicleId, command.KindId,
            new PaperContent(command.Number, command.ValidFrom, command.ValidUntil, command.Note));
        if (paperResult.IsFailure)
            return Result.Failure<Guid>(paperResult.Error);

        paperRepository.Add(paperResult.Value);
        await papers.OnChangedAsync(vehicleResult.Value, paperResult.Value, isRemoved: false, cancellationToken);

        return paperResult.Value.Id;
    }
}

/// <summary>Changes a paper of a vehicle.</summary>
/// <param name="PaperId">The paper.</param>
/// <param name="Number">The number, if given.</param>
/// <param name="ValidFrom">The first day, if given.</param>
/// <param name="ValidUntil">The last day; empty for a paper without a term.</param>
/// <param name="Note">A note, if given.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record UpdateVehiclePaperCommand(
    Guid PaperId, string? Number, DateOnly? ValidFrom, DateOnly? ValidUntil, string? Note) : ICommand;

/// <summary>Handles <see cref="UpdateVehiclePaperCommand"/>.</summary>
internal sealed class UpdateVehiclePaperCommandHandler(VehiclePapers papers) : ICommandHandler<UpdateVehiclePaperCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateVehiclePaperCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await papers.LoadAsync(command.PaperId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var (vehicle, paper) = loadResult.Value;
        var result = paper.Update(new PaperContent(command.Number, command.ValidFrom, command.ValidUntil, command.Note));
        if (result.IsSuccess)
            await papers.OnChangedAsync(vehicle, paper, isRemoved: false, cancellationToken);

        return result;
    }
}

/// <summary>Deletes a paper of a vehicle recorded by mistake, with its files.</summary>
/// <param name="PaperId">The paper.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record DeleteVehiclePaperCommand(Guid PaperId) : ICommand;

/// <summary>Handles <see cref="DeleteVehiclePaperCommand"/>.</summary>
internal sealed class DeleteVehiclePaperCommandHandler(
    VehiclePapers papers, IVehiclePaperRepository paperRepository, OwnedDocuments documents)
    : ICommandHandler<DeleteVehiclePaperCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteVehiclePaperCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await papers.LoadAsync(command.PaperId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var (vehicle, paper) = loadResult.Value;
        await documents.DeleteAllAsync(EntityReference.Create(EntityKind.VehiclePaper, paper.Id).Value, cancellationToken);
        paperRepository.Remove(paper);
        await papers.OnChangedAsync(vehicle, paper, isRemoved: true, cancellationToken);

        return Result.Success();
    }
}

/// <summary>Loads papers with their vehicles and follows a change of the insurance through.</summary>
internal sealed class VehiclePapers(
    IVehiclePaperRepository paperRepository,
    VehicleAccess access,
    VehicleAvailability availability,
    WindowSync changes,
    Settings.SchoolSettingsProvider settingsProvider)
{
    /// <summary>Loads a paper and its vehicle, if the caller may see it.</summary>
    /// <param name="paperId">The paper.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<(Vehicle Vehicle, VehiclePaper Paper)>> LoadAsync(Guid paperId, CancellationToken cancellationToken)
    {
        if (await paperRepository.GetByIdAsync(paperId, cancellationToken) is not { } paper
            || await access.LoadAsync(paper.VehicleId, cancellationToken) is not { IsSuccess: true } vehicleResult)
            return Result.Failure<(Vehicle, VehiclePaper)>(ApplicationErrors.NotFound<VehiclePaper>());

        return (vehicleResult.Value, paper);
    }

    /// <summary>Closes and opens the windows of the vehicle when the term of its insurance changed.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="paper">The paper added, changed or removed, not saved yet.</param>
    /// <param name="isRemoved">Whether the paper was removed.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task OnChangedAsync(Vehicle vehicle, VehiclePaper paper, bool isRemoved, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (paper.KindId != BuiltInListItems.Insurance.Id || !settings.ExpiredInsuranceClosesWindows)
            return;

        // The changed paper is not in the database yet.
        var saved = await paperRepository.GetOfKindAsync(vehicle.Id, paper.KindId, cancellationToken);
        var papers = saved.Where(other => other.Id != paper.Id);
        var calendar = await availability.GetCalendarAsync(vehicle, isRemoved ? papers : papers.Append(paper), true, cancellationToken);
        await changes.ApplyAsync(calendar, cancellationToken);
    }
}

/// <summary>What an entry of the journal of a vehicle says, as the form sends it.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="WorkId">The kind of work; required for a service.</param>
/// <param name="HappenedOn">The day it happened.</param>
/// <param name="OdometerKm">The mileage then, if written down.</param>
/// <param name="Cost">What it cost in the currency of the school, if known.</param>
/// <param name="Comment">The details, if given.</param>
/// <param name="EventId">
/// The identifier of a new entry, when the client chooses it, so that sending the entry again after an answer was lost
/// records it once; a change of an entry takes no notice of it.
/// </param>
public sealed record VehicleEventInput(
    VehicleEventKind Kind,
    Guid? WorkId,
    DateOnly HappenedOn,
    int? OdometerKm,
    decimal? Cost,
    string? Comment,
    Guid? EventId = null);

/// <summary>
/// Adds an entry to the journal of a vehicle. A service counts the next one from it, and a mileage above the known one is
/// taken over.
/// </summary>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="Entry">What happened.</param>
[RequireRoles(UserRole.Administrator, UserRole.DrivingInstructor)]
public sealed record RecordVehicleEventCommand(Guid VehicleId, VehicleEventInput Entry) : ICommand<Guid>;

/// <summary>Handles <see cref="RecordVehicleEventCommand"/>.</summary>
internal sealed class RecordVehicleEventCommandHandler(
    VehicleAccess access, IVehicleEventRepository eventRepository, VehicleJournal journal, ICurrentUser currentUser)
    : ICommandHandler<RecordVehicleEventCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(RecordVehicleEventCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Entry);

        var vehicleResult = await access.LoadForJournalAsync(command.VehicleId, cancellationToken);
        if (vehicleResult.IsFailure)
            return Result.Failure<Guid>(vehicleResult.Error);

        if (command.Entry.EventId is { } eventId && await eventRepository.GetByIdAsync(eventId, cancellationToken) is { } recorded)
        {
            return recorded.VehicleId == command.VehicleId
                ? recorded.Id
                : Result.Failure<Guid>(ApplicationErrors.Vehicle.EventIdTaken);
        }

        var contentResult = await journal.ReadAsync(command.Entry, cancellationToken);
        if (contentResult.IsFailure)
            return Result.Failure<Guid>(contentResult.Error);

        var vehicle = vehicleResult.Value;
        var entryResult = VehicleEvent.Record(
            vehicle.Id, contentResult.Value, currentUser.GetRequiredUserId(), await journal.TodayAsync(vehicle, cancellationToken),
            command.Entry.EventId);
        if (entryResult.IsFailure)
            return Result.Failure<Guid>(entryResult.Error);

        eventRepository.Add(entryResult.Value);
        journal.Apply(vehicle, entryResult.Value);

        return entryResult.Value.Id;
    }
}

/// <summary>Changes an entry of the journal: an administrator any, an instructor the ones they wrote.</summary>
/// <param name="EventId">The entry.</param>
/// <param name="Entry">What happened.</param>
[RequireRoles(UserRole.Administrator, UserRole.DrivingInstructor)]
public sealed record UpdateVehicleEventCommand(Guid EventId, VehicleEventInput Entry) : ICommand;

/// <summary>Handles <see cref="UpdateVehicleEventCommand"/>.</summary>
internal sealed class UpdateVehicleEventCommandHandler(VehicleJournal journal) : ICommandHandler<UpdateVehicleEventCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateVehicleEventCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Entry);

        var loadResult = await journal.LoadForChangeAsync(command.EventId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var contentResult = await journal.ReadAsync(command.Entry, cancellationToken);
        if (contentResult.IsFailure)
            return contentResult;

        var (vehicle, entry) = loadResult.Value;
        var result = entry.Update(contentResult.Value, await journal.TodayAsync(vehicle, cancellationToken));
        if (result.IsSuccess)
            journal.Apply(vehicle, entry);

        return result;
    }
}

/// <summary>Deletes an entry of the journal with its files: an administrator any, an instructor the ones they wrote.</summary>
/// <param name="EventId">The entry.</param>
[RequireRoles(UserRole.Administrator, UserRole.DrivingInstructor)]
public sealed record DeleteVehicleEventCommand(Guid EventId) : ICommand;

/// <summary>Handles <see cref="DeleteVehicleEventCommand"/>.</summary>
internal sealed class DeleteVehicleEventCommandHandler(
    VehicleJournal journal, IVehicleEventRepository eventRepository, OwnedDocuments documents)
    : ICommandHandler<DeleteVehicleEventCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeleteVehicleEventCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await journal.LoadForChangeAsync(command.EventId, cancellationToken);
        if (loadResult.IsFailure)
            return loadResult;

        var entry = loadResult.Value.Entry;
        await documents.DeleteAllAsync(EntityReference.Create(EntityKind.VehicleEvent, entry.Id).Value, cancellationToken);
        eventRepository.Remove(entry);

        return Result.Success();
    }
}

/// <summary>Reads, loads and applies the entries of journals.</summary>
internal sealed class VehicleJournal(
    IVehicleEventRepository eventRepository,
    IListItemRepository listRepository,
    VehicleAccess access,
    Settings.SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>Loads an entry the caller may change, with its vehicle.</summary>
    /// <param name="eventId">The entry.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<(Vehicle Vehicle, VehicleEvent Entry)>> LoadForChangeAsync(
        Guid eventId, CancellationToken cancellationToken)
    {
        if (await eventRepository.GetByIdAsync(eventId, cancellationToken) is not { } entry
            || await access.LoadAsync(entry.VehicleId, cancellationToken) is not { IsSuccess: true } vehicleResult)
            return Result.Failure<(Vehicle, VehicleEvent)>(ApplicationErrors.NotFound<VehicleEvent>());

        var vehicle = vehicleResult.Value;
        var mayChange = access.MayManage
            || (entry.RecordedByUserId == currentUser.UserId && await access.MayWriteJournalAsync(vehicle, cancellationToken));

        return mayChange ? (vehicle, entry) : Result.Failure<(Vehicle, VehicleEvent)>(ApplicationErrors.Auth.Forbidden);
    }

    /// <summary>Makes the content of an entry from what the form sent.</summary>
    /// <param name="input">What the form sent.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<VehicleEventContent>> ReadAsync(VehicleEventInput input, CancellationToken cancellationToken)
    {
        if (input.WorkId is { } workId)
        {
            var workResult = await listRepository.LoadAsync(SchoolList.VehicleWorks, workId, cancellationToken);
            if (workResult.IsFailure)
                return Result.Failure<VehicleEventContent>(workResult.Error);
        }

        Money? cost = null;
        if (input.Cost is { } amount)
        {
            if (amount < 0)
                return Result.Failure<VehicleEventContent>(DomainErrors.VehicleEvent.CostNegative);

            var costResult = Money.Create(amount, (await settingsProvider.GetAsync(cancellationToken)).DefaultCurrency);
            if (costResult.IsFailure)
                return Result.Failure<VehicleEventContent>(costResult.Error);

            cost = costResult.Value;
        }

        return new VehicleEventContent(input.Kind, input.WorkId, input.HappenedOn, input.OdometerKm, cost, input.Comment);
    }

    /// <summary>Gets the current day where the vehicle works.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public Task<DateOnly> TodayAsync(Vehicle vehicle, CancellationToken cancellationToken) =>
        localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, vehicle.BranchId, cancellationToken);

    /// <summary>Takes over what an entry says about the vehicle.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="entry">The entry.</param>
    public void Apply(Vehicle vehicle, VehicleEvent entry) => vehicle.Apply(entry, timeProvider.GetUtcNow().UtcDateTime);
}
