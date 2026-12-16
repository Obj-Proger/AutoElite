namespace AutoElite.Application.Leads;

/// <summary>The conditions of the lead list; a condition that is <see langword="null"/> does not filter.</summary>
/// <param name="Search">Text to find in the contact name, phone or email, case-insensitively.</param>
/// <param name="Status">Only leads in this status.</param>
/// <param name="SourceId">Only leads from this item of the lead sources.</param>
/// <param name="ManagerId">Only leads of this manager.</param>
/// <param name="BranchId">Only leads of this branch.</param>
/// <param name="Category">Only leads that want this licence category.</param>
public sealed record LeadListFilter(
    string? Search, LeadStatus? Status, Guid? SourceId, Guid? ManagerId, Guid? BranchId, LicenseCategory? Category = null);

/// <summary>A row of the lead list.</summary>
/// <param name="Id">The identifier of the lead.</param>
/// <param name="ContactName">The name the person gave.</param>
/// <param name="Phone">The phone number, if any.</param>
/// <param name="Email">The email address, if any.</param>
/// <param name="SourceId">The item of the lead sources the lead arrived through.</param>
/// <param name="SourceName">The name of that item in the reader's language.</param>
/// <param name="DesiredCategory">The licence category of interest, if known.</param>
/// <param name="Status">The funnel status.</param>
/// <param name="BranchId">The branch, if any.</param>
/// <param name="BranchName">The name of the branch, if any.</param>
/// <param name="ManagerId">The responsible manager, if any.</param>
/// <param name="ManagerName">The full name of the manager, if any.</param>
/// <param name="CreatedAtUtc">When the lead arrived.</param>
/// <param name="Comment">What the person wrote, if anything, for a line under the name in the list.</param>
public sealed record LeadListItem(
    Guid Id,
    string ContactName,
    string? Phone,
    string? Email,
    Guid SourceId,
    string SourceName,
    LicenseCategory? DesiredCategory,
    LeadStatus Status,
    Guid? BranchId,
    string? BranchName,
    Guid? ManagerId,
    string? ManagerName,
    DateTime CreatedAtUtc,
    string? Comment);

/// <summary>A note of the lead journal.</summary>
/// <param name="Id">The identifier of the note.</param>
/// <param name="Text">The text.</param>
/// <param name="AuthorId">The staff member who wrote it.</param>
/// <param name="AuthorName">The full name of the author.</param>
/// <param name="WrittenAtUtc">When it was written.</param>
public sealed record LeadNoteItem(Guid Id, string Text, Guid AuthorId, string AuthorName, DateTime WrittenAtUtc);

/// <summary>A transition of the lead funnel.</summary>
/// <param name="FromStatus">The status before, or <see langword="null"/> for the creation.</param>
/// <param name="ToStatus">The status after.</param>
/// <param name="ChangedAtUtc">When the status changed.</param>
/// <param name="ChangedByUserId">The user who changed it, or <see langword="null"/> for the public form or the system.</param>
/// <param name="ChangedByName">The full name of that user, if any.</param>
/// <param name="Reason">The comment given with the change, such as why the lead was lost, if any.</param>
public sealed record LeadStatusChangeItem(
    LeadStatus? FromStatus,
    LeadStatus ToStatus,
    DateTime ChangedAtUtc,
    Guid? ChangedByUserId,
    string? ChangedByName,
    string? Reason);

/// <summary>The card of a lead with its journal and status history.</summary>
/// <param name="Id">The identifier of the lead.</param>
/// <param name="ContactName">The name the person gave.</param>
/// <param name="Phone">The phone number, if any.</param>
/// <param name="Email">The email address, if any.</param>
/// <param name="SourceId">The item of the lead sources the lead arrived through.</param>
/// <param name="SourceName">The name of that item in the reader's language.</param>
/// <param name="DesiredCategory">The licence category of interest, if known.</param>
/// <param name="Comment">The comment, if any.</param>
/// <param name="Status">The funnel status.</param>
/// <param name="LostReasonId">The item of the lost reasons chosen, if the lead is lost.</param>
/// <param name="LostReasonName">The name of that item in the reader's language, if the lead is lost.</param>
/// <param name="LostComment">The comment on why the lead was lost, if any.</param>
/// <param name="ContractId">The contract the lead was converted into, if any.</param>
/// <param name="BranchId">The branch, if any.</param>
/// <param name="BranchName">The name of the branch, if any.</param>
/// <param name="ManagerId">The responsible manager, if any.</param>
/// <param name="ManagerName">The full name of the manager, if any.</param>
/// <param name="CreatedAtUtc">When the lead arrived.</param>
/// <param name="ConsentPolicyVersion">
/// The version of the privacy policy the person agreed to on the website form, or <see langword="null"/> for a lead the
/// school recorded itself.
/// </param>
/// <param name="ConsentGivenAtUtc">When the person agreed, if they did.</param>
/// <param name="Notes">The notes, oldest first.</param>
/// <param name="StatusHistory">The status transitions, oldest first.</param>
public sealed record LeadDetails(
    Guid Id,
    string ContactName,
    string? Phone,
    string? Email,
    Guid SourceId,
    string SourceName,
    LicenseCategory? DesiredCategory,
    string? Comment,
    LeadStatus Status,
    Guid? LostReasonId,
    string? LostReasonName,
    string? LostComment,
    Guid? ContractId,
    Guid? BranchId,
    string? BranchName,
    Guid? ManagerId,
    string? ManagerName,
    DateTime CreatedAtUtc,
    int? ConsentPolicyVersion,
    DateTime? ConsentGivenAtUtc,
    IReadOnlyList<LeadNoteItem> Notes,
    IReadOnlyList<LeadStatusChangeItem> StatusHistory);

/// <summary>How many leads a manager works on and how many they may work on at a time.</summary>
/// <param name="InProgress">The leads in progress that the manager is responsible for.</param>
/// <param name="Limit">
/// The leads in progress the manager may take on; an administrator may give them more, so that the number in progress can
/// be above it.
/// </param>
public sealed record LeadWorkload(int InProgress, int Limit);
