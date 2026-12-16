namespace AutoElite.Application.Lists.ShowListItem;

/// <summary>Offers a hidden item for new records again.</summary>
/// <param name="List">The list of the item.</param>
/// <param name="ItemId">The item.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record ShowListItemCommand(SchoolList List, Guid ItemId) : ICommand;
