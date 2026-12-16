namespace AutoElite.Application.Lists.GetSchoolLists;

/// <summary>Reads an overview of the school's lists: how many items each offers, hides and adds.</summary>
[RequireRoles(UserRole.Administrator)]
public sealed record GetSchoolListsQuery : IQuery<IReadOnlyList<SchoolListSummary>>;
