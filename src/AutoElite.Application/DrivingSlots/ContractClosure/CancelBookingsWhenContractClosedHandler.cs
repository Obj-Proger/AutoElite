using AutoElite.Application.Common.Events;
using AutoElite.Application.Contracts;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.DrivingSlots.ContractClosure;

/// <summary>
/// Cancels the bookings of a completed or terminated contract for lessons that had not started when it was closed,
/// so that the slots become available to other students.
/// </summary>
/// <remarks>
/// The cancellation has no user, which marks it as made by the system; the notification of the student is worded
/// from the event, and <see cref="Reason"/> stays in the booking for the staff.
/// </remarks>
internal sealed class CancelBookingsWhenContractClosedHandler(
    IDrivingSlotRepository slotRepository,
    IContractRepository contractRepository,
    IWaitingListRepository waitingListRepository,
    WindowOffers windowOffers,
    VehicleAvailability availability)
    : IDomainEventHandler<ContractClosedDomainEvent>
{
    /// <summary>The reason recorded on the cancelled bookings.</summary>
    public const string Reason = "The contract was closed.";

    /// <inheritdoc />
    public async Task Handle(ContractClosedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        var slots = await slotRepository.GetBookedForContractAfterAsync(
            domainEvent.ContractId, domainEvent.OccurredOnUtc, cancellationToken);

        var contract = await contractRepository.GetByIdAsync(domainEvent.ContractId, cancellationToken);
        if (contract is null)
            return;

        // The student waits for no window any more.
        if (await waitingListRepository.GetOpenOfContractAsync(domainEvent.ContractId, cancellationToken) is { } waiting)
        {
            await windowOffers.PassAsync(waiting, cancellationToken);
            waiting.Leave();
        }

        // Cancelling at the time of closing keeps the history right even if the event is delivered late.
        foreach (var slot in slots)
            slot.CancelBooking(contract, null, Reason, MissedLessonTerms.None, domainEvent.OccurredOnUtc);

        await availability.PauseUnusableAsync(slots, cancellationToken);
        await windowOffers.OfferAsync(slots, domainEvent.StudentId, cancellationToken);
    }
}
