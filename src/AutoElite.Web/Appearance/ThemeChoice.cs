using Microsoft.JSInterop;

namespace AutoElite.Web.Appearance;

/// <summary>
/// Reads and changes the theme of the site that the user chose on this browser, which wwwroot/js/theme.js keeps and
/// puts on the page before its first paint.
/// </summary>
/// <param name="js">The JavaScript of the page.</param>
public sealed class ThemeChoice(IJSRuntime js)
{
    /// <summary>Reads the theme the user chose.</summary>
    /// <returns>The chosen theme, <see cref="SiteTheme.System"/> when the device decides.</returns>
    public async Task<SiteTheme> GetAsync() =>
        await js.InvokeAsync<string>("autoEliteTheme.get") switch
        {
            "dark" => SiteTheme.Dark,
            "light" => SiteTheme.Light,
            _ => SiteTheme.System
        };

    /// <summary>Changes the theme of the site at once, on every page of this browser opened after it.</summary>
    /// <param name="theme">The theme to show.</param>
    /// <returns>A task that completes when the theme has changed.</returns>
    public Task SetAsync(SiteTheme theme) =>
        js.InvokeVoidAsync("autoEliteTheme.set", theme switch
        {
            SiteTheme.Dark => "dark",
            SiteTheme.Light => "light",
            _ => "system"
        }).AsTask();
}
