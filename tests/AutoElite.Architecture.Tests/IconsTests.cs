using System.Globalization;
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

    // The arcs of an outline that share one letter: a1 1 0 0 1 0-.7 or, for two, a1 1 0 0 1 2 2 5 5 0 0 0 3 1.
    [GeneratedRegex(@"a(?<numbers>[-\d\s.,]+)")]
    private static partial Regex Arcs();

    [GeneratedRegex(@"-?(?:\d+\.?\d*|\.\d+)")]
    private static partial Regex Number();

    // How far each arc of an outline goes: the last two of its seven numbers.
    private static IEnumerable<double> ArcLengths(string outline) =>
        from arcs in Arcs().Matches(outline)
        from arc in Number().Matches(arcs.Groups["numbers"].Value)
            .Select(number => double.Parse(number.Value, CultureInfo.InvariantCulture))
            .Chunk(7)
        select double.Hypot(arc[5], arc[6]);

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

    [Fact]
    public void MobileIcons_HaveNoArcsTooShortForTheFramework()
    {
        var mobile = Outlines("src", "AutoElite.Mobile", "Controls", "AppIcons.cs");

        // The parser of MAUI turns an arc shorter than about 0.8 of a unit into points that are not numbers, and the page
        // with the icon hangs.
        ArcLengths("M2 12a1 1 0 0 1 0-.7 5 5 0 0 1 3 4").Should().Equal([0.7, 5]);
        foreach (var (name, outline) in mobile)
            ArcLengths(outline).Should().OnlyContain(length => length >= 0.8, "the arcs of the icon {0} can be drawn", name);
    }
}
