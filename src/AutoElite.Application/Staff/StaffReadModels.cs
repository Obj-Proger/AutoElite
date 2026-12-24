using AutoElite.Application.Common.Validation;
using AutoElite.Application.StaffTasks;
using FluentValidation;

namespace AutoElite.Application.Staff;

/// <summary>A paper of a member of the staff.</summary>
/// <param name="Id">The identifier of the paper.</param>
/// <param name="KindId">The kind, an item of the school's list.</param>
/// <param name="KindName">The name of the kind in the reader's language.</param>
/// <param name="Number">The number, if given.</param>
/// <param name="ValidFrom">The first day, if given.</param>
/// <param name="ValidUntil">The last day, or <see langword="null"/> if the paper has no term.</param>
/// <param name="Note">A note, if given.</param>
/// <param name="State">How close the end of the term is.</param>
/// <param name="IsCurrent">Whether it is the latest of its kind; the earlier ones are history.</param>
/// <param name="FileCount">How many files are attached.</param>
public sealed record StaffPaperItem(
    Guid Id,
    Guid KindId,
    string KindName,
    string? Number,
    DateOnly? ValidFrom,
    DateOnly? ValidUntil,
    string? Note,
    DueState State,
    bool IsCurrent,
    int FileCount);

/// <summary>An absence of a member of the staff.</summary>
/// <param name="Id">The identifier of the absence.</param>
/// <param name="UserId">The staff member.</param>
/// <param name="UserName">The full name of the staff member.</param>
/// <param name="Kind">Why they are away; shown to administrators and the staff member only.</param>
/// <param name="From">The first day away.</param>
/// <param name="Until">The last day away.</param>
/// <param name="Comment">A comment, if given; shown to administrators and the staff member only.</param>
/// <param name="StandInId">Who takes over meanwhile, if anyone was named.</param>
/// <param name="StandInName">The full name of the stand-in, if any.</param>
/// <param name="Status">What has been decided.</param>
/// <param name="DecisionNote">Why it was declined, if a reason was given.</param>
/// <param name="MayChange">Whether the reader may change it or call it off.</param>
public sealed record AbsenceItem(
    Guid Id,
    Guid UserId,
    string UserName,
    AbsenceKind? Kind,
    DateOnly From,
    DateOnly Until,
    string? Comment,
    Guid? StandInId,
    string? StandInName,
    AbsenceStatus Status,
    string? DecisionNote,
    bool MayChange);

/// <summary>A member of the staff in the list with what needs attention.</summary>
/// <param name="Id">The identifier of the user.</param>
/// <param name="Name">The full name.</param>
/// <param name="PhotoDocumentId">The profile photo, if any.</param>
/// <param name="Phone">The phone number, if any.</param>
/// <param name="Email">The email address.</param>
/// <param name="BranchId">The branch, if any.</param>
/// <param name="BranchName">The name of the branch, if any.</param>
/// <param name="IsActive">Whether they still work.</param>
/// <param name="Roles">The staff roles they hold.</param>
/// <param name="Absence">The absence of today, or the next one in force or waiting for a decision, if any.</param>
/// <param name="IsAway">Whether they are away today.</param>
/// <param name="Papers">The current papers, the most urgent first; empty for a reader who may not see them.</param>
/// <param name="LacksPapers">Whether the school keeps the papers of their role, but none is recorded.</param>
/// <param name="OpenTasks">How many tasks they have not done.</param>
/// <param name="LessonsToMove">How many of their booked driving lessons need another instructor or time.</param>
public sealed record StaffItem(
    Guid Id,
    string Name,
    Guid? PhotoDocumentId,
    string? Phone,
    string Email,
    Guid? BranchId,
    string? BranchName,
    bool IsActive,
    IReadOnlyList<UserRole> Roles,
    AbsenceItem? Absence,
    bool IsAway,
    IReadOnlyList<StaffPaperItem> Papers,
    bool LacksPapers,
    int OpenTasks,
    int LessonsToMove);

/// <summary>Everything the page of a member of the staff shows.</summary>
/// <param name="Person">The staff member with their current papers.</param>
/// <param name="PastPapers">The papers a later one has replaced, the latest first.</param>
/// <param name="Absences">The absences, the latest first.</param>
/// <param name="MayManage">Whether the reader manages the staff.</param>
public sealed record StaffCard(
    StaffItem Person, IReadOnlyList<StaffPaperItem> PastPapers, IReadOnlyList<AbsenceItem> Absences, bool MayManage);

/// <summary>The conditions of the list of the staff.</summary>
/// <param name="Search">A part of the name, the phone or the email.</param>
/// <param name="Role">Only holders of this role.</param>
/// <param name="BranchId">Only staff of this branch.</param>
/// <param name="IsActive">Only those who still work, or only those who do not.</param>
public sealed record StaffFilter(string? Search, UserRole? Role, Guid? BranchId, bool? IsActive);

/// <summary>The conditions of a list of absences.</summary>
/// <param name="From">Only absences that end on this day or later.</param>
/// <param name="Until">Only absences that start on this day or earlier.</param>
/// <param name="UserId">Only absences of this staff member.</param>
/// <param name="OnlyRequested">Whether only those that wait for a decision are listed.</param>
public sealed record AbsenceFilter(DateOnly? From, DateOnly? Until, Guid? UserId, bool OnlyRequested);

/// <summary>An absence with the names of the people.</summary>
/// <param name="Absence">The absence.</param>
/// <param name="UserName">The full name of the staff member.</param>
/// <param name="StandInName">The full name of the stand-in, if any.</param>
public sealed record AbsenceRow(StaffAbsence Absence, string UserName, string? StandInName);

