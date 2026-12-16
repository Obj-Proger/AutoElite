namespace AutoElite.Domain.Enums;

/// <summary>
/// An action that the school can allow or forbid for a role, on top of what the role itself grants.
/// Which roles a permission applies to, and whether they hold it by default, is defined in
/// <see cref="Policies.PermissionPolicy"/>; an administrator holds every permission.
/// </summary>
/// <remarks>The values are stored by name, so members may be reordered but must not be renamed.</remarks>
public enum Permission
{
    /// <summary>See the phone number and email of a student in the student's progress card.</summary>
    ViewStudentContacts = 1,

    /// <summary>Change the price of a contract.</summary>
    ChangeContractPrice = 2,

    /// <summary>Terminate a contract before the training ends.</summary>
    TerminateContract = 3,

    /// <summary>Refund a confirmed payment.</summary>
    RefundPayments = 4,

    /// <summary>Cancel a payment that has not been confirmed yet.</summary>
    CancelPayments = 5,

    /// <summary>Book driving lessons for students and cancel their bookings.</summary>
    ManageDrivingBookings = 6,

    /// <summary>Create and change study groups, and enrol students in them or withdraw them.</summary>
    ManageStudyGroups = 7,

    /// <summary>Invite students, change their details, deactivate and reactivate accounts, and resend invitations.</summary>
    ManageUsers = 8,

    /// <summary>See the reports on leads, contracts, instructor workload and staff activity.</summary>
    ViewAnalytics = 9,

    /// <summary>See the revenue report.</summary>
    ViewRevenue = 10,

    /// <summary>Download reports as files.</summary>
    ExportReports = 11
}
