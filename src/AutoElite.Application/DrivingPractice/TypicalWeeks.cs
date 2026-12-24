using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Places;
using AutoElite.Application.Settings;
using AutoElite.Application.Staff;
using AutoElite.Application.Theory;
using AutoElite.Application.Users;
using AutoElite.Application.Vehicles;

namespace AutoElite.Application.DrivingPractice;

/// <summary>The content of a typical week, as the form sends it.</summary>
/// <param name="LessonMinutes">The length of a lesson, in minutes.</param>
/// <param name="VehicleId">The vehicle.</param>
/// <param name="PlaceId">The place of the catalogue where lessons start; empty for none.</param>
/// <param name="PlaceText">A place typed by hand instead; empty for none.</param>
/// <param name="OpensAutomatically">Whether the windows open every night for the days open for booking.</param>
/// <param name="Windows">The windows of the week.</param>
public sealed record TypicalWeekInput(
    int LessonMinutes,
    Guid VehicleId,
    Guid? PlaceId,
    string? PlaceText,
    bool OpensAutomatically,
    IReadOnlyList<WeeklyWindowItem> Windows);

/// <summary>Gets the typical week of the signed-in instructor or, for the office, of an instructor of its branches.</summary>
/// <param name="InstructorId">The instructor; empty for the caller.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record GetTypicalWeekQuery(Guid? InstructorId = null) : IQuery<TypicalWeekAnswer>;

/// <summary>The typical week of an instructor, if they have one.</summary>
/// <param name="Week">The week, or <see langword="null"/> if none was made yet.</param>
public sealed record TypicalWeekAnswer(TypicalWeekDetails? Week);

/// <summary>Handles <see cref="GetTypicalWeekQuery"/>.</summary>
internal sealed class GetTypicalWeekQueryHandler(TypicalWeeks weeks, ITypicalWeekRepository weekRepository)
    : IQueryHandler<GetTypicalWeekQuery, TypicalWeekAnswer>
{
    /// <inheritdoc />
    public async Task<Result<TypicalWeekAnswer>> Handle(GetTypicalWeekQuery query, CancellationToken cancellationToken)
    {
        var ownerResult = await weeks.OwnerAsync(query.InstructorId, cancellationToken);
        if (ownerResult.IsFailure)
            return Result.Failure<TypicalWeekAnswer>(ownerResult.Error);

        var week = await weekRepository.GetOfInstructorAsync(ownerResult.Value, cancellationToken);

        return new TypicalWeekAnswer(week is null
            ? null
            : new TypicalWeekDetails(
                week.InstructorId,
                week.LessonMinutes,
                week.VehicleId,
                week.PlaceId,
                week.PlaceText,
                week.OpensAutomatically,
                [.. week.Windows.Select(window => new WeeklyWindowItem(window.Day, window.Start))]));
    }
}

/// <summary>Saves the typical week of an instructor. Windows that are open already do not change.</summary>
/// <param name="Week">The content.</param>
/// <param name="InstructorId">The instructor; empty for the caller.</param>
/// <param name="OpenNow">Whether to open the windows at once rather than at night.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record SaveTypicalWeekCommand(TypicalWeekInput Week, Guid? InstructorId = null, bool OpenNow = false)
    : ICommand<TypicalWeekPreview>;

/// <summary>Handles <see cref="SaveTypicalWeekCommand"/>; the answer says what was opened.</summary>
internal sealed class SaveTypicalWeekCommandHandler(TypicalWeeks weeks, ITypicalWeekRepository weekRepository)
    : ICommandHandler<SaveTypicalWeekCommand, TypicalWeekPreview>
{
    /// <inheritdoc />
    public async Task<Result<TypicalWeekPreview>> Handle(SaveTypicalWeekCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Week);

        var ownerResult = await weeks.OwnerAsync(command.InstructorId, cancellationToken);
        if (ownerResult.IsFailure)
            return Result.Failure<TypicalWeekPreview>(ownerResult.Error);

        var existing = await weekRepository.GetOfInstructorAsync(ownerResult.Value, cancellationToken);
        var weekResult = await weeks.ApplyAsync(existing, ownerResult.Value, command.Week, cancellationToken);
        if (weekResult.IsFailure)
            return Result.Failure<TypicalWeekPreview>(weekResult.Error);

        if (existing is null)
            weekRepository.Add(weekResult.Value);

        return command.OpenNow
            ? await weeks.OpenAsync(weekResult.Value, cancellationToken)
            : (await weeks.PlanAsync(weekResult.Value, cancellationToken)).Preview;
    }
}

