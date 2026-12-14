using AutoElite.Client.Api.Models;

namespace AutoElite.Web.Site;

/// <summary>The fields of the request form as the visitor fills them in.</summary>
public sealed class RequestDraft
{
    /// <summary>Gets or sets the name of the visitor.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the phone number, if given.</summary>
    public string? Phone { get; set; }

    /// <summary>Gets or sets the email address, if given.</summary>
    public string? Email { get; set; }

    /// <summary>Gets or sets the licence category of interest, if chosen.</summary>
    public LicenseCategory? Category { get; set; }

    /// <summary>Gets or sets the branch chosen, if any.</summary>
    public Guid? BranchId { get; set; }

    /// <summary>Gets or sets the comment, if any.</summary>
    public string? Comment { get; set; }

    /// <summary>Gets or sets a value indicating whether the visitor agreed to the processing of their data.</summary>
    public bool HasConsented { get; set; }

    /// <summary>Gets or sets the version of the privacy policy that the form showed.</summary>
    public int? PolicyVersion { get; set; }
}
