namespace AutoElite.Domain.Enums;

/// <summary>
/// A small list of values that each school keeps in its own words, such as where its leads come from. Every list
/// starts with the built-in items of <see cref="Entities.BuiltInListItems"/>, which the school can rename, hide and
/// reorder, and add its own items to.
/// </summary>
/// <remarks>The values are stored by name, so members may be reordered but must not be renamed.</remarks>
public enum SchoolList
{
    /// <summary>The channels through which leads arrive.</summary>
    LeadSources = 1,

    /// <summary>The reasons a lead is lost.</summary>
    LostReasons = 2,

    /// <summary>The driving skills the instructors grade.</summary>
    DrivingSkills = 3,

    /// <summary>The kinds of papers a vehicle has, such as its insurance.</summary>
    VehiclePapers = 4,

    /// <summary>The kinds of work done on vehicles, such as an oil change.</summary>
    VehicleWorks = 5,

    /// <summary>The kinds of papers a member of the staff has, such as a driving licence.</summary>
    StaffPapers = 6
}
