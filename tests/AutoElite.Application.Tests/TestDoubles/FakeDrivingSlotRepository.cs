using AutoElite.Application.DrivingSlots;
using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeDrivingSlotRepository : InMemoryRepository<DrivingSlot>, IDrivingSlotRepository
{
    public Task<bool> HasOverlapAsync(
        Guid instructorId, Guid vehicleId, TimeInterval time, Guid? exceptSlotId = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(slot =>
            slot.Id != exceptSlotId
            && slot.Status != DrivingSlotStatus.Withdrawn
            && (slot.InstructorId == instructorId || slot.VehicleId == vehicleId)
            && slot.Time.Overlaps(time)));

    public Task<bool> StudentHasBookingAtAsync(
        Guid studentId, TimeInterval time, Guid exceptSlotId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(slot =>
            slot.Id != exceptSlotId
            && slot.Status != DrivingSlotStatus.Withdrawn
            && slot.CurrentBooking?.StudentId == studentId
            && slot.Time.Overlaps(time)));

    public Task<IReadOnlyList<DrivingSlot>> GetBookedForContractAfterAsync(
        Guid contractId, DateTime afterUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DrivingSlot>>([
            .. Items.Where(slot =>
                slot.Status == DrivingSlotStatus.Booked && slot.CurrentBooking!.ContractId == contractId && slot.Time.StartUtc > afterUtc)
        ]);

    public Task<IReadOnlyList<DrivingSlot>> GetAvailableStartingBetweenAsync(
        DateTime afterUtc, DateTime untilUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DrivingSlot>>([
            .. Items
                .Where(slot => slot.Status == DrivingSlotStatus.Available
                    && slot.Time.StartUtc > afterUtc && slot.Time.StartUtc <= untilUtc)
                .OrderBy(slot => slot.Time.StartUtc)
        ]);

    public Task<IReadOnlyList<DrivingSlot>> GetBookedStartingBetweenAsync(
        DateTime afterUtc, DateTime untilUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DrivingSlot>>([
            .. Items.Where(slot =>
                slot.Status == DrivingSlotStatus.Booked && slot.Time.StartUtc > afterUtc && slot.Time.StartUtc <= untilUtc)
        ]);

    public Task<IReadOnlyList<DrivingSlot>> GetOfVehicleAfterAsync(
        Guid vehicleId, DateTime afterUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DrivingSlot>>([
            .. Items
                .Where(slot => slot.VehicleId == vehicleId
                    && slot.Time.StartUtc > afterUtc
                    && (slot.Status is DrivingSlotStatus.Available or DrivingSlotStatus.Booked || slot.IsPaused))
                .OrderBy(slot => slot.Time.StartUtc)
        ]);

    public Task<IReadOnlyList<DrivingSlot>> GetOfInstructorAfterAsync(
        Guid instructorId, DateTime afterUtc, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DrivingSlot>>([
            .. Items
                .Where(slot => slot.InstructorId == instructorId
                    && slot.Time.StartUtc > afterUtc
                    && (slot.Status is DrivingSlotStatus.Available or DrivingSlotStatus.Booked || slot.IsPaused))
                .OrderBy(slot => slot.Time.StartUtc)
        ]);
}
