namespace AutoElite.Application.Lists.RenameListItem;

/// <summary>Renames an item; a built-in item given no name returns to its translated name.</summary>
/// <param name="List">The list of the item.</param>
/// <param name="ItemId">The item.</param>
/// <param name="Name">The new name; unique within the list.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record RenameListItemCommand(SchoolList List, Guid ItemId, string? Name) : ICommand;
