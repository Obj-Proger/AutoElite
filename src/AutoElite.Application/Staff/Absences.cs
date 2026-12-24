using AutoElite.Application.Common.Localization;
using AutoElite.Application.Common.Validation;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Notifications;
using AutoElite.Application.Settings;
using AutoElite.Application.TheoryLessons;
using AutoElite.Application.Users;
using FluentValidation;

namespace AutoElite.Application.Staff;

/// <summary>
/// Enters an absence: an administrator for anyone, everyone else for themselves. A sick leave and whatever an administrator
/// enters are in force at once; a vacation asked for by a member of the staff waits for an administrator, if the school
/// wants so.
/// </summary>
/// <param name="Kind">Why the staff member is away.</param>
/// <param name="From">The first day away.</param>
/// <param name="Until">The last day away.</param>
/// <param name="Comment">A comment, if given.</param>
/// <param name="StandInId">Who takes over meanwhile, if anyone is named.</param>
/// <param name="UserId">The staff member; empty for the caller.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor, UserRole.DrivingInstructor)]
public sealed record EnterAbsenceCommand(
    AbsenceKind Kind, DateOnly From, DateOnly Until, string? Comment, Guid? StandInId, Guid? UserId = null) : ICommand<AbsenceOutcome>;

/// <summary>What became of an absence and of the windows of the staff member.</summary>
/// <param name="AbsenceId">The absence.</param>
/// <param name="Status">Whether it is in force or waits for a decision.</param>
/// <param name="Windows">What changed in the driving schedule.</param>
public sealed record AbsenceOutcome(Guid AbsenceId, AbsenceStatus Status, WindowChangeSummary Windows);

/// <summary>Handles <see cref="EnterAbsenceCommand"/>.</summary>
internal sealed class EnterAbsenceCommandHandler(
    StaffAccess access, StaffAbsences absences, IStaffAbsenceRepository absenceRepository, ICurrentUser currentUser)
    : ICommandHandler<EnterAbsenceCommand, AbsenceOutcome>
{
    /// <inheritdoc />
    public async Task<Result<AbsenceOutcome>> Handle(EnterAbsenceCommand command, CancellationToken cancellationToken)
    {
        var userResult = await access.LoadAsync(command.UserId, cancellationToken);
        if (userResult.IsFailure)
            return Result.Failure<AbsenceOutcome>(userResult.Error);

        var user = userResult.Value;
        var plan = new AbsencePlan(command.From, command.Until, command.Comment, command.StandInId);
        var absenceResult = StaffAbsence.Enter(
            user.Id, command.Kind, plan, await absences.NeedApprovalAsync(command.Kind, cancellationToken),
            currentUser.GetRequiredUserId());
        if (absenceResult.IsFailure)
            return Result.Failure<AbsenceOutcome>(absenceResult.Error);

        var absence = absenceResult.Value;
        var checkResult = await absences.CheckAsync(absence, cancellationToken);
        if (checkResult.IsFailure)
            return Result.Failure<AbsenceOutcome>(checkResult.Error);

        absenceRepository.Add(absence);

        return await absences.FollowAsync(absence, user, cancellationToken);
    }
}

/// <summary>
/// Changes the days, the comment and the stand-in of an absence. New days of a vacation asked for by a member of the staff
/// wait for an administrator again.
/// </summary>
/// <param name="AbsenceId">The absence.</param>
/// <param name="From">The first day away.</param>
/// <param name="Until">The last day away.</param>
/// <param name="Comment">A comment, if given.</param>
/// <param name="StandInId">Who takes over meanwhile, if anyone is named.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor, UserRole.DrivingInstructor)]
public sealed record ChangeAbsenceCommand(Guid AbsenceId, DateOnly From, DateOnly Until, string? Comment, Guid? StandInId)
    : ICommand<AbsenceOutcome>;

