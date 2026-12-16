using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Layout;

/// <summary>A section of the site in its menu, which the roles that may use it see.</summary>
/// <param name="Href">The address of the section, relative to the site, such as <c>users</c>.</param>
/// <param name="Icon">The name of the icon of the section, one of <see cref="Common.Icons.Names"/>.</param>
/// <param name="Name">Gives the name of the section in the language of the user.</param>
/// <param name="Group">The group of the menu that holds the section.</param>
/// <param name="Roles">The roles that see the section; a user sees it with any of them.</param>
/// <param name="Counter">The number that the menu shows by the section, if any.</param>
/// <param name="Permissions">
/// The actions of which the user needs any to see the section, besides the role; <see langword="null"/> when the role is
/// enough.
/// </param>
public sealed record SiteSection(
    string Href,
    string Icon,
    Func<IStringLocalizer<WebTexts>, string> Name,
    SiteMenuGroup Group,
    IReadOnlyList<string> Roles,
    SiteCounter Counter = SiteCounter.None,
    IReadOnlyList<Permission>? Permissions = null);