/// <summary>Shows what the windows of a typical week would give, without saving anything.</summary>
/// <param name="Week">The content.</param>
/// <param name="InstructorId">The instructor; empty for the caller.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record PreviewTypicalWeekQuery(TypicalWeekInput Week, Guid? InstructorId = null) : IQuery<TypicalWeekPreview>;

/// <summary>Handles <see cref="PreviewTypicalWeekQuery"/>.</summary>
internal sealed class PreviewTypicalWeekQueryHandler(TypicalWeeks weeks) : IQueryHandler<PreviewTypicalWeekQuery, TypicalWeekPreview>
{
    /// <inheritdoc />
    public async Task<Result<TypicalWeekPreview>> Handle(PreviewTypicalWeekQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query.Week);

        var ownerResult = await weeks.OwnerAsync(query.InstructorId, cancellationToken);
        if (ownerResult.IsFailure)
            return Result.Failure<TypicalWeekPreview>(ownerResult.Error);

        // A week made only to be looked at is not added to the repository.
        var weekResult = await weeks.ApplyAsync(null, ownerResult.Value, query.Week, cancellationToken);

        return weekResult.IsFailure
            ? Result.Failure<TypicalWeekPreview>(weekResult.Error)
            : (await weeks.PlanAsync(weekResult.Value, cancellationToken)).Preview;
    }
}

/// <summary>Opens the windows of every typical week that opens by itself.</summary>
[SystemRequest]
public sealed record OpenTypicalWeeksCommand : ICommand;

/// <summary>Handles <see cref="OpenTypicalWeeksCommand"/>.</summary>
internal sealed class OpenTypicalWeeksCommandHandler(TypicalWeeks weeks, ITypicalWeekRepository weekRepository)
    : ICommandHandler<OpenTypicalWeeksCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(OpenTypicalWeeksCommand command, CancellationToken cancellationToken)
    {
        foreach (var week in await weekRepository.GetOpeningAutomaticallyAsync(cancellationToken))
        {
            if (await weeks.IsTeachingAsync(week, cancellationToken))
                await weeks.OpenAsync(week, cancellationToken);
        }

        return Result.Success();
    }
}

