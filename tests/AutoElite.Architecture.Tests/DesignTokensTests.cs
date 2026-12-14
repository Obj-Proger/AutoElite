using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace AutoElite.Architecture.Tests;

/// <summary>
/// The clients copy the colors of the design system from design/tokens.json, and the website its fonts from
/// design/fonts; the copies must match. The light theme has a color for every color of the dark one.
/// </summary>
public partial class DesignTokensTests
{
    private static readonly XNamespace _xaml = "http://schemas.microsoft.com/winfx/2009/xaml";

    // The colors of a group of the tokens, the dark theme by default, by their names in PascalCase, as the clients name them.
    private static Dictionary<string, string> TokenColors(string group = "color")
    {
        using var tokens = JsonDocument.Parse(File.ReadAllText(Repository.PathOf("design", "tokens.json")));

        return tokens.RootElement.GetProperty(group).EnumerateObject()
            .Where(token => !token.Name.StartsWith('$'))
            .ToDictionary(
                token => char.ToUpperInvariant(token.Name[0]) + token.Name[1..],
                token => token.Value.GetProperty("$value").GetString()!.ToUpperInvariant());
    }

    // The colors of a resource dictionary of the mobile application, by their keys.
    private static Dictionary<string, string> MobileColors(string file)
    {
        var path = Repository.PathOf("src", "AutoElite.Mobile", "Resources", "Styles", file);

        return XDocument.Load(path).Root!.Elements()
            .Where(element => element.Name.LocalName == "Color")
            .ToDictionary(element => element.Attribute(_xaml + "Key")!.Value, element => element.Value.Trim().ToUpperInvariant());
    }

    [Fact]
    public void MobileColors_AreTheColorsOfTheTokens()
    {
        var tokens = TokenColors();

        tokens.Should().NotBeEmpty();
        MobileColors("Colors.xaml").Should().BeEquivalentTo(tokens);
    }

    [Fact]
    public void MobileLightColors_AreTheLightColorsOfTheTokens() =>
        MobileColors("ColorsLight.xaml").Should().BeEquivalentTo(TokenColors("colorLight"));

    [Fact]
    public void LightTheme_HasAColorForEveryColorOfTheDarkOne() =>
        TokenColors("colorLight").Keys.Should().BeEquivalentTo(TokenColors().Keys);

    [Fact]
    public void WebColors_AreTheColorsOfTheTokens() => WebColors(DarkRule()).Should().BeEquivalentTo(TokenColors());

    [Fact]
    public void WebLightColors_AreTheLightColorsOfTheTokens() =>
        WebColors(LightRule()).Should().BeEquivalentTo(TokenColors("colorLight"));

    // The colors of a rule of the tokens of the website, the dark theme on :root or the light one, by their names in
    // PascalCase, as the tokens name them.
    private static Dictionary<string, string> WebColors(Regex rule)
    {
        var css = File.ReadAllText(Repository.PathOf("src", "AutoElite.Web.Client", "wwwroot", "css", "tokens.css"));
        var body = rule.Match(css);

        body.Success.Should().BeTrue("tokens.css has the rule {0}", rule);

        return CssColor().Matches(body.Groups["body"].Value).ToDictionary(
            match => string.Concat(match.Groups["name"].Value.Split('-').Select(part => char.ToUpperInvariant(part[0]) + part[1..])),
            match => match.Groups["value"].Value.ToUpperInvariant());
    }

    [Fact]
    public void WebFonts_AreTheFontsOfTheDesign()
    {
        var design = Repository.PathOf("design", "fonts");
        var web = Repository.PathOf("src", "AutoElite.Web.Client", "wwwroot", "fonts");
        var designFiles = Directory.GetFiles(design).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToList();

        Directory.GetFiles(web).Select(Path.GetFileName).Order(StringComparer.Ordinal).Should().Equal(designFiles);
        foreach (var file in designFiles)
        {
            File.ReadAllBytes(Path.Combine(web, file!)).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(design, file!)))
                .Should().BeTrue("the website serves {0} as design/fonts has it", file);
        }
    }

    // The rule of the dark theme, on :root alone.
    [GeneratedRegex(@"^:root\s*\{(?<body>[^}]*)\}", RegexOptions.Multiline)]
    private static partial Regex DarkRule();

    // The rule of the light theme, which js/theme.js turns on.
    [GeneratedRegex(@"^:root\[data-theme=""light""\]\s*\{(?<body>[^}]*)\}", RegexOptions.Multiline)]
    private static partial Regex LightRule();

    // A color of the tokens as a custom property, such as --color-surface-raised: #23252A.
    [GeneratedRegex(@"--color-(?<name>[a-z-]+):\s*(?<value>#[0-9A-Fa-f]{6})")]
    private static partial Regex CssColor();
}
