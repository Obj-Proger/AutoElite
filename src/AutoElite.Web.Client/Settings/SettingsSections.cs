namespace AutoElite.Web.Settings;

/// <summary>A section of the settings of the school, as the menu of the settings lists it.</summary>
public enum SettingsSection
{
    /// <summary>The name, description and contacts of the school, and its time zone.</summary>
    Profile,

    /// <summary>The public website and the privacy policy that its forms ask consent to.</summary>
    Site,

    /// <summary>The currency and the ways the school takes money.</summary>
    Money,

    /// <summary>The rules of the driving lessons: cancellations, reminders and ratings.</summary>
    Practice,

    /// <summary>The lists the staff choose from, such as the sources of leads.</summary>
    Lists,

    /// <summary>What each role may do beyond its main work.</summary>
    Permissions
}

/// <summary>The addresses of the sections of the settings.</summary>
public static class SettingsSections
{
    /// <summary>Gives the section an address names.</summary>
    /// <param name="slug">The last part of the address, such as <c>practice</c>.</param>
    /// <returns>The section, or the profile of the school when the address names none or one that is not known.</returns>
    public static SettingsSection Parse(string? slug) =>
        Enum.TryParse<SettingsSection>(slug, ignoreCase: true, out var section) && Enum.IsDefined(section)
            ? section
            : SettingsSection.Profile;

    /// <summary>Gives the address of a section.</summary>
    /// <param name="section">The section.</param>
    /// <returns>The address relative to the base of the site, such as <c>settings/practice</c>.</returns>
    public static string Href(SettingsSection section) =>
        section == SettingsSection.Profile ? "settings" : $"settings/{section.ToString().ToLowerInvariant()}";
}
