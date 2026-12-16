using AutoElite.Application.Analytics;

namespace AutoElite.Application.AccessLog.ExportAccessLog;

/// <summary>
/// Exports the access log with the same filter as the page shows, as an Excel workbook or a PDF document, for an audit
/// or a request of the person whose data it is; the export is itself recorded in the log.
/// </summary>
/// <param name="Format">The file format.</param>
/// <param name="From">The first day, if any.</param>
/// <param name="To">The last day, included, if any.</param>
/// <param name="UserId">Only the actions of this member of staff.</param>
/// <param name="Kind">Only views, exports or changes.</param>
/// <param name="SubjectUserId">Only access to the data of this user.</param>
[RequireRoles(UserRole.Administrator)]
[PersonalDataAccess(PersonalDataAction.ExportAccessLog, RecordProperty = nameof(SubjectUserId))]
public sealed record ExportAccessLogQuery(
    ReportFormat Format,
    DateOnly? From = null,
    DateOnly? To = null,
    Guid? UserId = null,
    PersonalDataAccessKind? Kind = null,
    Guid? SubjectUserId = null) : IQuery<ReportFile>, IPersonalDataAccessDetails
{
    /// <summary>The most records an export holds; a longer log is exported in parts by period.</summary>
    public const int MaxRecords = 50_000;

    /// <inheritdoc />
    string IPersonalDataAccessDetails.AccessDetails => Format.ToString();
}
