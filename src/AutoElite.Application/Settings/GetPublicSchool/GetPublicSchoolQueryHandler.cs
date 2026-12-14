using AutoElite.Application.Branches;
using AutoElite.Application.Courses;
using AutoElite.Application.PrivacyPolicies;

namespace AutoElite.Application.Settings.GetPublicSchool;

/// <summary>Puts together the profile, the branches, the courses and the current policy version.</summary>
internal sealed class GetPublicSchoolQueryHandler(
    SchoolSettingsProvider settingsProvider,
    IBranchQueries branchQueries,
    ICourseQueries courseQueries,
    IPrivacyPolicyRepository policyRepository) : IQueryHandler<GetPublicSchoolQuery, PublicSchoolDetails>
{
    /// <inheritdoc />
    public async Task<Result<PublicSchoolDetails>> Handle(GetPublicSchoolQuery query, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var branches = await branchQueries.GetListAsync(true, cancellationToken);
        var courses = await courseQueries.GetShownOnSiteAsync(cancellationToken);
        var policy = await policyRepository.GetCurrentAsync(cancellationToken);

        return new PublicSchoolDetails(
            settings.Name,
            settings.Description,
            settings.Phone?.Value,
            settings.Email?.Value,
            [.. branches.Select(branch => new PublicBranchItem(branch.Id, branch.Name, branch.City, branch.Street, branch.Phone))],
            courses,
            policy?.Version);
    }
}
