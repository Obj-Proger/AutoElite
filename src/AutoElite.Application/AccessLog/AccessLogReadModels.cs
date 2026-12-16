using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.AccessLog;

/// <summary>A record of the access log.</summary>
/// <param name="Id">The identifier of the record.</param>
/// <param name="AtUtc">When the access happened, in UTC.</param>
/// <param name="UserId">The member of staff.</param>
/// <param name="UserName">The short name of the member of staff, such as «Петрова А. В.».</param>
/// <param name="UserRoles">The roles the member of staff holds now.</param>
/// <param name="Action">What was done.</param>
/// <param name="Details">The details, such as the report and the format, if any.</param>
/// <param name="SubjectUserId">The user whose data it was, if a user.</param>
/// <param name="SubjectLeadId">The lead whose data it was, if a lead.</param>
/// <param name="SubjectName">The full name of the person whose data it was, if known.</param>
/// <param name="Address">The IP address of the request, if known.</param>
/// <param name="DeviceName">The device of the request, such as «Chrome · Windows», if known.</param>
public sealed record AccessLogEntry(
    Guid Id,
    DateTime AtUtc,
    Guid UserId,
    string UserName,
    IReadOnlyList<UserRole> UserRoles,
    PersonalDataAction Action,
    string? Details,
    Guid? SubjectUserId,
    Guid? SubjectLeadId,
    string? SubjectName,
    string? Address,
    string? DeviceName);

/// <summary>What the access log is filtered by.</summary>
/// <param name="FromUtc">The start of the period, in UTC, if any.</param>
/// <param name="ToUtc">The end of the period, excluded, in UTC, if any.</param>
/// <param name="UserId">Only the actions of this member of staff.</param>
/// <param name="Kind">Only actions of this kind.</param>
/// <param name="SubjectUserId">Only access to the data of this user, such as a student.</param>
public sealed record AccessLogFilter(
    DateTime? FromUtc, DateTime? ToUtc, Guid? UserId, PersonalDataAccessKind? Kind, Guid? SubjectUserId);

/// <summary>Reads the access log.</summary>
public interface IAccessLogQueries
{
    /// <summary>Reads a page of the log, the latest first.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="page">The page.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<PagedList<AccessLogEntry>> GetPageAsync(AccessLogFilter filter, PageRequest page, CancellationToken cancellationToken = default);

    /// <summary>Reads the whole log for an export, the latest first, up to a limit.</summary>
    /// <param name="filter">The filter.</param>
    /// <param name="limit">The most records read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<AccessLogEntry>> GetAllAsync(AccessLogFilter filter, int limit, CancellationToken cancellationToken = default);
}
