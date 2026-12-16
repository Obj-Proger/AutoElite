using AutoElite.API.Common;
using AutoElite.Application.AccessLog;
using AutoElite.Application.AccessLog.ExportAccessLog;
using AutoElite.Application.AccessLog.GetAccessLog;
using AutoElite.Application.Analytics;
using AutoElite.Application.Common.Pagination;
using Microsoft.AspNetCore.Mvc;

namespace AutoElite.API.Controllers;

/// <summary>
/// The access log to personal data, for administrators: who opened, exported or changed the data of students and leads,
/// when, from which address and device. Days are in the time zone of the school.
/// </summary>
/// <param name="dispatcher">The dispatcher of commands and queries.</param>
[Route(ApiRoutes.Prefix + "/access-log")]
public sealed class AccessLogController(IDispatcher dispatcher) : ApiControllerBase
{
    /// <summary>Reads the log, the latest first, a page at a time.</summary>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day, included.</param>
    /// <param name="userId">Only the actions of this member of staff.</param>
    /// <param name="kind">Only views, exports or changes.</param>
    /// <param name="subjectUserId">Only access to the data of this user, such as a student.</param>
    /// <param name="page">The page, from 1.</param>
    /// <param name="pageSize">The number of records on a page.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The page of the log.</returns>
    [HttpGet]
    [ProducesResponseType<PagedList<AccessLogEntry>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAccessLog(
        DateOnly? from,
        DateOnly? to,
        Guid? userId,
        PersonalDataAccessKind? kind,
        Guid? subjectUserId,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Respond(await dispatcher.Send(
            new GetAccessLogQuery(from, to, userId, kind, subjectUserId, page, pageSize), cancellationToken));

    /// <summary>Exports the log with the same filter as a PDF document or an Excel workbook; the export is logged too.</summary>
    /// <param name="format">The file format.</param>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day, included.</param>
    /// <param name="userId">Only the actions of this member of staff.</param>
    /// <param name="kind">Only views, exports or changes.</param>
    /// <param name="subjectUserId">Only access to the data of this user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the request.</param>
    /// <returns>The file of the log.</returns>
    [HttpGet("export")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/pdf",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> ExportAccessLog(
        ReportFormat format,
        DateOnly? from,
        DateOnly? to,
        Guid? userId,
        PersonalDataAccessKind? kind,
        Guid? subjectUserId,
        CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new ExportAccessLogQuery(format, from, to, userId, kind, subjectUserId), cancellationToken);
        if (result.IsFailure)
            return Failure(result.Error);

        Response.Headers.XContentTypeOptions = "nosniff";

        return File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }
}
