namespace AutoElite.Application.Lists.GetListOptions;

/// <summary>
/// Reads the items of a list for forms and filters: every signed-in user may, because the forms of several roles offer
/// them. Hidden items are included and marked, so that filters still find the records that use them.
/// </summary>
/// <param name="List">The list.</param>
public sealed record GetListOptionsQuery(SchoolList List) : IQuery<IReadOnlyList<ListItemOption>>;
