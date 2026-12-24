using AutoElite.Application.Common.Localization;
using AutoElite.Application.DrivingPractice;
using AutoElite.Application.Notifications;
using AutoElite.Application.Staff;
using AutoElite.Application.Users;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.DrivingSlots;

/// <summary>
/// Follows a change of a vehicle or an instructor through: closes and opens the windows, offers the opened ones to the
/// waiting list and tells the office of the lessons to move.
/// </summary>
internal sealed class WindowSync(
    VehicleAvailability vehicles,
    DrivingWindows windows,
    WindowOffers windowOffers,
    IUserRoleRepository roleRepository,
    Notifier notifier,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>Brings the windows of a vehicle in line with the days it can be used on now.</summary>
    /// <param name="vehicle">The changed vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What changed, in numbers.</returns>
    public async Task<WindowChangeSummary> ApplyAsync(Vehicle vehicle, CancellationToken cancellationToken) =>
        await ApplyAsync(await vehicles.GetCalendarAsync(vehicle, cancellationToken), cancellationToken);

    /// <summary>Brings the windows of a vehicle in line with the days it can be used on.</summary>
    /// <param name="calendar">The days.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What changed, in numbers.</returns>
    public async Task<WindowChangeSummary> ApplyAsync(VehicleCalendar calendar, CancellationToken cancellationToken)
    {
        var vehicle = calendar.Vehicle;

        return await FinishAsync(
            await windows.SyncAsync(calendar, cancellationToken),
            vehicle.BranchId,
            EntityReference.Create(EntityKind.Vehicle, vehicle.Id).Value,
            NotificationTexts.DrivingLessonsToMove,
            VehicleNames.Of(vehicle),
            cancellationToken);
    }

    /// <summary>Brings the windows of an instructor in line with the days they give lessons on.</summary>
    /// <param name="calendar">The days.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What changed, in numbers.</returns>
    public async Task<WindowChangeSummary> ApplyAsync(InstructorCalendar calendar, CancellationToken cancellationToken) =>
        await FinishAsync(
            await windows.SyncAsync(calendar, cancellationToken),
            calendar.BranchId,
            EntityReference.Create(EntityKind.User, calendar.InstructorId).Value,
            NotificationTexts.DrivingLessonsToMoveOfInstructor,
            calendar.Name,
            cancellationToken);

    private async Task<WindowChangeSummary> FinishAsync(
        WindowChanges changes,
        Guid? branchId,
        EntityReference subject,
        string textName,
        string subjectName,
        CancellationToken cancellationToken)
    {
        foreach (var slot in changes.Closed)
            await windowOffers.OnClosedAsync(slot.Id, cancellationToken);

        await windowOffers.OfferAsync(changes.Opened, null, cancellationToken);

        // The system closes windows day by day as terms end; the office is told only when a person changed something.
        if (changes.ToMove.Count > 0 && currentUser.UserId is { } callerId)
        {
            var managers = await roleRepository.GetActiveHoldersAsync(UserRole.Manager, branchId, cancellationToken);
            var administrators = await roleRepository.GetActiveHoldersAsync(UserRole.Administrator, branchId, cancellationToken);
            notifier.NotifyAll(
                managers.Concat(administrators).Where(user => user.Id != callerId),
                NotificationType.DrivingLessonsToMove, subject, textName, timeProvider.GetUtcNow().UtcDateTime, subjectName,
                changes.ToMove.Count);
        }

        return new WindowChangeSummary(changes.Closed.Count, changes.Opened.Count, changes.ToMove.Count);
    }
}
