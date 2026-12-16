namespace AutoElite.Application.Lists.GetListItems;

/// <summary>Reads the items of a list for editing: hidden ones too, with their default names and how often they are used.</summary>
/// <param name="List">The list.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record GetListItemsQuery(SchoolList List) : IQuery<IReadOnlyList<ListItemDetails>>;
