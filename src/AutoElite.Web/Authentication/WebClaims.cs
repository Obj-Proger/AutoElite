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
}
