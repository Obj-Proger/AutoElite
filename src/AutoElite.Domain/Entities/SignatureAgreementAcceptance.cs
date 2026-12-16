namespace AutoElite.Domain.Entities;

/// <summary>
/// The record that a user accepted an edition of the agreement on the simple electronic signature: who, when, which
/// edition, and from which device and address, as evidence of the agreement. A record is never changed or removed.
/// </summary>
public sealed class SignatureAgreementAcceptance : BaseEntity
{
    /// <summary>The longest IP address kept, an IPv6 address in its full text form.</summary>
    public const int MaxAddressLength = 45;

    /// <summary>The longest name of a device kept.</summary>
    public const int MaxDeviceNameLength = 100;

    /// <summary>Gets the user who accepted.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets the edition accepted.</summary>
    public Guid AgreementId { get; private set; }

    /// <summary>Gets the number of the edition accepted, kept for reading without the edition.</summary>
    public int Edition { get; private set; }

    /// <summary>Gets when the user accepted, in UTC.</summary>
    public DateTime AcceptedAtUtc { get; private set; }

    /// <summary>Gets the IP address the user accepted from, if known.</summary>
    public string? Address { get; private set; }

    /// <summary>Gets the device the user accepted on, such as «Chrome · Windows», if known.</summary>
    public string? DeviceName { get; private set; }

    private SignatureAgreementAcceptance(
        Guid id, Guid userId, SignatureAgreement agreement, DateTime acceptedAtUtc, string? address, string? deviceName) : base(id)
    {
        UserId = userId;
        AgreementId = agreement.Id;
        Edition = agreement.Edition;
        AcceptedAtUtc = acceptedAtUtc;
        Address = Trim(address, MaxAddressLength);
        DeviceName = Trim(deviceName, MaxDeviceNameLength);
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private SignatureAgreementAcceptance()
    {
    }

    /// <summary>Records that the user accepted the edition.</summary>
    /// <param name="userId">The user.</param>
    /// <param name="agreement">The edition, the one in force.</param>
    /// <param name="acceptedAtUtc">The current UTC time.</param>
    /// <param name="address">The IP address of the request, if known; cut to the longest kept.</param>
    /// <param name="deviceName">The device of the request, if known; cut to the longest kept.</param>
    public static SignatureAgreementAcceptance Record(
        Guid userId, SignatureAgreement agreement, DateTime acceptedAtUtc, string? address, string? deviceName)
    {
        ArgumentNullException.ThrowIfNull(agreement);

        return new SignatureAgreementAcceptance(Guid.CreateVersion7(), userId, agreement, acceptedAtUtc, address, deviceName);
    }

    private static string? Trim(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length > maxLength ? value[..maxLength] : value;
}
