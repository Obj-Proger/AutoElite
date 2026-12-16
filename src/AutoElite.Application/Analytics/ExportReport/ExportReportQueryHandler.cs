using System.Globalization;
using AutoElite.Application.Common.Localization;
using AutoElite.Application.Users;

namespace AutoElite.Application.Analytics.ExportReport;

/// <summary>
/// Reads the report, lays it out in the caller's language with the period, the branch and the time it was made, and
/// renders it. Besides the permission to export, the caller needs the permission to see the report itself.
/// </summary>
internal sealed class ExportReportQueryHandler(
    ReportScopes reportScopes,
    IAnalyticsQueries analyticsQueries,
    IReportRenderer reportRenderer,
    IRepository<Branch> branchRepository,
    IUserRepository userRepository,
    ICurrentUser currentUser,
    IPermissions permissions,
    TimeProvider timeProvider) : IQueryHandler<ExportReportQuery, ReportFile>
{
    private static readonly UserRole[] _reportRoles = [UserRole.Administrator, UserRole.Manager];

    /// <inheritdoc />
    public async Task<Result<ReportFile>> Handle(ExportReportQuery query, CancellationToken cancellationToken)
    {
        var viewPermission = query.Kind == ReportKind.Revenue ? Permission.ViewRevenue : Permission.ViewAnalytics;
        if (!await permissions.AllowsAsync(viewPermission, _reportRoles, cancellationToken))
            return Result.Failure<ReportFile>(ApplicationErrors.Auth.PermissionNotGranted);

        var scopeResult = await reportScopes.ResolveAsync(query, cancellationToken);
        if (scopeResult.IsFailure)
            return Result.Failure<ReportFile>(scopeResult.Error);

        var scope = scopeResult.Value;
        var caller = await userRepository.GetByIdAsync(currentUser.GetRequiredUserId(), cancellationToken);
        var culture = (caller?.PreferredLanguage ?? SupportedLanguages.Default).ToCulture();
        var details = await DetailsAsync(query, scope, culture, cancellationToken);

        var document = query.Kind switch
        {
            ReportKind.LeadStatistics =>
                ReportDocuments.Leads(await analyticsQueries.GetLeadStatisticsAsync(scope, culture, cancellationToken), details, culture),
            ReportKind.Revenue =>
                ReportDocuments.Revenue(await analyticsQueries.GetRevenueAsync(scope, cancellationToken), details, culture),
            ReportKind.ContractSummary => ReportDocuments.Contracts(
                await analyticsQueries.GetContractSummaryAsync(scope, query.CourseId, cancellationToken), details, culture),
            ReportKind.InstructorWorkload => ReportDocuments.Instructors(
                await analyticsQueries.GetInstructorWorkloadAsync(scope, cancellationToken), details, culture),
            _ => ReportDocuments.Staff(await analyticsQueries.GetStaffActivityAsync(scope, cancellationToken), details, culture)
        };

        var content = await reportRenderer.RenderAsync(document, query.Format, cancellationToken);

        return new ReportFile(FileName(query), ContentType(query.Format), content);
    }

    private static string FileName(ExportReportQuery query)
    {
        var name = query.Kind switch
        {
            ReportKind.LeadStatistics => "leads",
            ReportKind.Revenue => "revenue",
            ReportKind.ContractSummary => "contracts",
            ReportKind.InstructorWorkload => "instructor-workload",
            _ => "staff-activity"
        };
        var extension = query.Format == ReportFormat.Pdf ? "pdf" : "xlsx";

        return string.Create(CultureInfo.InvariantCulture, $"{name}-{query.From:yyyy-MM-dd}-{query.To:yyyy-MM-dd}.{extension}");
    }

    private static string ContentType(ReportFormat format) =>
        format == ReportFormat.Pdf ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private async Task<IReadOnlyList<string>> DetailsAsync(
        ExportReportQuery query, ReportScope scope, CultureInfo culture, CancellationToken cancellationToken)
    {
        var branchNames = new List<string>();
        foreach (var branchId in scope.BranchIds)
        {
            if (await branchRepository.GetByIdAsync(branchId, cancellationToken) is { } branch)
                branchNames.Add(branch.Name);
        }

        var createdAt = TimeZoneInfo.ConvertTimeFromUtc(timeProvider.GetUtcNow().UtcDateTime, scope.TimeZone);

        return
        [
            ReportTexts.Format(ReportTexts.Period, culture, query.From, query.To),
            branchNames.Count switch
            {
                0 => ReportTexts.Format(ReportTexts.WholeSchool, culture),
                1 => ReportTexts.Format(ReportTexts.Branch, culture, branchNames[0]),
                _ => ReportTexts.Format(ReportTexts.Branches, culture, string.Join(", ", branchNames.Order(StringComparer.Create(culture, false))))
            },
            ReportTexts.Format(ReportTexts.CreatedAt, culture, createdAt)
        ];
    }
}
