using AutoElite.Application.AccessLog;

namespace AutoElite.Application.Tests.TestDoubles;

/// <summary>An in-memory access log: keeps what the pipeline records so the tests can look at it.</summary>
internal sealed class FakeAccessLog : IAccessLog
{
    /// <summary>The records in the order they were made.</summary>
    public List<(PersonalDataAction Action, Guid? RecordId, string? Details)> Records { get; } = [];

    /// <inheritdoc />
    public Task RecordAsync(PersonalDataAction action, Guid? recordId, string? details, CancellationToken cancellationToken)
    {
        Records.Add((action, recordId, details));
        return Task.CompletedTask;
    }
}
