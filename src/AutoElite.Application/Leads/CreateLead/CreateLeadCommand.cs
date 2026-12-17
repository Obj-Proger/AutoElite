namespace AutoElite.Application.Leads.CreateLead;

/// <summary>
/// Records a lead that came by phone, in person or through another channel (FR-2.1). A manager's lead goes to the
/// manager's branch and to the manager unless others are given.
/// </summary>
/// <param name="ContactName">The name the person gave.</param>
/// <param name="Phone">The phone number in E.164 format, if given.</param>
/// <param name="Email">The email address, if given; a phone or an email is required.</param>
/// <param name="SourceId">The item of the lead sources the lead arrived through; it must not be hidden.</param>
/// <param name="DesiredCategory">The licence category of interest, if known.</param>
/// <param name="Comment">A free-text comment, if any.</param>
/// <param name="BranchId">The branch handling the lead; for a manager, the manager's branch if not given.</param>
/// <param name="ManagerId">
/// The responsible manager; for a manager, the manager if not given. Without one, a lead recorded by an administrator
/// goes to the next manager in turn when the school gives leads out in turn.
/// </param>
/// <param name="NextContactAtUtc">When to contact the person next, in UTC, if planned.</param>
/// <param name="NextContactNote">What that contact is about, if anything.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record CreateLeadCommand(
    string? ContactName,
    string? Phone,
    string? Email,
    Guid SourceId,
    LicenseCategory? DesiredCategory,
    string? Comment,
    Guid? BranchId,
    Guid? ManagerId,
    DateTime? NextContactAtUtc = null,
    string? NextContactNote = null) : ICommand<Guid>;
