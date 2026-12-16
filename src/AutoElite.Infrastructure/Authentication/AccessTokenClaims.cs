namespace AutoElite.Infrastructure.Authentication;

/// <summary>The claims an access token carries; the host reads the current user from them.</summary>
public static class AccessTokenClaims
{
    /// <summary>The identifier of the user (the registered <c>sub</c> claim).</summary>
    public const string UserId = "sub";

    /// <summary>The branch of the user, absent for users not tied to a branch.</summary>
    public const string BranchId = "branch";

    /// <summary>A role of the user, once per role.</summary>
    public const string Role = "role";

    /// <summary>Another branch of the work zone of the user besides their own, once per branch.</summary>
    public const string ZoneBranchId = "zone_branch";

    /// <summary>Present, with the value <see cref="Yes"/>, when the user works in every branch.</summary>
    public const string AllBranches = "all_branches";

    /// <summary>The session the token belongs to (the registered <c>sid</c> claim).</summary>
    public const string SessionId = "sid";

    /// <summary>
    /// Present, with the value <see cref="Yes"/>, when the token only lets the user connect an authenticator app, which the
    /// school requires of them.
    /// </summary>
    public const string TwoFactorSetup = "two_factor_setup";

    /// <summary>The value of a claim that only says yes.</summary>
    public const string Yes = "true";
}
