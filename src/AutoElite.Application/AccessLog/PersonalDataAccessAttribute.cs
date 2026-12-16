namespace AutoElite.Application.AccessLog;

/// <summary>
/// Marks a request that reads, exports or changes personal data: once it succeeds for a person, the access log records
/// who did it, when, from which address and device, and whose data it was.
/// </summary>
/// <param name="action">What the request does with the data.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PersonalDataAccessAttribute(PersonalDataAction action) : Attribute
{
    /// <summary>Gets what the request does with the data.</summary>
    public PersonalDataAction Action { get; } = action;

    /// <summary>
    /// Gets or sets the name of the <see cref="Guid"/> property of the request that identifies the record opened, such as
    /// the student or the document; the log finds whose data it holds. Leave it out for a request without one.
    /// </summary>
    public string? RecordProperty { get; init; }
}

/// <summary>A request that adds what the access log cannot read from its record alone, such as the report exported.</summary>
public interface IPersonalDataAccessDetails
{
    /// <summary>Gets the details, a short code the clients turn into text, such as <c>ContractSummary.Excel</c>.</summary>
    string AccessDetails { get; }
}
