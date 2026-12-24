using AutoElite.Application.Common.Localization;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Lists;
using AutoElite.Application.Notifications;
using AutoElite.Application.Settings;
using AutoElite.Application.StaffTasks;
using AutoElite.Application.Users;

namespace AutoElite.Application.Staff;

/// <summary>
/// Reminds members of the staff and the administrators that a document ends, sets a task to renew it, and keeps the windows of
/// the instructors in line with their licences and absences as time passes.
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
    DeadlineTasks deadlineTasks,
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

        // A day of slack covers the time zones of the branches; the day is checked again for each person.
        var ending = await paperRepository.GetEndingAsync(
            DateOnly.FromDateTime(utcNow).AddDays(rules.PaperWarningDays + 1), cancellationToken);
        var openTasks = await deadlineTasks.GetOpenAsync(EntityKind.User, cancellationToken);
        var dueSourceIds = new HashSet<Guid>();

        var kinds = (await listRepository.GetListAsync(SchoolList.StaffPapers, cancellationToken))
            .ToDictionary(item => item.Id, ListItemName.Of);
        foreach (var paper in ending)
        {
            if (await userRepository.GetByIdAsync(paper.UserId, cancellationToken) is not { IsActive: true } user)
                continue;

            dueSourceIds.Add(paper.Id);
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
            await deadlineTasks.SetAsync(
                new SourceDeadline(
                    paper.Id, subject, TaskPriority.High, paper.ValidUntil,
                    SystemTaskTexts.StaffPaper, [kind], SystemTaskTexts.PaperEnds, [paper.ValidUntil]),
                user.Id, user.BranchId, openTasks, utcNow, cancellationToken);
        }

        DeadlineTasks.CloseSettled(openTasks, dueSourceIds, utcNow);
    }
}
