namespace AutoElite.Architecture.Tests;

/// <summary>
/// The pages of the website need signing in, except the public ones, so that a new page is not open to everyone by
/// mistake; what a page shows is still decided by the API. The pages that the host renders on the server stay there,
/// out of the pages that run in the browser.
/// </summary>
public class WebPagesTests
{
    // The pages that anybody may open: the site of the school, signing in and the pages of the links that the API emails.
    private static readonly string[] _publicPages =
    [
        "HomePage.razor",
        "Start.razor",
        "PrivacyPage.razor",
        "NotFound.razor",
        "SignIn.razor",
        "ForgotPassword.razor",
        "AcceptInvitation.razor",
        "ResetPassword.razor",
        "ConfirmEmailChange.razor"
    ];

    private static List<(string Name, string Source)> PagesOf(string project) =>
        Directory.EnumerateFiles(Repository.PathOf("src", project), "*.razor", SearchOption.AllDirectories)
            .Select(path => (Name: Path.GetFileName(path), Source: File.ReadAllText(path)))
            .Where(page => page.Source.Contains("@page \"", StringComparison.Ordinal))
            .ToList();

    [Fact]
    public void EveryPageButThePublicOnes_NeedsSigningIn()
    {
        var pages = PagesOf("AutoElite.Web.Client").Concat(PagesOf("AutoElite.Web")).ToList();

        pages.Select(page => page.Name).Should().Contain(_publicPages);
        pages.Where(page => !_publicPages.Contains(page.Name))
            .Where(page => !page.Source.Contains("@attribute [Authorize", StringComparison.Ordinal))
            .Select(page => page.Name)
            .Should().BeEmpty("a page that is not public needs @attribute [Authorize]");
    }

    [Fact]
    public void PagesOfTheHost_AreRenderedOnTheServer()
    {
        var pages = PagesOf("AutoElite.Web");

        pages.Should().NotBeEmpty();
        pages.Where(page => !page.Source.Contains("@attribute [ExcludeFromInteractiveRouting]", StringComparison.Ordinal))
            .Select(page => page.Name)
            .Should().BeEmpty("a page of the host is rendered on the server and cannot run in the browser");
    }
}