/// <summary>Handles <see cref="ChangeAbsenceCommand"/>.</summary>
internal sealed class ChangeAbsenceCommandHandler(StaffAbsences absences) : ICommandHandler<ChangeAbsenceCommand, AbsenceOutcome>
{
    /// <inheritdoc />
    public async Task<Result<AbsenceOutcome>> Handle(ChangeAbsenceCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await absences.LoadAsync(command.AbsenceId, cancellationToken);
        if (loadResult.IsFailure)
            return Result.Failure<AbsenceOutcome>(loadResult.Error);

        var (absence, user) = loadResult.Value;
        var result = absence.Change(
            new AbsencePlan(command.From, command.Until, command.Comment, command.StandInId),
            await absences.NeedApprovalAsync(absence.Kind, cancellationToken));
        if (result.IsFailure)
            return Result.Failure<AbsenceOutcome>(result.Error);

        var checkResult = await absences.CheckAsync(absence, cancellationToken);

        return checkResult.IsSuccess
            ? await absences.FollowAsync(absence, user, cancellationToken)
            : Result.Failure<AbsenceOutcome>(checkResult.Error);
    }
}

/// <summary>Approves or declines an absence that waits for a decision.</summary>
/// <param name="AbsenceId">The absence.</param>
/// <param name="IsApproved">Whether it is approved.</param>
/// <param name="Note">Why it is declined, if a reason is given.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record DecideAbsenceCommand(Guid AbsenceId, bool IsApproved, string? Note = null) : ICommand<AbsenceOutcome>;

