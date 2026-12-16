using AutoElite.Application.AccessLog;

namespace AutoElite.Infrastructure.AccessLog;

/// <summary>
/// A record of the access log to personal data: who did what, when, from which address and device, and whose data it was.
/// Records are only added, and removed once the school's retention period passes.
/// </summary>
internal sealed class AccessLogRecord
{
    /// <summary>The longest IP address kept, an IPv6 address in its full text form.</summary>
    public const int MaxAddressLength = 45;

    /// <summary>The longest details kept.</summary>
    public const int MaxDetailsLength = 100;

    /// <summary>The longest name of a device kept.</summary>
    public const int MaxDeviceNameLength = 100;

    /// <summary>Gets the identifier of the record.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets when the access happened, in UTC.</summary>
    public DateTime AtUtc { get; private set; }

    /// <summary>Gets the member of staff.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets what was done.</summary>
    public PersonalDataAction Action { get; private set; }

    /// <summary>Gets the record opened, as the action names it, if any.</summary>
    public Guid? RecordId { get; private set; }

    /// <summary>Gets the user whose data it was, if a user.</summary>
    public Guid? SubjectUserId { get; private set; }

    /// <summary>Gets the lead whose data it was, if a lead.</summary>
    public Guid? SubjectLeadId { get; private set; }

    /// <summary>Gets the details of the request, if any.</summary>
    public string? Details { get; private set; }

    /// <summary>Gets the IP address of the request, if known.</summary>
    public string? Address { get; private set; }

    /// <summary>Gets the device of the request, if known.</summary>
    public string? DeviceName { get; private set; }

    /// <summary>Creates a record.</summary>
    /// <param name="atUtc">When the access happened, in UTC.</param>
    /// <param name="userId">The member of staff.</param>
    /// <param name="action">What was done.</param>
    /// <param name="recordId">The record opened, if any.</param>
    /// <param name="subject">Whose data it was.</param>
    /// <param name="details">The details of the request, if any; cut to the longest kept.</param>
    /// <param name="address">The IP address, if known; cut to the longest kept.</param>
    /// <param name="deviceName">The device, if known; cut to the longest kept.</param>
    public static AccessLogRecord Create(
        DateTime atUtc,
        Guid userId,
        PersonalDataAction action,
        Guid? recordId,
        AccessLogSubject subject,
        string? details,
        string? address,
        string? deviceName)
    {
        return new AccessLogRecord
        {
            Id = Guid.CreateVersion7(),
            AtUtc = atUtc,
            UserId = userId,
            Action = action,
            RecordId = recordId,
            SubjectUserId = subject.UserId,
            SubjectLeadId = subject.LeadId,
            Details = Cut(details, MaxDetailsLength),
            Address = Cut(address, MaxAddressLength),
            DeviceName = Cut(deviceName, MaxDeviceNameLength)
        };
    }

    private static string? Cut(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length > maxLength ? value[..maxLength] : value;
}

/// <summary>The person whose data a record of the log is about: a user, a lead or nobody, as for a report.</summary>
/// <param name="UserId">The user, if a user.</param>
/// <param name="LeadId">The lead, if a lead.</param>
internal readonly record struct AccessLogSubject(Guid? UserId, Guid? LeadId)
{
    /// <summary>No person: the action is not about one person's data.</summary>
    public static AccessLogSubject None => default;

    /// <summary>A user.</summary>
    /// <param name="userId">The user.</param>
    public static AccessLogSubject User(Guid? userId) => new(userId, null);

    /// <summary>A lead.</summary>
    /// <param name="leadId">The lead.</param>
    public static AccessLogSubject Lead(Guid? leadId) => new(null, leadId);
}
