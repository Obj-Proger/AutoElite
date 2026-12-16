using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.AccessLog.GetAccessLog;

/// <summary>Reads a page of the access log to personal data, the latest first; for administrators.</summary>
/// <param name="From">The first day, if any.</param>
/// <param name="To">The last day, included, if any.</param>
/// <param name="UserId">Only the actions of this member of staff.</param>
/// <param name="Kind">Only views, exports or changes.</param>
/// <param name="SubjectUserId">Only access to the data of this user, as the «Who opened the data» link of a student.</param>
/// <param name="Page">The page number, starting from 1.</param>
/// <param name="PageSize">The number of records per page.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record GetAccessLogQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    Guid? UserId = null,
    PersonalDataAccessKind? Kind = null,
    Guid? SubjectUserId = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize) : IQuery<PagedList<AccessLogEntry>>, IPagedQuery;
