using System.Text.RegularExpressions;

namespace AutoElite.Architecture.Tests;

/// <summary>
/// The icons of the website and of the mobile application: an icon of the same name has the same outline in both, so that
/// the two clients look like one product.
/// </summary>
public partial class IconsTests
{
    // The outlines of a catalog of icons by their names, the parts of a long outline joined.
    private static Dictionary<string, string> Outlines(params string[] path)
    {
        var source = File.ReadAllText(Repository.PathOf(path));

        return Entry().Matches(source).ToDictionary(
            match => match.Groups["name"].Value,
            match => string.Concat(Part().Matches(match.Groups["data"].Value).Select(part => part.Groups["text"].Value)));
    }

    // An icon of a catalog, such as ["bell"] = "M6 8a6 6 0 0 1 12 0" + "...",
    [GeneratedRegex(@"\[""(?<name>[a-z-]+)""\]\s*=\s*(?<data>(?:""[^""]*""\s*\+?\s*)+)")]
    private static partial Regex Entry();

    // A quoted part of an outline.
    [GeneratedRegex(@"""(?<text>[^""]*)""")]
    private static partial Regex Part();

    [Fact]
    public void WebIcons_HaveTheOutlinesOfTheMobileIconsOfTheSameNames()
    {
        var mobile = Outlines("src", "AutoElite.Mobile", "Controls", "AppIcons.cs");
        var web = Outlines("src", "AutoElite.Web.Client", "Common", "Icons.cs");

        mobile.Should().NotBeEmpty();
        web.Should().NotBeEmpty();
        foreach (var (name, outline) in web.Where(icon => mobile.ContainsKey(icon.Key)))
            outline.Should().Be(mobile[name], "the icon {0} looks the same in both clients", name);
    }
}
