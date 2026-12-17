namespace AutoElite.Application.Contracts.GetMyCurator;

/// <summary>
/// Reads «Your manager» for the signed-in student: the curator to write to and call, and the phone of the school to
/// call when the curator has none.
/// </summary>
[RequireRoles(UserRole.Student)]
public sealed record GetMyCuratorQuery : IQuery<MyCurator>;

/// <summary>The manager of a student.</summary>
/// <param name="Curator">The curator, or <see langword="null"/> while the student has none.</param>
/// <param name="SchoolPhone">The phone of the school, if the school gave one.</param>
public sealed record MyCurator(ContractCurator? Curator, string? SchoolPhone);