/// <summary>A paper with the number of its files.</summary>
/// <param name="Paper">The paper.</param>
/// <param name="FileCount">How many files are attached.</param>
public sealed record StaffPaperRow(StaffPaper Paper, int FileCount);

/// <summary>What the database keeps about a member of the staff.</summary>
/// <param name="Person">The contacts, the branch and the roles.</param>
/// <param name="Papers">The papers.</param>
/// <param name="Absences">The absences, called off and declined ones included.</param>
/// <param name="OpenTasks">How many tasks they have not done.</param>
/// <param name="BookedStartsUtc">When their coming booked driving lessons start.</param>
public sealed record StaffRow(
    Users.UserListItem Person,
    IReadOnlyList<StaffPaperRow> Papers,
    IReadOnlyList<AbsenceRow> Absences,
    int OpenTasks,
    IReadOnlyList<DateTime> BookedStartsUtc);

/// <summary>Reads the staff for queries.</summary>
public interface IStaffQueries
{
    /// <summary>Reads the staff that matches the filter and is inside the scope, sorted by name.</summary>
    /// <param name="filter">The conditions.</param>
    /// <param name="scope">The branches the caller may see; staff without a branch is in every scope.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StaffRow>> GetListAsync(
        StaffFilter filter, DataScope scope, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Reads a member of the staff.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The staff member, or <see langword="null"/> if there is none.</returns>
    Task<StaffRow?> GetAsync(Guid userId, DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>Reads absences, the earliest first.</summary>
    /// <param name="filter">The conditions.</param>
    /// <param name="scope">The branches the caller may see.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<AbsenceRow>> GetAbsencesAsync(
        AbsenceFilter filter, DataScope scope, CancellationToken cancellationToken = default);

    /// <summary>Counts the tasks of a user that are not done and are due before a time.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="dueBeforeUtc">The time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<int> CountOpenTasksAsync(Guid userId, DateTime dueBeforeUtc, CancellationToken cancellationToken = default);

    /// <summary>Reads the cars, the students and the ratings of a driving instructor.</summary>
    /// <param name="userId">The instructor.</param>
    /// <param name="recentSinceUtc">From when the ratings count as recent.</param>
    /// <param name="reviewCount">How many of the latest ratings with words to read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<InstructorWork> GetInstructorWorkAsync(
        Guid userId, DateTime recentSinceUtc, int reviewCount, CancellationToken cancellationToken = default);
}

/// <summary>
/// Reads the staff with what needs attention: who is away and whose papers end. Managers see the staff of their branches
/// without the papers and the reasons of the absences.
/// </summary>
/// <param name="Search">A part of the name, the phone or the email.</param>
/// <param name="Role">Only holders of this role.</param>
/// <param name="BranchId">Only staff of this branch.</param>
/// <param name="IsActive">Only those who still work, or only those who do not.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record GetStaffQuery(string? Search = null, UserRole? Role = null, Guid? BranchId = null, bool? IsActive = null)
    : IQuery<IReadOnlyList<StaffItem>>;

/// <summary>Handles <see cref="GetStaffQuery"/>.</summary>
internal sealed class GetStaffQueryHandler(
    IStaffQueries staffQueries, StaffViews views, ICurrentUser currentUser, TimeProvider timeProvider)
    : IQueryHandler<GetStaffQuery, IReadOnlyList<StaffItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<StaffItem>>> Handle(GetStaffQuery query, CancellationToken cancellationToken)
    {
        var scope = DataScope.For(currentUser);
        if (query.BranchId is { } branchId && !scope.Includes(branchId))
            return Result.Success<IReadOnlyList<StaffItem>>([]);

        var rows = await staffQueries.GetListAsync(
            new StaffFilter(query.Search, query.Role, query.BranchId, query.IsActive), scope,
            timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        var items = new List<StaffItem>(rows.Count);
        foreach (var row in rows)
            items.Add(await views.ToItemAsync(row, cancellationToken));

        return items;
    }
}

/// <summary>Checks the filters.</summary>
internal sealed class GetStaffQueryValidator : AbstractValidator<GetStaffQuery>
{
    public GetStaffQueryValidator() =>
        RuleFor(query => query.Role)
            .Must(role => role is null || StaffTaskRoles.Staff.Contains(role.Value))
            .WithError(ApplicationErrors.Staff.NotStaff);
}

/// <summary>Reads everything the page of a member of the staff shows: for administrators, and for the staff about themselves.</summary>
/// <param name="UserId">The staff member; empty for the caller.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor, UserRole.DrivingInstructor)]
public sealed record GetStaffCardQuery(Guid? UserId = null) : IQuery<StaffCard>;

/// <summary>Handles <see cref="GetStaffCardQuery"/>.</summary>
internal sealed class GetStaffCardQueryHandler(
    IStaffQueries staffQueries, StaffViews views, StaffAccess access, ICurrentUser currentUser, TimeProvider timeProvider)
    : IQueryHandler<GetStaffCardQuery, StaffCard>
{
    /// <inheritdoc />
    public async Task<Result<StaffCard>> Handle(GetStaffCardQuery query, CancellationToken cancellationToken)
    {
        var userId = query.UserId ?? currentUser.GetRequiredUserId();
        var row = await staffQueries.GetAsync(userId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        var maySee = access.MaySeeDetails(userId)
            || (currentUser.IsInRole(UserRole.Manager) && DataScope.For(currentUser).Includes(row?.Person.BranchId));

        return row is null || !maySee
            ? Result.Failure<StaffCard>(ApplicationErrors.NotFound<User>())
            : new StaffCard(
                await views.ToItemAsync(row, cancellationToken),
                await views.PastPapersAsync(row, cancellationToken),
                [.. row.Absences.OrderByDescending(absence => absence.Absence.From).Select(views.ToItem)],
                access.MayManage);
    }
}
