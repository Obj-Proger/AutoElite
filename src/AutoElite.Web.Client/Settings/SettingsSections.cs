namespace AutoElite.Web.Settings;

/// <summary>A section of the settings of the school, as the menu of the settings lists it.</summary>
public enum SettingsSection
{
    /// <summary>The name, description and contacts of the school, and its time zone.</summary>
    Profile,

    /// <summary>The public website and the privacy policy that its forms ask consent to.</summary>
    Site,

    /// <summary>How new leads reach the managers, the limit of leads in progress and the reminder of a contact.</summary>
    Leads,

    /// <summary>The currency and the ways the school takes money.</summary>
    Money,

    /// <summary>The theory: the academic hour, the days off, how a missed topic is made up and when the materials open.</summary>
    Theory,

    /// <summary>The rules of the driving lessons: cancellations, reminders and ratings.</summary>
    Practice,

    /// <summary>The admission to the internal exam, its retakes, the medical certificate and the exam in the traffic police.</summary>
    Exams,

    /// <summary>The cars and the staff: the reminders of their papers, the service, the absences, the hours and the pay.</summary>
    Fleet,

    /// <summary>The lists the staff choose from, such as the sources of leads.</summary>
    Lists,

    /// <summary>What each role may do beyond its main work.</summary>
    Permissions,

    /// <summary>Sign-in with a code, the protection from password guessing, the sessions and the access log.</summary>
    SignIn,

    /// <summary>The agreement on the simple electronic signature and its editions.</summary>
    Signature
}

/// <summary>The addresses of the sections of the settings.</summary>
public static class SettingsSections
{
    /// <summary>Gives the section an address names.</summary>
    /// <param name="slug">The last part of the address, such as <c>practice</c>.</param>
    /// <returns>The section, or the profile of the school when the address names none or one that is not known.</returns>
    public static SettingsSection Parse(string? slug) =>
        Enum.TryParse<SettingsSection>(slug?.Replace("-", string.Empty, StringComparison.Ordinal), ignoreCase: true, out var section)
        && Enum.IsDefined(section)
            ? section
            : SettingsSection.Profile;

    /// <summary>Gives the address of a section.</summary>
    /// <param name="section">The section.</param>
    /// <returns>The address relative to the base of the site, such as <c>settings/practice</c>.</returns>
    public static string Href(SettingsSection section) =>
        section switch
        {
            SettingsSection.Profile => "settings",
            SettingsSection.SignIn => "settings/sign-in",
            _ => $"settings/{section.ToString().ToLowerInvariant()}"
        };
}