/// <summary>Handles <see cref="DecideAbsenceCommand"/>.</summary>
internal sealed class DecideAbsenceCommandHandler(StaffAbsences absences, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<DecideAbsenceCommand, AbsenceOutcome>
{
    /// <inheritdoc />
    public async Task<Result<AbsenceOutcome>> Handle(DecideAbsenceCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await absences.LoadAsync(command.AbsenceId, cancellationToken);
        if (loadResult.IsFailure)
            return Result.Failure<AbsenceOutcome>(loadResult.Error);

        var (absence, user) = loadResult.Value;
        var callerId = currentUser.GetRequiredUserId();
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var result = command.IsApproved
            ? absence.Approve(callerId, utcNow)
            : absence.Decline(callerId, command.Note, utcNow);

        return result.IsSuccess
            ? await absences.FollowAsync(absence, user, cancellationToken)
            : Result.Failure<AbsenceOutcome>(result.Error);
    }
}

/// <summary>
/// Calls an absence off. One that has begun ends the day before, so the staff member is back today; the windows closed for
/// the remaining days open again.
/// </summary>
/// <param name="AbsenceId">The absence.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor, UserRole.DrivingInstructor)]
public sealed record CancelAbsenceCommand(Guid AbsenceId) : ICommand<AbsenceOutcome>;

/// <summary>Handles <see cref="CancelAbsenceCommand"/>.</summary>
internal sealed class CancelAbsenceCommandHandler(
    StaffAbsences absences, LocalTimes localTimes, ICurrentUser currentUser, TimeProvider timeProvider)
    : ICommandHandler<CancelAbsenceCommand, AbsenceOutcome>
{
    /// <inheritdoc />
    public async Task<Result<AbsenceOutcome>> Handle(CancelAbsenceCommand command, CancellationToken cancellationToken)
    {
        var loadResult = await absences.LoadAsync(command.AbsenceId, cancellationToken);
        if (loadResult.IsFailure)
            return Result.Failure<AbsenceOutcome>(loadResult.Error);

        var (absence, user) = loadResult.Value;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var result = absence.Cancel(
            currentUser.GetRequiredUserId(), await localTimes.TodayAsync(utcNow, user.BranchId, cancellationToken), utcNow);

        return result.IsSuccess
            ? await absences.FollowAsync(absence, user, cancellationToken)
            : Result.Failure<AbsenceOutcome>(result.Error);
    }
}

/// <summary>Counts what an absence on these days would touch, without saving anything.</summary>
/// <param name="From">The first day away.</param>
/// <param name="Until">The last day away.</param>
/// <param name="UserId">The staff member; empty for the caller.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor, UserRole.DrivingInstructor)]
public sealed record PreviewAbsenceQuery(DateOnly From, DateOnly Until, Guid? UserId = null) : IQuery<AbsencePreview>;

/// <summary>What an absence would touch.</summary>
/// <param name="FreeWindows">The free driving windows that would close.</param>
/// <param name="DrivingLessons">The booked driving lessons that would need another instructor or time.</param>
/// <param name="TheoryLessons">The planned theory lessons that would need another teacher or time.</param>
/// <param name="OpenTasks">The open tasks of the staff member that are due by the last day away.</param>
public sealed record AbsencePreview(int FreeWindows, int DrivingLessons, int TheoryLessons, int OpenTasks);

/// <summary>Handles <see cref="PreviewAbsenceQuery"/>.</summary>
internal sealed class PreviewAbsenceQueryHandler(
    StaffAccess access,
    InstructorAvailability availability,
    IDrivingSlotRepository slotRepository,
    ITheoryLessonQueries lessonQueries,
    IStaffQueries staffQueries,
    TimeProvider timeProvider) : IQueryHandler<PreviewAbsenceQuery, AbsencePreview>
{
    /// <inheritdoc />
    public async Task<Result<AbsencePreview>> Handle(PreviewAbsenceQuery query, CancellationToken cancellationToken)
    {
        var userResult = await access.LoadAsync(query.UserId, cancellationToken);
        if (userResult.IsFailure)
            return Result.Failure<AbsencePreview>(userResult.Error);

        var userId = userResult.Value.Id;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var calendar = await availability.GetCalendarAsync(userId, cancellationToken);
        var slots = (await slotRepository.GetOfInstructorAfterAsync(userId, utcNow, cancellationToken))
            .Where(slot => calendar.DayOf(slot.Time.StartUtc) is var day && day >= query.From && day <= query.Until)
            .ToList();
        var lessons = await lessonQueries.GetScheduleAsync(
            new TheoryScheduleFilter(
                TimeInterval.Create(calendar.StartOf(query.From), calendar.StartOf(query.Until.AddDays(1))).Value,
                userId, null, null, TheoryLessonStatus.Scheduled),
            DataScope.SchoolWide,
            cancellationToken);

        return new AbsencePreview(
            slots.Count(slot => slot.Status == DrivingSlotStatus.Available),
            slots.Count(slot => slot.Status == DrivingSlotStatus.Booked),
            lessons.Count(lesson => lesson.InstructorId == userId && lesson.StartUtc > utcNow),
            await staffQueries.CountOpenTasksAsync(
                userId, calendar.StartOf(query.Until.AddDays(1)), cancellationToken));
    }
}

/// <summary>Checks the days.</summary>
internal sealed class PreviewAbsenceQueryValidator : AbstractValidator<PreviewAbsenceQuery>
{
    public PreviewAbsenceQueryValidator() =>
        RuleFor(query => query.Until).GreaterThanOrEqualTo(query => query.From).WithError(DomainErrors.StaffAbsence.EndsBeforeStart);
}

/// <summary>
/// Lists absences: an administrator sees those of everyone, a manager when the staff of their branches are away, and an
/// instructor their own.
/// </summary>
/// <param name="From">Only absences that end on this day or later; empty for all.</param>
/// <param name="Until">Only absences that start on this day or earlier; empty for all.</param>
/// <param name="UserId">Only absences of this staff member; empty for all.</param>
/// <param name="OnlyRequested">Whether only those that wait for a decision are listed.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor, UserRole.DrivingInstructor)]
public sealed record GetAbsencesQuery(DateOnly? From = null, DateOnly? Until = null, Guid? UserId = null, bool OnlyRequested = false)
    : IQuery<IReadOnlyList<AbsenceItem>>;

/// <summary>Handles <see cref="GetAbsencesQuery"/>.</summary>
internal sealed class GetAbsencesQueryHandler(IStaffQueries staffQueries, StaffViews views, ICurrentUser currentUser)
    : IQueryHandler<GetAbsencesQuery, IReadOnlyList<AbsenceItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AbsenceItem>>> Handle(GetAbsencesQuery query, CancellationToken cancellationToken)
    {
        var isOffice = currentUser.IsInAnyRole(UserRole.Administrator, UserRole.Manager);
        var rows = await staffQueries.GetAbsencesAsync(
            new AbsenceFilter(
                query.From, query.Until, isOffice ? query.UserId : currentUser.GetRequiredUserId(), query.OnlyRequested),
            isOffice ? DataScope.For(currentUser) : DataScope.SchoolWide,
            cancellationToken);

        return Result.Success<IReadOnlyList<AbsenceItem>>([.. rows.Select(views.ToItem)]);
    }
}

