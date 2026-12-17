namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// Where an advertisement brought the person from when they left a lead on the public website: the UTM tags of the
/// link they arrived by and the page of the website they first opened. A lead the school recorded itself has none.
/// </summary>
/// <remarks>
/// The tags are free text set by whoever placed the advertisement, so they are only trimmed and cut to length, never
/// rejected: a lead must not be lost because of an odd link.
/// </remarks>
public sealed class LeadAttribution : ValueObject
{
    /// <summary>The longest tag kept.</summary>
    public const int MaxTagLength = 100;

    /// <summary>The longest landing page kept.</summary>
    public const int MaxLandingPageLength = 500;

    /// <summary>Gets the value of utm_source, such as the advertising network, if given.</summary>
    public string? Source { get; }

    /// <summary>Gets the value of utm_medium, such as cpc, if given.</summary>
    public string? Medium { get; }

    /// <summary>Gets the value of utm_campaign, if given.</summary>
    public string? Campaign { get; }

    /// <summary>Gets the path of the page of the website the person first opened, if known.</summary>
    public string? LandingPage { get; }

    private LeadAttribution(string? source, string? medium, string? campaign, string? landingPage)
    {
        Source = source;
        Medium = medium;
        Campaign = campaign;
        LandingPage = landingPage;
    }

    /// <summary>Creates the attribution from what the website recorded.</summary>
    /// <param name="source">The value of utm_source, if any.</param>
    /// <param name="medium">The value of utm_medium, if any.</param>
    /// <param name="campaign">The value of utm_campaign, if any.</param>
    /// <param name="landingPage">The path of the first page opened, if known.</param>
    /// <returns>The attribution, or <see langword="null"/> when there is no tag at all.</returns>
    public static LeadAttribution? Create(string? source, string? medium, string? campaign, string? landingPage)
    {
        var attribution = new LeadAttribution(
            Clean(source, MaxTagLength), Clean(medium, MaxTagLength), Clean(campaign, MaxTagLength), Clean(landingPage, MaxLandingPageLength));

        return attribution.Source is null && attribution.Medium is null && attribution.Campaign is null ? null : attribution;
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Source;
        yield return Medium;
        yield return Campaign;
        yield return LandingPage;
    }

    private static string? Clean(string? value, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;

        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
