namespace AutoElite.Application.Settings.GetPublicSchool;

/// <summary>
/// Reads what the public website shows about the school, without signing in: the profile from the settings, the active
/// branches and the active courses shown on the site, with the version of the privacy policy the request form refers to.
/// </summary>
[AllowAnonymousRequest]
public sealed record GetPublicSchoolQuery : IQuery<PublicSchoolDetails>;
