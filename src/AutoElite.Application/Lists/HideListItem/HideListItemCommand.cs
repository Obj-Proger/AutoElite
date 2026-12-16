namespace AutoElite.Application.Lists.HideListItem;

/// <summary>Stops offering an item for new records; the records that use it keep it.</summary>
/// <param name="List">The list of the item.</param>
/// <param name="ItemId">The item.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record HideListItemCommand(SchoolList List, Guid ItemId) : ICommand;
