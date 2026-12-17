using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;

namespace AutoElite.Web.Site;

/// <summary>
/// Remembers which advertisement brought a visitor to the website, so that a request sent later, from another page,
/// still tells its source: the utm_source, utm_medium and utm_campaign tags of the link and the page it led to. The
/// tags are kept in a cookie of the site for <see cref="Lifetime"/>; a later link with tags takes the place of the
/// earlier one, as the last advertisement is the one that brought the visitor back.
/// </summary>
internal static class AdAttribution
{
    /// <summary>The name of the cookie that keeps the tags.</summary>
    public const string CookieName = "ae_ad";

    /// <summary>How long the website remembers an advertisement.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    // The longest value kept of a tag and of the page; the server cuts them shorter still.
    private const int MaxTagLength = 100;
    private const int MaxPageLength = 500;

    private const string SourceKey = "utm_source";
    private const string MediumKey = "utm_medium";
    private const string CampaignKey = "utm_campaign";
    private const string PageKey = "page";

    /// <summary>
    /// Keeps the tags of a page opened from an advertisement; requests for files and for pages without tags pass by.
    /// </summary>
    /// <param name="context">The request of the visitor.</param>
    /// <param name="next">The rest of the pipeline.</param>
    public static Task RememberAsync(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if (HttpMethods.IsGet(request.Method) && request.Query.Count > 0)
        {
            var source = Tag(request.Query, SourceKey);
            var medium = Tag(request.Query, MediumKey);
            var campaign = Tag(request.Query, CampaignKey);
            if (source is not null || medium is not null || campaign is not null)
            {
                var page = Cut(request.PathBase.Add(request.Path).Value is { Length: > 0 } path ? path : "/", MaxPageLength);
                KeyValuePair<string, string?>[] tags =
                [
                    new(SourceKey, source),
                    new(MediumKey, medium),
                    new(CampaignKey, campaign),
                    new(PageKey, page)
                ];
                var value = QueryString.Create(tags.Where(tag => tag.Value is not null)).Value!.TrimStart('?');

                context.Response.Cookies.Append(CookieName, value, new CookieOptions
                {
                    HttpOnly = true,
                    IsEssential = true,
                    MaxAge = Lifetime,
                    Path = "/",
                    SameSite = SameSiteMode.Lax,
                    Secure = request.IsHttps
                });
            }
        }

        return next(context);
    }

    /// <summary>Reads the advertisement the visitor came by, if the website remembers one.</summary>
    /// <param name="context">The request of the visitor, if the page is rendered for one.</param>
    /// <returns>The tags and the page, or <see langword="null"/>.</returns>
    public static AdVisit? Read(HttpContext? context)
    {
        if (context?.Request.Cookies[CookieName] is not { Length: > 0 } value)
            return null;

        var tags = QueryHelpers.ParseQuery(value);
        var visit = new AdVisit(Tag(tags, SourceKey), Tag(tags, MediumKey), Tag(tags, CampaignKey), Tag(tags, PageKey, MaxPageLength));
        return visit.Source is null && visit.Medium is null && visit.Campaign is null ? null : visit;
    }

    private static string? Tag(IEnumerable<KeyValuePair<string, StringValues>> values, string key, int maxLength = MaxTagLength)
    {
        foreach (var (name, text) in values)
        {
            if (string.Equals(name, key, StringComparison.OrdinalIgnoreCase) && text.ToString().Trim() is { Length: > 0 } tag)
                return Cut(tag, maxLength);
        }

        return null;
    }

    private static string Cut(string text, int maxLength) => text.Length <= maxLength ? text : text[..maxLength];
}

/// <summary>The advertisement a visitor came by.</summary>
/// <param name="Source">The utm_source tag, if any.</param>
/// <param name="Medium">The utm_medium tag, if any.</param>
/// <param name="Campaign">The utm_campaign tag, if any.</param>
/// <param name="LandingPage">The path of the page the advertisement led to.</param>
internal sealed record AdVisit(string? Source, string? Medium, string? Campaign, string? LandingPage);
