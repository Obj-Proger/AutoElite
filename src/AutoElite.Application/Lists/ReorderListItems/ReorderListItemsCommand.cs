namespace AutoElite.Application.Lists.ReorderListItems;

/// <summary>Puts the items of a list in a new order.</summary>
/// <param name="List">The list.</param>
/// <param name="ItemIds">Every item of the list, hidden ones included, each once, in the new order.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record ReorderListItemsCommand(SchoolList List, IReadOnlyList<Guid> ItemIds) : ICommand;
