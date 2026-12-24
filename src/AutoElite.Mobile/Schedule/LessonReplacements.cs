using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The booked driving lessons that cannot take place as planned, because the car is in repair or the instructor is away,
/// and the cars and instructors free at their time. Changing a lesson needs the network.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class LessonReplacements(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the lessons to move.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The lessons with what each of them lacks.</returns>
    public Task<Cached<IReadOnlyList<LessonToMoveItem>>> ReadAsync(CancellationToken cancellationToken) =>
        cache.GetListAsync(
            "driving-slots/to-move",
            token => createApi().Api.V1.DrivingSlots.ToMove.GetAsync(cancellationToken: token),
            LessonToMoveItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Finds a car that suits a lesson and is free at its time.</summary>
    /// <param name="slotId">The slot of the lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The car that fits best, or <see langword="null"/> when none is free.</returns>
    public async Task<VehicleItem?> FindVehicleAsync(Guid slotId, CancellationToken cancellationToken) =>
        (await createApi().Api.V1.DrivingSlots[slotId].ReplacementVehicles.GetAsync(cancellationToken: cancellationToken))?.FirstOrDefault();

    /// <summary>Finds an instructor who is free at the time of a lesson.</summary>
    /// <param name="slotId">The slot of the lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The instructor who fits best, or <see langword="null"/> when nobody is free.</returns>
    public async Task<ReplacementInstructorItem?> FindInstructorAsync(Guid slotId, CancellationToken cancellationToken) =>
        (await createApi().Api.V1.DrivingSlots[slotId].ReplacementInstructors.GetAsync(cancellationToken: cancellationToken))?.FirstOrDefault();

    /// <summary>Gives a lesson another car, another instructor or both, at the same time; the student is told.</summary>
    /// <param name="slot">The slot of the lesson.</param>
    /// <param name="vehicleId">The new car, or <see langword="null"/> to keep the car.</param>
    /// <param name="instructorId">The new instructor, or <see langword="null"/> to keep the instructor.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the lesson is changed.</returns>
    public Task ReplaceAsync(DrivingSlotItem slot, Guid? vehicleId, Guid? instructorId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var slotId = slot.Id ?? Guid.Empty;

        return createApi().Api.V1.DrivingSlots[slotId].Move.PostAsync(
            new MoveDrivingSlotCommand
            {
                SlotId = slotId,
                StartUtc = slot.StartUtc,
                EndUtc = slot.EndUtc,
                InstructorId = instructorId ?? slot.InstructorId,
                VehicleId = vehicleId ?? slot.VehicleId
            },
            cancellationToken: cancellationToken);
    }

    /// <summary>Cancels a lesson without costing the student hours and asks them to choose another time.</summary>
    /// <param name="slotId">The slot of the lesson.</param>
    /// <param name="reason">What the student is told.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the booking is cancelled.</returns>
    public Task ReleaseAsync(Guid slotId, string reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingSlots[slotId].CancelBooking.PostAsync(
            new CancelDrivingBookingCommand { SlotId = slotId, Reason = reason }, cancellationToken: cancellationToken);
}
