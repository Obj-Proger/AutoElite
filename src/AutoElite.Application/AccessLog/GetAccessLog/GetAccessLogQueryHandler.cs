using AutoElite.Application.Common.Pagination;

namespace AutoElite.Application.AccessLog.GetAccessLog;

/// <summary>Reads the page of the log.</summary>
internal sealed class GetAccessLogQueryHandler(IAccessLogQueries accessLogQueries, AccessLogFilters filters)
    : IQueryHandler<GetAccessLogQuery, PagedList<AccessLogEntry>>
{
    /// <inheritdoc />
    public async Task<Result<PagedList<AccessLogEntry>>> Handle(GetAccessLogQuery query, CancellationToken cancellationToken) =>
        await accessLogQueries.GetPageAsync(
            await filters.CreateAsync(query.From, query.To, query.UserId, query.Kind, query.SubjectUserId, cancellationToken),
            PageRequest.From(query),
            cancellationToken);
}
