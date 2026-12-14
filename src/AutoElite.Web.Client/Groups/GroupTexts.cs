namespace AutoElite.Web.Groups;

/// <summary>How the pages of the study groups show how full a group is.</summary>
internal static class GroupTexts
{
    /// <summary>Gives the share of the places of a group that are taken, in percent, for a bar.</summary>
    /// <param name="members">The number of current students.</param>
    /// <param name="capacity">The number of places.</param>
    /// <returns>The share, from 0 to 100.</returns>
    public static int FillShare(int? members, int? capacity) =>
        capacity is > 0 and var places ? Math.Clamp((int)Math.Round(100.0 * (members ?? 0) / places), 0, 100) : 0;
}
