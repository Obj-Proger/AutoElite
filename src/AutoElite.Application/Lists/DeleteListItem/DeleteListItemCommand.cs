namespace AutoElite.Application.Lists.DeleteListItem;

/// <summary>Deletes an item that no record uses; an item in use can only be hidden.</summary>
/// <param name="List">The list of the item.</param>
/// <param name="ItemId">The item.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record DeleteListItemCommand(SchoolList List, Guid ItemId) : ICommand;