/// <summary>Loads and checks absences and follows their changes through.</summary>
internal sealed class StaffAbsences(
    IStaffAbsenceRepository absenceRepository,
    IUserRepository userRepository,
    IUserRoleRepository roleRepository,
    StaffAccess access,
    InstructorAvailability availability,
    WindowSync windowSync,
    SchoolSettingsProvider settingsProvider,
    Notifier notifier,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>Tells whether an absence the caller enters has to be approved.</summary>
    /// <param name="kind">Why the staff member is away.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<bool> NeedApprovalAsync(AbsenceKind kind, CancellationToken cancellationToken) =>
        !access.MayManage
        && kind != AbsenceKind.SickLeave
        && (await settingsProvider.GetAsync(cancellationToken)).VacationNeedsApproval;

    /// <summary>Loads an absence the caller may change, with the staff member.</summary>
    /// <param name="absenceId">The absence.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<(StaffAbsence Absence, User User)>> LoadAsync(Guid absenceId, CancellationToken cancellationToken) =>
        await absenceRepository.GetByIdAsync(absenceId, cancellationToken) is { } absence
        && access.MaySeeDetails(absence.UserId)
        && await userRepository.GetByIdAsync(absence.UserId, cancellationToken) is { } user
            ? (absence, user)
            : Result.Failure<(StaffAbsence, User)>(ApplicationErrors.NotFound<StaffAbsence>());

    /// <summary>Checks the stand-in and that the staff member has no other absence on the days.</summary>
    /// <param name="absence">The new or changed absence.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result> CheckAsync(StaffAbsence absence, CancellationToken cancellationToken)
    {
        if (absence.StandInId is { } standInId
            && await access.CheckAsync(standInId, cancellationToken) is { IsFailure: true } standInResult)
            return standInResult;

        return await absenceRepository.HasOverlapAsync(
            absence.UserId, absence.From, absence.Until, absence.Id, cancellationToken)
            ? Result.Failure(ApplicationErrors.Staff.AbsenceOverlaps)
            : Result.Success();
    }

    /// <summary>Brings the windows of the staff member in line with an absence and tells whom it concerns.</summary>
    /// <param name="absence">The new or changed absence, not saved yet.</param>
    /// <param name="user">The staff member.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<AbsenceOutcome> FollowAsync(StaffAbsence absence, User user, CancellationToken cancellationToken)
    {
        var windows = await access.HoldsAsync(user.Id, UserRole.DrivingInstructor, cancellationToken)
            ? await windowSync.ApplyAsync(await availability.GetCalendarAsync(absence, cancellationToken), cancellationToken)
            : WindowChangeSummary.None;
        await TellAsync(absence, user, cancellationToken);

        return new AbsenceOutcome(absence.Id, absence.Status, windows);
    }

    private async Task TellAsync(StaffAbsence absence, User user, CancellationToken cancellationToken)
    {
        var callerId = currentUser.GetRequiredUserId();
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var subject = EntityReference.Create(EntityKind.User, user.Id).Value;
        if (user.Id == callerId)
        {
            var administrators = await roleRepository.GetActiveHoldersAsync(UserRole.Administrator, user.BranchId, cancellationToken);
            var text = absence.Status switch
            {
                AbsenceStatus.Requested => NotificationTexts.AbsenceRequested,
                AbsenceStatus.Cancelled => NotificationTexts.AbsenceCancelledByStaff,
                _ => NotificationTexts.AbsenceReported
            };
            notifier.NotifyAll(
                administrators.Where(administrator => administrator.Id != callerId),
                NotificationType.AbsenceRequested, subject, text, utcNow, user.FullName.ToString(), absence.From, absence.Until);
        }
        else
        {
            var text = absence.Status switch
            {
                AbsenceStatus.Declined => NotificationTexts.AbsenceDeclined,
                AbsenceStatus.Cancelled => NotificationTexts.AbsenceCancelled,
                _ => NotificationTexts.AbsenceInForce
            };
            notifier.NotifyAll([user], NotificationType.AbsenceDecided, subject, text, utcNow, absence.From, absence.Until);
        }

        if (absence is { Status: AbsenceStatus.Approved, StandInId: { } standInId } && standInId != callerId)
        {
            await notifier.NotifyAsync(
                standInId, NotificationType.StandInNamed, subject, NotificationTexts.StandInNamed, utcNow, cancellationToken,
                user.FullName.ToString(), absence.From, absence.Until);
        }
    }
}
