namespace AutoElite.Application.Users.Authentication;

/// <summary>When sign-in to an account closes after wrong passwords or codes, and for how long.</summary>
/// <param name="MaxFailedSignIns">The wrong passwords or codes in a row that close sign-in.</param>
/// <param name="Duration">How long sign-in stays closed.</param>
public sealed record LockoutRules(int MaxFailedSignIns, TimeSpan Duration)
{
    /// <summary>Reads the rules the school set.</summary>
    /// <param name="settings">The settings of the school.</param>
    public static LockoutRules From(SchoolSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return new LockoutRules(settings.MaxFailedSignIns, settings.LockoutDuration);
    }
}
