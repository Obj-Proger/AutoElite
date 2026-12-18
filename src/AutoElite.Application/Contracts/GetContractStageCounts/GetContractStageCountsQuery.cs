using AutoElite.Application.Contracts.GetContracts;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Contracts.GetContractStageCounts;

/// <summary>
/// Counts the contracts of the list at each stage of the way to the licence, and those whose student's medical
/// certificate ends soon, with the same conditions as the list but the stage.
/// </summary>
/// <param name="Search">Text to find in the contract number or the student's name or email.</param>
/// <param name="Status">Only contracts in this status.</param>
/// <param name="CourseId">Only contracts for this course.</param>
/// <param name="BranchId">Only contracts of this branch.</param>
/// <param name="HasDebt">Only contracts with, or only without, an amount still owed.</param>
/// <param name="CuratorId">Only contracts this manager curates.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record GetContractStageCountsQuery(
    string? Search = null,
    ContractStatus? Status = null,
    Guid? CourseId = null,
    Guid? BranchId = null,
    bool? HasDebt = null,
    Guid? CuratorId = null) : IQuery<ContractStageCounts>;

/// <summary>Counts within the caller's scope; a branch outside the scope counts nothing.</summary>
internal sealed class GetContractStageCountsQueryHandler(
    IContractQueries contractQueries,
    ICurrentUser currentUser,
    SchoolSettingsProvider settingsProvider,
    LocalTimes localTimes,
    TimeProvider timeProvider) : IQueryHandler<GetContractStageCountsQuery, ContractStageCounts>
{
    /// <inheritdoc />
    public async Task<Result<ContractStageCounts>> Handle(GetContractStageCountsQuery query, CancellationToken cancellationToken)
    {
        var scope = DataScope.For(currentUser);
        if (query.BranchId is { } branchId && !scope.Includes(branchId))
            return new ContractStageCounts(0, new Dictionary<StudentStage, int>(), 0);

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var filter = new ContractListFilter(search, query.Status, query.CourseId, query.BranchId, null, query.HasDebt, query.CuratorId);
        var endsBy = await GetContractsQueryHandler.MedicalCertificateEndsByAsync(settingsProvider, localTimes, timeProvider, cancellationToken);

        return await contractQueries.GetStageCountsAsync(filter, scope, endsBy, cancellationToken);
    }
}
