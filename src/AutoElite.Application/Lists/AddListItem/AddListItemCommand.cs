namespace AutoElite.Application.Lists.AddListItem;

/// <summary>Adds an item in the school's own words at the end of a list.</summary>
/// <param name="List">The list.</param>
/// <param name="Name">The name; unique within the list.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record AddListItemCommand(SchoolList List, string? Name) : ICommand<Guid>;
