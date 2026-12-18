using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Contracts.GetContracts;

/// <summary>Reads the page within the caller's scope; a branch outside the scope gives an empty page.</summary>
internal sealed class GetContractsQueryHandler(
    IContractQueries contractQueries,
    ICurrentUser currentUser,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    TimeProvider timeProvider) : IQueryHandler<GetContractsQuery, PagedList<ContractListItem>>
{
    /// <inheritdoc />
    public async Task<Result<PagedList<ContractListItem>>> Handle(GetContractsQuery query, CancellationToken cancellationToken)
    {
        var page = PageRequest.From(query);
        var scope = DataScope.For(currentUser);

        if (query.BranchId is { } branchId && !scope.Includes(branchId))
            return PagedList<ContractListItem>.Empty(page);

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        DateOnly? endsBy = query.MedicalCertificateEnding
            ? await MedicalCertificateEndsByAsync(settingsProvider, localTimes, timeProvider, cancellationToken)
            : null;
        var filter = new ContractListFilter(
            search, query.Status, query.CourseId, query.BranchId, query.StudentId, query.HasDebt, query.CuratorId, query.Stage, endsBy);

        return await contractQueries.GetListAsync(filter, scope, page, cancellationToken);
    }

    /// <summary>The last day of a medical certificate that counts as ending: the reminder days of the school from today.</summary>
    internal static async Task<DateOnly> MedicalCertificateEndsByAsync(
        SchoolSettingsProvider settingsProvider, LocalTimes localTimes, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var today = await localTimes.TodayAsync(timeProvider.GetUtcNow().UtcDateTime, null, cancellationToken);

        return today.AddDays(Math.Max(settings.MedicalCertificateReminderDays, SchoolSettings.DefaultMedicalCertificateReminderDays));
    }
}
