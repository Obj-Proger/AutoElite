using AutoElite.Application.Settings;

namespace AutoElite.Application.Contracts.GetMyCurator;

/// <summary>Reads the caller's current curator and the phone of the school.</summary>
internal sealed class GetMyCuratorQueryHandler(
    IContractQueries contractQueries,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser) : IQueryHandler<GetMyCuratorQuery, MyCurator>
{
    /// <inheritdoc />
    public async Task<Result<MyCurator>> Handle(GetMyCuratorQuery query, CancellationToken cancellationToken)
    {
        var curator = await contractQueries.GetStudentCuratorAsync(currentUser.GetRequiredUserId(), cancellationToken);
        var settings = await settingsProvider.GetAsync(cancellationToken);

        return new MyCurator(curator, settings.Phone?.Value);
    }
}