/// <summary>Makes, plans and opens typical weeks.</summary>
internal sealed class TypicalWeeks(
    IDrivingSlotRepository slotRepository,
    IRepository<Vehicle> vehicleRepository,
    IRepository<Place> placeRepository,
    INonWorkingDayRepository dayRepository,
    IUserRepository userRepository,
    IDrivingPracticeReader reader,
    DrivingInstructors instructors,
    DrivingSlotAccess slotAccess,
    WindowOffers windowOffers,
    VehicleAvailability vehicles,
    InstructorAvailability staff,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    /// <summary>Decides whose week the caller works with.</summary>
    /// <param name="instructorId">The instructor; <see langword="null"/> for the caller.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<Guid>> OwnerAsync(Guid? instructorId, CancellationToken cancellationToken)
    {
        var callerId = currentUser.GetRequiredUserId();
        if ((instructorId ?? callerId) == callerId && currentUser.IsInRole(UserRole.DrivingInstructor))
            return callerId;

        if (!slotAccess.IsOffice)
            return Result.Failure<Guid>(ApplicationErrors.DrivingPractice.NotADrivingInstructor);

        if (!await slotAccess.MayManageAsync(cancellationToken))
            return Result.Failure<Guid>(ApplicationErrors.Auth.PermissionNotGranted);

        var ownerId = instructorId ?? Guid.Empty;
        var result = await instructors.CheckInScopeAsync(ownerId, cancellationToken);

        return result.IsSuccess ? ownerId : Result.Failure<Guid>(result.Error);
    }

    /// <summary>Writes the content of a form to a week.</summary>
    /// <param name="week">The week to change; <see langword="null"/> to make one.</param>
    /// <param name="instructorId">The instructor.</param>
    /// <param name="input">The content.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<Result<TypicalWeek>> ApplyAsync(
        TypicalWeek? week, Guid instructorId, TypicalWeekInput input, CancellationToken cancellationToken)
    {
        var scope = DataScope.For(currentUser);
        var vehicle = await vehicleRepository.GetByIdAsync(input.VehicleId, cancellationToken);
        if (vehicle is null || !scope.Includes(vehicle.BranchId))
            return Result.Failure<TypicalWeek>(ApplicationErrors.NotFound<Vehicle>());

        var placeResult = await PlaceChecks.LoadAsync(placeRepository, input.PlaceId, input.PlaceText, scope, cancellationToken);
        if (placeResult.IsFailure)
            return Result.Failure<TypicalWeek>(placeResult.Error);

        List<WeeklyWindow> windows = [.. (input.Windows ?? []).Select(window => WeeklyWindow.At(window.Day, window.Start))];
        if (week is null)
        {
            return TypicalWeek.Create(
                instructorId, input.LessonMinutes, vehicle, placeResult.Value, windows, input.OpensAutomatically);
        }

        var result = week.Update(input.LessonMinutes, vehicle, placeResult.Value, windows, input.OpensAutomatically);

        return result.IsSuccess ? week : Result.Failure<TypicalWeek>(result.Error);
    }

    /// <summary>Determines whether the instructor of the week still works.</summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<bool> IsTeachingAsync(TypicalWeek week, CancellationToken cancellationToken) =>
        (await instructors.CheckAsync(week.InstructorId, null, cancellationToken)).IsSuccess;

    /// <summary>Works out which windows open from today to the last day open for booking.</summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<(TypicalWeekPlan Plan, TypicalWeekPreview Preview)> PlanAsync(
        TypicalWeek week, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var instructor = await userRepository.GetByIdAsync(week.InstructorId, cancellationToken);
        var timeZone = await localTimes.GetTimeZoneAsync(instructor?.BranchId, cancellationToken);
        var firstDay = await localTimes.TodayAsync(utcNow, instructor?.BranchId, cancellationToken);
        var lastDay = firstDay.AddDays((await settingsProvider.GetAsync(cancellationToken)).BookingHorizonDays);
        var daysOff = await dayRepository.GetAsync(firstDay, lastDay, cancellationToken);

        var vehicle = await vehicleRepository.GetByIdAsync(week.VehicleId, cancellationToken);
        var calendar = vehicle is null ? null : await vehicles.GetCalendarAsync(vehicle, cancellationToken);
        var working = await staff.GetCalendarAsync(week.InstructorId, cancellationToken);

        // The days are local, so a day more is read on both sides.
        var taken = await reader.GetTakenTimesAsync(
            week.InstructorId, week.VehicleId, utcNow.AddDays(-1), utcNow.AddDays(lastDay.DayNumber - firstDay.DayNumber + 2),
            cancellationToken);
        var plan = TypicalWeekPlanner.Plan(
            week, firstDay, lastDay, timeZone, utcNow, taken, day => daysOff.Any(off => off.Covers(day)),
            day => calendar?.ObstacleOn(day) is not null ? WindowSkipReason.VehicleUnavailable
                : working.ObstacleOn(day) is not null ? WindowSkipReason.InstructorUnavailable
                : null);

        return (plan, new TypicalWeekPreview(
            firstDay,
            lastDay,
            plan.ToOpen.Count,
            plan.AlreadyOpen,
            [.. plan.Skipped.Select(window => new SkippedWindowItem(window.Time.StartUtc, window.Time.EndUtc, window.Reason))]));
    }

    /// <summary>Opens the windows of the week and offers them to the waiting list.</summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What was opened. Nothing opens while the vehicle is out of use.</returns>
    public async Task<TypicalWeekPreview> OpenAsync(TypicalWeek week, CancellationToken cancellationToken)
    {
        var (plan, preview) = await PlanAsync(week, cancellationToken);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var vehicle = await vehicleRepository.GetByIdAsync(week.VehicleId, cancellationToken);
        var place = await PlaceOfAsync(week, cancellationToken);
        var opened = new List<DrivingSlot>();
        foreach (var time in vehicle is { IsActive: true } ? plan.ToOpen : [])
        {
            var slotResult = DrivingSlot.Offer(week.InstructorId, vehicle!, place, time, utcNow);
            if (slotResult.IsFailure)
                continue;

            slotRepository.Add(slotResult.Value);
            opened.Add(slotResult.Value);
        }

        await windowOffers.OfferAsync(opened, null, cancellationToken);

        return preview with { ToOpen = opened.Count };
    }

    /// <summary>A place that is no longer used is left out: the instructor agrees on another one.</summary>
    private async Task<LessonPlace> PlaceOfAsync(TypicalWeek week, CancellationToken cancellationToken) =>
        week.PlaceId is { } placeId && await placeRepository.GetByIdAsync(placeId, cancellationToken) is not { IsActive: true }
            ? LessonPlace.Unknown
            : week.Place;
}
