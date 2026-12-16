namespace AutoElite.Application.Analytics;

/// <summary>What a report covers, resolved from the query and the caller.</summary>
/// <param name="BranchIds">The branches to report on; empty for the whole school.</param>
/// <param name="Period">The period in UTC: from the start of the first day to the end of the last day, local time.</param>
/// <param name="TimeZone">
/// The time zone of the branch for a report on one branch, otherwise of the school; months and days are counted in it.
/// </param>
public sealed record ReportScope(IReadOnlyCollection<Guid> BranchIds, TimeInterval Period, TimeZoneInfo TimeZone);
