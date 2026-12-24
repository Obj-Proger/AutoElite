using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Entities;

/// <summary>
/// The items every school list starts with. Their identifiers are fixed, so that the database migration, the code
/// and the demo data refer to the same rows; their names come from the translations of <see cref="BuiltInListItem.Code"/>
/// until the school renames them.
/// </summary>
public static class BuiltInListItems
{
    /// <summary>The website form; a lead from the public website always comes from it, so it cannot be hidden.</summary>
    public static readonly BuiltInListItem Website = new(
        new Guid("0193c0de-0001-7000-8000-000000000001"), SchoolList.LeadSources, "Website", 1, IsSystem: true);

    /// <summary>A phone call to the school.</summary>
    public static readonly BuiltInListItem PhoneCall = new(
        new Guid("0193c0de-0001-7000-8000-000000000002"), SchoolList.LeadSources, "PhoneCall", 2);

    /// <summary>A visit to the office.</summary>
    public static readonly BuiltInListItem WalkIn = new(
        new Guid("0193c0de-0001-7000-8000-000000000003"), SchoolList.LeadSources, "WalkIn", 3);

    /// <summary>A recommendation from someone the person knows.</summary>
    public static readonly BuiltInListItem Referral = new(
        new Guid("0193c0de-0001-7000-8000-000000000004"), SchoolList.LeadSources, "Referral", 4);

    /// <summary>Social networks.</summary>
    public static readonly BuiltInListItem SocialMedia = new(
        new Guid("0193c0de-0001-7000-8000-000000000005"), SchoolList.LeadSources, "SocialMedia", 5);

    /// <summary>Advertising.</summary>
    public static readonly BuiltInListItem Advertising = new(
        new Guid("0193c0de-0001-7000-8000-000000000006"), SchoolList.LeadSources, "Advertising", 6);

    /// <summary>Any other channel.</summary>
    public static readonly BuiltInListItem OtherSource = new(
        new Guid("0193c0de-0001-7000-8000-000000000007"), SchoolList.LeadSources, "Other", 7);

    /// <summary>The price was too high for the person.</summary>
    public static readonly BuiltInListItem TooExpensive = new(
        new Guid("0193c0de-0002-7000-8000-000000000001"), SchoolList.LostReasons, "TooExpensive", 1);

    /// <summary>The person chose another school.</summary>
    public static readonly BuiltInListItem OtherSchool = new(
        new Guid("0193c0de-0002-7000-8000-000000000002"), SchoolList.LostReasons, "OtherSchool", 2);

    /// <summary>The person stopped answering.</summary>
    public static readonly BuiltInListItem NoAnswer = new(
        new Guid("0193c0de-0002-7000-8000-000000000003"), SchoolList.LostReasons, "NoAnswer", 3);

    /// <summary>The person changed their mind about training.</summary>
    public static readonly BuiltInListItem ChangedMind = new(
        new Guid("0193c0de-0002-7000-8000-000000000004"), SchoolList.LostReasons, "ChangedMind", 4);

    /// <summary>The times of the lessons or groups did not suit the person.</summary>
    public static readonly BuiltInListItem ScheduleMismatch = new(
        new Guid("0193c0de-0002-7000-8000-000000000006"), SchoolList.LostReasons, "ScheduleMismatch", 5);

    /// <summary>Any other reason; the leads lost before the list existed have it, with their old reason as the comment.</summary>
    public static readonly BuiltInListItem OtherReason = new(
        new Guid("0193c0de-0002-7000-8000-000000000005"), SchoolList.LostReasons, "Other", 6);

    /// <summary>Starting, stopping, speed and distance.</summary>
    public static readonly BuiltInListItem VehicleControl = new(
        new Guid("0193c0de-0003-7000-8000-000000000001"), SchoolList.DrivingSkills, "VehicleControl", 1);

    /// <summary>Shifting gears.</summary>
    public static readonly BuiltInListItem GearShifting = new(
        new Guid("0193c0de-0003-7000-8000-000000000002"), SchoolList.DrivingSkills, "GearShifting", 2);

    /// <summary>Manoeuvres on a training ground and in traffic.</summary>
    public static readonly BuiltInListItem Manoeuvring = new(
        new Guid("0193c0de-0003-7000-8000-000000000003"), SchoolList.DrivingSkills, "Manoeuvring", 3);

    /// <summary>Following the traffic rules.</summary>
    public static readonly BuiltInListItem TrafficRules = new(
        new Guid("0193c0de-0003-7000-8000-000000000004"), SchoolList.DrivingSkills, "TrafficRules", 4);

    /// <summary>Mirrors and watching the road.</summary>
    public static readonly BuiltInListItem Observation = new(
        new Guid("0193c0de-0003-7000-8000-000000000005"), SchoolList.DrivingSkills, "Observation", 5);

    /// <summary>Driving in the city.</summary>
    public static readonly BuiltInListItem CityDriving = new(
        new Guid("0193c0de-0003-7000-8000-000000000006"), SchoolList.DrivingSkills, "CityDriving", 6);

    /// <summary>Gets every built-in item, list by list in their initial order.</summary>
    public static IReadOnlyList<BuiltInListItem> All { get; } =
    [
        Website, PhoneCall, WalkIn, Referral, SocialMedia, Advertising, OtherSource,
        TooExpensive, OtherSchool, NoAnswer, ChangedMind, ScheduleMismatch, OtherReason,
        VehicleControl, GearShifting, Manoeuvring, TrafficRules, Observation, CityDriving
    ];
}

/// <summary>A built-in item of a school list.</summary>
/// <param name="Id">The fixed identifier.</param>
/// <param name="List">The list the item belongs to.</param>
/// <param name="Code">The code its translated name is found by; unique within the list.</param>
/// <param name="SortOrder">The initial position in the list, from 1.</param>
/// <param name="IsSystem">Whether the item is needed by the system and therefore cannot be hidden or deleted.</param>
public sealed record BuiltInListItem(Guid Id, SchoolList List, string Code, int SortOrder, bool IsSystem = false);
