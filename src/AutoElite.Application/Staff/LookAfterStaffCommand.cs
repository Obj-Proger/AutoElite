using AutoElite.Application.Common.Localization;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Lists;
using AutoElite.Application.Notifications;
using AutoElite.Application.Settings;
using AutoElite.Application.Users;

namespace AutoElite.Application.Staff;

/// <summary>
/// Reminds members of the staff and the administrators that a document ends, and keeps the windows of the instructors in
/// line with their licences and absences as time passes.
/// </summary>
/// <remarks>
/// A scheduled job sends it every hour; reminders go out from the morning of the branch's day, each once. Runs must not
/// overlap.
/// </remarks>
[SystemRequest]
public sealed record LookAfterStaffCommand : ICommand;

/// <summary>Handles <see cref="LookAfterStaffCommand"/>.</summary>
internal sealed class LookAfterStaffCommandHandler(
    IStaffPaperRepository paperRepository,
    IListItemRepository listRepository,
    IUserRepository userRepository,
    IUserRoleRepository roleRepository,
    InstructorAvailability availability,
    WindowSync windowSync,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    Notifier notifier,
    TimeProvider timeProvider) : ICommandHandler<LookAfterStaffCommand>
{
    /// <summary>The hour of the branch's day from which reminders go out.</summary>
    public const int MorningHour = 9;

    /// <inheritdoc />
    public async Task<Result> Handle(LookAfterStaffCommand command, CancellationToken cancellationToken)
    {
        foreach (var instructor in await roleRepository.GetActiveHoldersAsync(UserRole.DrivingInstructor, null, cancellationToken))
            await windowSync.ApplyAsync(await availability.GetCalendarAsync(instructor.Id, cancellationToken), cancellationToken);

        await RemindAsync(cancellationToken);

        return Result.Success();
    }

    private async Task RemindAsync(CancellationToken cancellationToken)
    {
        var rules = (await settingsProvider.GetAsync(cancellationToken)).StaffRules;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        // A day of slack on both sides covers the time zones of the branches; the day is checked again for each person.
        var utcToday = DateOnly.FromDateTime(utcNow);
        var ending = await paperRepository.GetEndingAsync(
            utcToday.AddDays(-1), utcToday.AddDays(rules.PaperWarningDays + 1), cancellationToken);
        if (ending.Count == 0)
            return;

        var kinds = (await listRepository.GetListAsync(SchoolList.StaffPapers, cancellationToken))
            .ToDictionary(item => item.Id, ListItemName.Of);
        foreach (var paper in ending)
        {
            if (await userRepository.GetByIdAsync(paper.UserId, cancellationToken) is not { IsActive: true } user)
                continue;

            var localNow = await localTimes.ToLocalAsync(utcNow, user.BranchId, cancellationToken);
            if (localNow.Hour < MorningHour || !paper.TryRemind(DateOnly.FromDateTime(localNow), rules.PaperReminderDays))
                continue;

            var subject = EntityReference.Create(EntityKind.User, user.Id).Value;
            var kind = kinds.GetValueOrDefault(paper.KindId);
            notifier.NotifyAll(
                [user], NotificationType.StaffPaperExpiring, subject, NotificationTexts.OwnPaperExpiring, utcNow, kind, paper.ValidUntil);
            var administrators = await roleRepository.GetActiveHoldersAsync(UserRole.Administrator, user.BranchId, cancellationToken);
            notifier.NotifyAll(
                administrators.Where(administrator => administrator.Id != user.Id),
                NotificationType.StaffPaperExpiring, subject, NotificationTexts.StaffPaperExpiring, utcNow,
                user.FullName.ToString(), kind, paper.ValidUntil);
        }
    }
}
