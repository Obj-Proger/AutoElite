namespace AutoElite.Application.AccessLog;

/// <summary>Turns the days of a filter, in the time zone of the school, into the period the log is read for.</summary>
internal sealed class AccessLogFilters(LocalTimes localTimes)
{
    /// <summary>Creates the filter.</summary>
    /// <param name="from">The first day, if any.</param>
    /// <param name="to">The last day, included, if any.</param>
    /// <param name="userId">Only the actions of this member of staff.</param>
    /// <param name="kind">Only actions of this kind.</param>
    /// <param name="subjectUserId">Only access to the data of this user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    public async Task<AccessLogFilter> CreateAsync(
        DateOnly? from,
        DateOnly? to,
        Guid? userId,
        PersonalDataAccessKind? kind,
        Guid? subjectUserId,
        CancellationToken cancellationToken)
    {
        var timeZone = await localTimes.GetTimeZoneAsync(null, cancellationToken);

        return new AccessLogFilter(
            from is { } first ? StartOf(first, timeZone) : null,
            to is { } last ? StartOf(last.AddDays(1), timeZone) : null,
            userId,
            kind,
            subjectUserId);
    }

    private static DateTime StartOf(DateOnly day, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), timeZone);
}
