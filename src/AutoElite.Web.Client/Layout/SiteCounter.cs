namespace AutoElite.Web.Layout;

/// <summary>A number that the menu shows by a section, which tells the user that something there waits for them.</summary>
public enum SiteCounter
{
    /// <summary>No number.</summary>
    None,

    /// <summary>The new leads that nobody has taken on yet.</summary>
    NewLeads,

    /// <summary>The open tasks of the user.</summary>
    Tasks,

    /// <summary>The cars that need attention.</summary>
    Fleet
}
