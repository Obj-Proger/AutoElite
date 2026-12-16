namespace AutoElite.Application.Lists;

/// <summary>A list of the school, as the overview of the lists shows it.</summary>
/// <param name="List">The list.</param>
/// <param name="ItemCount">The items offered for new records.</param>
/// <param name="HiddenCount">The hidden items.</param>
/// <param name="CustomCount">The items the school added.</param>
public sealed record SchoolListSummary(SchoolList List, int ItemCount, int HiddenCount, int CustomCount);

/// <summary>An item of a list, as the administrator edits it.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The name in the reader's language.</param>
/// <param name="DefaultName">The translated name of a built-in item, which a renamed one returns to; otherwise <see langword="null"/>.</param>
/// <param name="IsBuiltIn">Whether every school starts with the item.</param>
/// <param name="IsSystem">Whether the system needs the item, so that it cannot be hidden or deleted.</param>
/// <param name="IsHidden">Whether the item is no longer offered for new records.</param>
/// <param name="UsageCount">The records that refer to the item; an item in use can be hidden but not deleted.</param>
public sealed record ListItemDetails(
    Guid Id, string Name, string? DefaultName, bool IsBuiltIn, bool IsSystem, bool IsHidden, int UsageCount);

/// <summary>An item of a list as forms and filters offer it.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Name">The name in the reader's language.</param>
/// <param name="IsHidden">Whether the item is no longer offered for new records; filters still show it.</param>
public sealed record ListItemOption(Guid Id, string Name, bool IsHidden);
