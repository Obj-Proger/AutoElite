using System.Globalization;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.DrivingSlots;
using AutoElite.Application.Settings;

namespace AutoElite.Application.DrivingPractice;

/// <summary>Gets the driving practice of a contract: hours, limits, own instructor, waiting list.</summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Student, UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record GetContractPracticeQuery(Guid ContractId) : IQuery<ContractPractice>;

/// <summary>Handles <see cref="GetContractPracticeQuery"/>.</summary>
internal sealed class GetContractPracticeQueryHandler(
    DrivingContractAccess contractAccess,
    StudentBookings studentBookings,
    MissedLessons missedLessons,
    IWaitingListRepository waitingListRepository,
    IDrivingSlotQueries slotQueries,
    IDrivingPracticeReader reader,
    SchoolSettingsProvider settingsProvider,
    IErrorLocalizer errorLocalizer) : IQueryHandler<GetContractPracticeQuery, ContractPractice>
{
    /// <inheritdoc />
    public async Task<Result<ContractPractice>> Handle(GetContractPracticeQuery query, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(query.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return Result.Failure<ContractPractice>(accessResult.Error);

        var (contract, profile, caller) = accessResult.Value;
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var rules = settings.PracticeRules;
        var state = await studentBookings.LoadAsync(contract, cancellationToken);
        var terms = await missedLessons.TermsAsync(cancellationToken);
        var waiting = await waitingListRepository.GetOpenOfContractAsync(contract.Id, cancellationToken);
        var changes = caller == PracticeCaller.Student ? [] : profile?.InstructorChanges ?? [];
        var people = await reader.GetPeopleAsync(
            PeopleOf(contract, profile, waiting, changes), cancellationToken);

        // A closed contract books nothing; of the limits only those that do not depend on the window are named here.
        var check = contract.Status == ContractStatus.Active
            ? DrivingBookingPolicy.CheckStudent(rules, state)
            : Result.Failure(DomainErrors.DrivingSlot.ContractNotActive);
        var problem = check.IsFailure ? errorLocalizer.Localize(check.Error, CultureInfo.CurrentUICulture) : null;

        return new ContractPractice(
            contract.Id,
            contract.Number,
            contract.StudentId,
            people.GetValueOrDefault(contract.StudentId)?.Name ?? string.Empty,
            contract.Category,
            contract.Transmission,
            PracticeHoursItem.From(state.Hours),
            state.ActiveBookings,
            rules.MaxActiveBookings,
            state.HoursInWeekOf(state.Today),
            rules.MaxHoursPerDay,
            rules.MaxHoursPerWeek,
            state.Today.AddDays(rules.BookingHorizonDays),
            problem?.Message,
            problem?.Code,
            (int)terms.FreeCancellationNotice.TotalHours,
            terms.Consequence,
            terms.Service?.Name,
            terms.Service?.Price.Amount,
            terms.Service?.Price.Currency.Code,
            rules.InstructorChoice,
            rules.StudentChangesInstructor,
            profile?.InstructorId is { } ownId ? people.GetValueOrDefault(ownId) : null,
            profile?.InstructorId is not null && !state.OwnInstructorIsFull,
            [
                .. changes
                    .OrderByDescending(change => change.ChangedAtUtc)
                    .Select(change => new InstructorChangeItem(
                        change.ChangedAtUtc,
                        change.InstructorId is { } id ? people.GetValueOrDefault(id)?.Name : null,
                        people.GetValueOrDefault(change.ChangedByUserId)?.Name,
                        change.Reason))
            ],
            profile?.OpenSkillIds ?? [],
            rules.WaitingList,
            rules.HoldMinutes,
            waiting is null ? null : await ToItemAsync(waiting, people, cancellationToken));
    }

    private static HashSet<Guid> PeopleOf(
        Contract contract, PracticeProfile? profile, WaitingListEntry? waiting, IReadOnlyList<InstructorChange> changes)
    {
        var ids = new HashSet<Guid> { contract.StudentId };
        foreach (var id in new[] { profile?.InstructorId, waiting?.InstructorId }.Concat(changes.Select(change => change.InstructorId)))
        {
            if (id is { } known)
                ids.Add(known);
        }

        ids.UnionWith(changes.Select(change => change.ChangedByUserId));

        return ids;
    }

    private async Task<WaitingListItem> ToItemAsync(
        WaitingListEntry entry, IReadOnlyDictionary<Guid, PersonItem> people, CancellationToken cancellationToken)
    {
        var offer = entry.OfferedSlotId is { } slotId ? await slotQueries.GetDetailsAsync(slotId, cancellationToken) : null;

        return new WaitingListItem(
            entry.Id,
            entry.InstructorId,
            entry.InstructorId is { } id ? people.GetValueOrDefault(id)?.Name : null,
            entry.Days,
            entry.FromTime,
            entry.ToTime,
            entry.UntilDate,
            entry.JoinedAtUtc,
            offer?.Slot,
            entry.OfferExpiresAtUtc);
    }
}

/// <summary>
/// Checks a window against the limits of a student before the staff book it. The staff may book past the limits, so the
/// answer is a notice, not a refusal.
/// </summary>
/// <param name="ContractId">The contract.</param>
/// <param name="InstructorId">The instructor of the window.</param>
/// <param name="StartUtc">The start of the window.</param>
/// <param name="EndUtc">The end of the window.</param>
[RequireRoles(UserRole.DrivingInstructor, UserRole.Manager, UserRole.Administrator)]
public sealed record GetBookingNoticeQuery(Guid ContractId, Guid InstructorId, DateTime StartUtc, DateTime EndUtc) : IQuery<BookingNotice>;

/// <summary>The limit a booking goes past.</summary>
/// <param name="Code">The code, or <see langword="null"/> if the booking is within the limits.</param>
/// <param name="Text">What the staff are told, in their language.</param>
public sealed record BookingNotice(string? Code, string? Text);

/// <summary>Handles <see cref="GetBookingNoticeQuery"/>.</summary>
internal sealed class GetBookingNoticeQueryHandler(
    DrivingContractAccess contractAccess,
    StudentBookings studentBookings,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    IErrorLocalizer errorLocalizer) : IQueryHandler<GetBookingNoticeQuery, BookingNotice>
{
    /// <inheritdoc />
    public async Task<Result<BookingNotice>> Handle(GetBookingNoticeQuery query, CancellationToken cancellationToken)
    {
        var accessResult = await contractAccess.LoadAsync(query.ContractId, cancellationToken);
        if (accessResult.IsFailure)
            return Result.Failure<BookingNotice>(accessResult.Error);

        var timeResult = TimeInterval.Create(query.StartUtc, query.EndUtc);
        if (timeResult.IsFailure)
            return Result.Failure<BookingNotice>(timeResult.Error);

        var contract = accessResult.Value.Contract;
        var state = await studentBookings.LoadAsync(contract, cancellationToken);
        var localStart = await localTimes.ToLocalAsync(timeResult.Value.StartUtc, contract.BranchId, cancellationToken);
        var check = DrivingBookingPolicy.Check(
            (await settingsProvider.GetAsync(cancellationToken)).PracticeRules,
            state,
            query.InstructorId,
            DateOnly.FromDateTime(localStart),
            decimal.Round((decimal)timeResult.Value.Duration.TotalHours, 2, MidpointRounding.AwayFromZero));
        if (check.IsSuccess)
            return new BookingNotice(null, null);

        var error = errorLocalizer.Localize(check.Error, CultureInfo.CurrentUICulture);

        return new BookingNotice(error.Code, error.Message);
    }
}

/// <summary>Gets the people and the vehicles the office schedule shows as columns.</summary>
[RequireRoles(UserRole.Manager, UserRole.Administrator)]
public sealed record GetScheduleColumnsQuery : IQuery<ScheduleColumns>;

/// <summary>Handles <see cref="GetScheduleColumnsQuery"/>.</summary>
internal sealed class GetScheduleColumnsQueryHandler(IDrivingPracticeReader reader, ICurrentUser currentUser)
    : IQueryHandler<GetScheduleColumnsQuery, ScheduleColumns>
{
    /// <inheritdoc />
    public async Task<Result<ScheduleColumns>> Handle(GetScheduleColumnsQuery query, CancellationToken cancellationToken) =>
        await reader.GetScheduleColumnsAsync(DataScope.For(currentUser), cancellationToken);
}
