using AutoElite.Application.Contracts;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Settings;

namespace AutoElite.Application.DrivingPractice;

/// <summary>
/// Offers free driving windows to the students of the waiting list, in the order they joined. A window is held for one
/// student at a time; one that starts too soon to be held is shown to every suitable student at once.
/// </summary>
/// <remarks>
/// A window is offered in the transaction that frees or opens it, so that nobody books it past the list, and once a
/// minute for the students whose turn comes when another lets the window go.
/// </remarks>
internal sealed class WindowOffers(
    IWaitingListRepository waitingListRepository,
    IDrivingSlotRepository slotRepository,
    IContractRepository contractRepository,
    IRepository<Vehicle> vehicleRepository,
    StudentBookings studentBookings,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    TimeProvider timeProvider)
{
    private readonly Dictionary<Guid, StudentBookingState> _states = [];
    private IReadOnlyList<WaitingListEntry>? _entries;

    /// <summary>Offers windows that are free now, the earliest first.</summary>
    /// <param name="slots">The windows, tracked by the unit of work.</param>
    /// <param name="exceptStudentId">The student who just let the windows go, if any; they are never offered to them again.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task OfferAsync(IEnumerable<DrivingSlot> slots, Guid? exceptStudentId, CancellationToken cancellationToken)
    {
        var rules = (await settingsProvider.GetAsync(cancellationToken)).PracticeRules;
        if (!rules.WaitingList)
            return;

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        _entries ??= await waitingListRepository.GetOpenAsync(cancellationToken);
        if (_entries.Count == 0)
            return;

        foreach (var slot in slots.OrderBy(slot => slot.Time.StartUtc))
        {
            if (slot.Status != DrivingSlotStatus.Available || slot.Time.StartUtc <= utcNow || slot.IsHeldAt(utcNow))
                continue;

            var toAll = slot.Time.StartUtc - utcNow < TimeSpan.FromHours(rules.OpenToAllHours);
            foreach (var entry in _entries)
            {
                if (entry.StudentId == exceptStudentId)
                    entry.Skip(slot.Id);

                if (entry.WasOffered(slot.Id)
                    || (!toAll && entry.OfferedSlotId is not null)
                    || !await SuitsAsync(entry, slot, cancellationToken))
                    continue;

                if (toAll)
                {
                    entry.Announce(slot, utcNow);
                    continue;
                }

                var holdUntil = utcNow.AddMinutes(rules.HoldMinutes);
                if (entry.Offer(slot, holdUntil < slot.Time.StartUtc ? holdUntil : slot.Time.StartUtc, utcNow).IsSuccess)
                    break;
            }
        }
    }

    /// <summary>
    /// Closes the student's place in the list when they book a window that suits it, and lets go of another window held
    /// for them.
    /// </summary>
    /// <param name="contract">The contract the window was booked for.</param>
    /// <param name="slot">The window.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task OnBookedAsync(Contract contract, DrivingSlot slot, CancellationToken cancellationToken)
    {
        var entry = await waitingListRepository.GetOpenOfContractAsync(contract.Id, cancellationToken);
        if (entry is null || (!entry.WasOffered(slot.Id) && !await IsWantedAsync(entry, contract.BranchId, slot, cancellationToken)))
            return;

        var heldSlotId = entry.OfferedSlotId;
        entry.MarkBooked();
        if (heldSlotId is { } id && id != slot.Id)
            await ReleaseAsync(id, contract.StudentId, cancellationToken);
    }

    /// <summary>Lets go of the window held for the student and offers it to the next one.</summary>
    /// <param name="entry">The student's place in the list.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> PassAsync(WaitingListEntry entry, CancellationToken cancellationToken)
    {
        var slotId = entry.OfferedSlotId;
        var result = entry.PassOffer();
        if (result.IsSuccess && slotId is { } id)
            await ReleaseAsync(id, entry.StudentId, cancellationToken);

        return result;
    }

    /// <summary>Forgets the offer of a window that was withdrawn, moved or booked by the school.</summary>
    /// <param name="slotId">The window.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task OnClosedAsync(Guid slotId, CancellationToken cancellationToken)
    {
        _entries ??= await waitingListRepository.GetOpenAsync(cancellationToken);
        foreach (var entry in _entries.Where(entry => entry.OfferedSlotId == slotId))
            entry.PassOffer();
    }

    /// <summary>
    /// Ends the waits that are over, lets go of the windows whose time to answer has passed and offers every free window to
    /// the student next in turn.
    /// </summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var rules = (await settingsProvider.GetAsync(cancellationToken)).PracticeRules;
        _entries ??= await waitingListRepository.GetOpenAsync(cancellationToken);
        if (_entries.Count == 0)
            return;

        foreach (var entry in _entries)
        {
            var contract = await contractRepository.GetByIdAsync(entry.ContractId, cancellationToken);
            var today = await localTimes.TodayAsync(utcNow, contract?.BranchId, cancellationToken);
            var isOver = !rules.WaitingList || contract is not { Status: ContractStatus.Active } || entry.UntilDate < today;
            if (!isOver && !(entry.OfferExpiresAtUtc <= utcNow))
                continue;

            if (entry.OfferedSlotId is { } slotId
                && await slotRepository.GetByIdAsync(slotId, cancellationToken) is { } slot
                && slot.HeldForStudentId == entry.StudentId)
            {
                slot.ReleaseHold();
            }

            if (isOver)
                entry.Expire();
            else
                entry.PassOffer();
        }

        _entries = [.. _entries.Where(entry => entry.Status == WaitingListStatus.Waiting)];
        var windows = await slotRepository.GetAvailableStartingBetweenAsync(
            utcNow, utcNow.AddDays(rules.BookingHorizonDays + 1), cancellationToken);
        await OfferAsync(windows, null, cancellationToken);
    }

    private async Task ReleaseAsync(Guid slotId, Guid studentId, CancellationToken cancellationToken)
    {
        if (await slotRepository.GetByIdAsync(slotId, cancellationToken) is not { } slot || slot.HeldForStudentId != studentId)
            return;

        slot.ReleaseHold();
        await OfferAsync([slot], studentId, cancellationToken);
    }

    /// <summary>Decides whether the student wants the window and may book it.</summary>
    private async Task<bool> SuitsAsync(WaitingListEntry entry, DrivingSlot slot, CancellationToken cancellationToken)
    {
        // The time is checked before anything is read: most windows suit few of the students.
        if (entry.InstructorId is { } instructorId && instructorId != slot.InstructorId)
            return false;

        var contract = await contractRepository.GetByIdAsync(entry.ContractId, cancellationToken);
        if (contract is not { Status: ContractStatus.Active }
            || contract.Category != slot.Category
            || contract.Transmission != slot.Transmission
            || !await IsWantedAsync(entry, contract.BranchId, slot, cancellationToken))
            return false;

        var vehicle = await vehicleRepository.GetByIdAsync(slot.VehicleId, cancellationToken);
        if (contract.BranchId is { } branchId && !DataScope.ForBranch(branchId).Includes(vehicle?.BranchId))
            return false;

        if (await slotRepository.StudentHasBookingAtAsync(entry.StudentId, slot.Time, slot.Id, cancellationToken))
            return false;

        if (!_states.TryGetValue(contract.Id, out var state))
            _states[contract.Id] = state = await studentBookings.LoadAsync(contract, cancellationToken);

        return (await studentBookings.CheckAsync(contract, slot, state, cancellationToken)).IsSuccess;
    }

    private async Task<bool> IsWantedAsync(
        WaitingListEntry entry, Guid? branchId, DrivingSlot slot, CancellationToken cancellationToken) =>
        entry.Suits(
            slot.InstructorId,
            await localTimes.ToLocalAsync(slot.Time.StartUtc, branchId, cancellationToken),
            await localTimes.ToLocalAsync(slot.Time.EndUtc, branchId, cancellationToken));
}
