using System.Globalization;
using AutoElite.Application.Analytics;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Users;

namespace AutoElite.Application.AccessLog.ExportAccessLog;

/// <summary>Lays the log out as a report table in the caller's language and the school's time, and renders it.</summary>
internal sealed class ExportAccessLogQueryHandler(
    IAccessLogQueries accessLogQueries,
    AccessLogFilters filters,
    LocalTimes localTimes,
    IReportRenderer reportRenderer,
    IUserRepository userRepository,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : IQueryHandler<ExportAccessLogQuery, ReportFile>
{
    /// <inheritdoc />
    public async Task<Result<ReportFile>> Handle(ExportAccessLogQuery query, CancellationToken cancellationToken)
    {
        var filter = await filters.CreateAsync(query.From, query.To, query.UserId, query.Kind, query.SubjectUserId, cancellationToken);
        var entries = await accessLogQueries.GetAllAsync(filter, ExportAccessLogQuery.MaxRecords, cancellationToken);
        var caller = await userRepository.GetByIdAsync(currentUser.GetRequiredUserId(), cancellationToken);
        var culture = (caller?.PreferredLanguage ?? SupportedLanguages.Default).ToCulture();
        var timeZone = await localTimes.GetTimeZoneAsync(null, cancellationToken);

        var columns = new ReportColumn[]
        {
            new(ReportTexts.Format(ReportTexts.ColumnTime, culture), ReportValueKind.Text),
            new(ReportTexts.Format(ReportTexts.ColumnStaffMember, culture), ReportValueKind.Text),
            new(ReportTexts.Format(ReportTexts.ColumnAction, culture), ReportValueKind.Text),
            new(ReportTexts.Format(ReportTexts.ColumnSubject, culture), ReportValueKind.Text),
            new(ReportTexts.Format(ReportTexts.ColumnAddress, culture), ReportValueKind.Text),
            new(ReportTexts.Format(ReportTexts.ColumnDevice, culture), ReportValueKind.Text)
        };
        var rows = entries
            .Select(entry => (IReadOnlyList<object?>)
            [
                TimeZoneInfo.ConvertTimeFromUtc(entry.AtUtc, timeZone).ToString("g", culture),
                entry.UserName,
                ReportTexts.Name(entry.Action, culture),
                entry.SubjectName,
                entry.Address,
                entry.DeviceName
            ])
            .ToList();

        var createdAt = TimeZoneInfo.ConvertTimeFromUtc(timeProvider.GetUtcNow().UtcDateTime, timeZone);
        var details = new List<string>();
        if (query.From is { } from && query.To is { } to)
            details.Add(ReportTexts.Format(ReportTexts.Period, culture, from, to));

        details.Add(ReportTexts.Format(ReportTexts.CreatedAt, culture, createdAt));

        var document = new ReportDocument(
            ReportTexts.Format(ReportTexts.AccessLogTitle, culture), details, [new ReportTable(null, columns, rows)], culture);
        var content = await reportRenderer.RenderAsync(document, query.Format, cancellationToken);
        var extension = query.Format == ReportFormat.Pdf ? "pdf" : "xlsx";
        var contentType = query.Format == ReportFormat.Pdf
            ? "application/pdf"
            : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        return new ReportFile(
            string.Create(CultureInfo.InvariantCulture, $"access-log-{createdAt:yyyy-MM-dd}.{extension}"), contentType, content);
    }
}
