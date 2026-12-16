namespace AutoElite.Web.Authentication;

/// <summary>
/// The claims of the signed-in user that the site adds to the standard ones, from the profile that the API gives, for
/// the frame of the site.
/// </summary>
public static class WebClaims
{
    /// <summary>The document of the photo of the user, when they have one.</summary>
    public const string PhotoDocumentId = "autoelite:photo";

    /// <summary>The name of the branch of the user, when they belong to one.</summary>
    public const string BranchName = "autoelite:branch";

    /// <summary>
    /// An action beyond the main work of the user's roles that the school allows them, one claim for each, named as
    /// <see cref="AutoElite.Client.Api.Models.Permission"/> names it.
    /// </summary>
    public const string Permission = "autoelite:permission";
}
