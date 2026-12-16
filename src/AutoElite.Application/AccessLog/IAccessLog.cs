namespace AutoElite.Application.AccessLog;

/// <summary>
/// Records access to personal data. The record keeps the member of staff, the time, the address and the device of the
/// request, and the person whose data it was, found from the record opened; access to one's own data is not recorded.
/// </summary>
/// <remarks>The implementation saves each record at once, apart from the changes of the request.</remarks>
public interface IAccessLog
{
    /// <summary>Records an access by the current user.</summary>
    /// <param name="action">What was done.</param>
    /// <param name="recordId">The record opened, as the action names it, if any.</param>
    /// <param name="details">The details of the request, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task RecordAsync(PersonalDataAction action, Guid? recordId, string? details, CancellationToken cancellationToken = default);
}
