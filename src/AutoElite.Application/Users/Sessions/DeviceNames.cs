namespace AutoElite.Application.Users.Sessions;

/// <summary>
/// Names the device of a session for the list of sessions, so that a user tells their own devices apart: the name the
/// application gives, or the browser and the system read from the User-Agent header, such as «Chrome · Windows».
/// </summary>
/// <remarks>
/// Only the common browsers and systems are told apart; anything else is named by what is known of it, or not at all.
/// The name is shown, never trusted: the header is whatever the client sends.
/// </remarks>
public static class DeviceNames
{
    /// <summary>The longest name of a device.</summary>
    public const int MaxLength = 100;

    private const string Separator = " · ";

    // The order matters: Edge, Opera and Yandex Browser also say Chrome, and Chrome also says Safari.
    private static readonly (string Token, string Name)[] _browsers =
    [
        ("Edg/", "Edge"),
        ("OPR/", "Opera"),
        ("YaBrowser/", "Yandex Browser"),
        ("Firefox/", "Firefox"),
        ("Chrome/", "Chrome"),
        ("CriOS/", "Chrome"),
        ("Safari/", "Safari")
    ];

    // The order matters: Android also says Linux, and iPhone and iPad also say Mac OS X.
    private static readonly (string Token, string Name)[] _systems =
    [
        ("Android", "Android"),
        ("iPhone", "iPhone"),
        ("iPad", "iPad"),
        ("Windows", "Windows"),
        ("Mac OS X", "macOS"),
        ("CrOS", "ChromeOS"),
        ("Linux", "Linux")
    ];

    /// <summary>Names the device of a new session.</summary>
    /// <param name="givenName">The name the application gives, such as the model of the phone; preferred when given.</param>
    /// <param name="userAgent">The User-Agent header of the request, if any.</param>
    /// <returns>The name, at most <see cref="MaxLength"/> characters, or <see langword="null"/> if nothing is known.</returns>
    public static string? Describe(string? givenName, string? userAgent)
    {
        if (!string.IsNullOrWhiteSpace(givenName))
        {
            var trimmed = givenName.Trim();

            return trimmed.Length <= MaxLength ? trimmed : trimmed[..MaxLength];
        }

        if (string.IsNullOrWhiteSpace(userAgent))
            return null;

        var browser = Find(_browsers, userAgent);
        var system = Find(_systems, userAgent);

        return (browser, system) switch
        {
            (null, null) => null,
            (null, _) => system,
            (_, null) => browser,
            _ => browser + Separator + system
        };
    }

    private static string? Find((string Token, string Name)[] candidates, string userAgent) =>
        candidates.FirstOrDefault(candidate => userAgent.Contains(candidate.Token, StringComparison.Ordinal)).Name;
}
