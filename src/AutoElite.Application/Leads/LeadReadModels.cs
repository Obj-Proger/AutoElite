namespace AutoElite.Application.Leads;

/// <summary>The conditions of the lead list; a condition that is <see langword="null"/> does not filter.</summary>
/// <param name="Search">Text to find in the contact name, phone or email, case-insensitively.</param>
/// <param name="Status">Only leads in this status.</param>
/// <param name="SourceId">Only leads from this item of the lead sources.</param>
/// <param name="ManagerId">Only leads of this manager.</param>
/// <param name="BranchId">Only leads of this branch.</param>
/// <param name="Category">Only leads that want this licence category.</param>
/// <param name="NextContactBeforeUtc">
/// Only open leads whose next contact comes before this time, such as the end of the reader's day; they are listed by
/// the time of the contact, the earliest first, so that overdue contacts lead.
/// </param>
public sealed record LeadListFilter(
    string? Search,
    LeadStatus? Status,
    Guid? SourceId,
    Guid? ManagerId,
    Guid? BranchId,
    LicenseCategory? Category = null,
    DateTime? NextContactBeforeUtc = null);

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
/// <param name="NextContactAtUtc">When the person should be contacted next, if planned.</param>
/// <param name="NextContactNote">What that contact is about, if anything.</param>
/// <param name="HasMatches">Whether another lead or a student the reader can see has the same phone or email.</param>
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
    string? Comment,
    DateTime? NextContactAtUtc = null,
    string? NextContactNote = null,
    bool HasMatches = false);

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
/// <param name="Attribution">The advertisement a website lead came by, if any.</param>
/// <param name="NextContactAtUtc">When the person should be contacted next, if planned.</param>
/// <param name="NextContactNote">What that contact is about, if anything.</param>
/// <param name="Activities">The assignments and next contacts, oldest first.</param>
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
    IReadOnlyList<LeadStatusChangeItem> StatusHistory,
    LeadAttributionItem? Attribution,
    DateTime? NextContactAtUtc,
    string? NextContactNote,
    IReadOnlyList<LeadActivityItem> Activities);

/// <summary>The advertisement a website lead came by.</summary>
/// <param name="Source">The utm_source tag, if any.</param>
/// <param name="Medium">The utm_medium tag, if any.</param>
/// <param name="Campaign">The utm_campaign tag, if any.</param>
/// <param name="LandingPage">The first page of the website the person opened, if known.</param>
public sealed record LeadAttributionItem(string? Source, string? Medium, string? Campaign, string? LandingPage);

/// <summary>An assignment or a next contact in the lead journal.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="OccurredAtUtc">When it happened.</param>
/// <param name="ByUserId">Who did it, or <see langword="null"/> for the system, such as the queue.</param>
/// <param name="ByName">The full name of that user, if any.</param>
/// <param name="ManagerId">The manager who became responsible, for an assignment.</param>
/// <param name="ManagerName">The full name of that manager.</param>
/// <param name="ContactAtUtc">The time of the contact that was set, made or removed.</param>
/// <param name="Text">What the contact is about, if anything.</param>
public sealed record LeadActivityItem(
    LeadActivityKind Kind,
    DateTime OccurredAtUtc,
    Guid? ByUserId,
    string? ByName,
    Guid? ManagerId,
    string? ManagerName,
    DateTime? ContactAtUtc,
    string? Text);

/// <summary>The leads and students with the same phone or email as a lead, which may be the same person.</summary>
/// <param name="Leads">The other leads, newest first.</param>
/// <param name="Students">The students.</param>
public sealed record LeadMatches(IReadOnlyList<LeadMatchItem> Leads, IReadOnlyList<StudentMatchItem> Students);

/// <summary>Another lead with the same phone or email.</summary>
/// <param name="Id">The identifier of the lead.</param>
/// <param name="ContactName">The name the person gave.</param>
/// <param name="Status">The funnel status.</param>
/// <param name="CreatedAtUtc">When it arrived.</param>
/// <param name="LostReasonName">Why it was lost, in the reader's language, if it was.</param>
/// <param name="ManagerName">The full name of its manager, if any.</param>
/// <param name="LastNote">The latest note of its journal, if any.</param>
/// <param name="ByPhone">Whether the phone is the same.</param>
/// <param name="ByEmail">Whether the email is the same.</param>
public sealed record LeadMatchItem(
    Guid Id,
    string ContactName,
    LeadStatus Status,
    DateTime CreatedAtUtc,
    string? LostReasonName,
    string? ManagerName,
    string? LastNote,
    bool ByPhone,
    bool ByEmail);

/// <summary>A student with the same phone or email, with their latest contract.</summary>
/// <param name="UserId">The identifier of the student.</param>
/// <param name="FullName">The full name.</param>
/// <param name="ContractId">The latest contract, if any.</param>
/// <param name="ContractNumber">Its number.</param>
/// <param name="ContractStatus">Its status.</param>
/// <param name="Category">Its licence category.</param>
/// <param name="CuratorName">The full name of its curator, if any.</param>
/// <param name="ByPhone">Whether the phone is the same.</param>
/// <param name="ByEmail">Whether the email is the same.</param>
public sealed record StudentMatchItem(
    Guid UserId,
    string FullName,
    Guid? ContractId,
    string? ContractNumber,
    ContractStatus? ContractStatus,
    LicenseCategory? Category,
    string? CuratorName,
    bool ByPhone,
    bool ByEmail);

/// <summary>How many leads a manager works on and how many they may work on at a time.</summary>
/// <param name="InProgress">The leads in progress that the manager is responsible for.</param>
/// <param name="Limit">
/// The leads in progress the manager may take on, or <see langword="null"/> if the school sets no limit; an
/// administrator may give them more, so that the number in progress can be above it.
/// </param>
public sealed record LeadWorkload(int InProgress, int? Limit);

/// <summary>How loaded a manager is, for the queue of new leads.</summary>
/// <param name="ManagerId">The identifier of the manager.</param>
/// <param name="ManagerName">The full name of the manager.</param>
/// <param name="PersonalLimit">The limit on the card of the manager.</param>
/// <param name="OpenLeads">The new and in-progress leads the manager is responsible for.</param>
/// <param name="InProgressLeads">The leads in progress the manager is responsible for.</param>
/// <param name="LastQueueLeadAtUtc">When the queue last gave the manager a lead, if ever.</param>
public sealed record LeadQueueStanding(
    Guid ManagerId, string ManagerName, int PersonalLimit, int OpenLeads, int InProgressLeads, DateTime? LastQueueLeadAtUtc);

/// <summary>Where a new lead will go when it is recorded.</summary>
/// <param name="Distribution">How the school gives new leads to managers.</param>
/// <param name="ToCaller">Whether the lead will be the caller's own, since a manager records it.</param>
/// <param name="ManagerId">The manager who will get the lead, if one is known.</param>
/// <param name="ManagerName">The full name of that manager.</param>
/// <param name="ManagerLeads">
/// The leads of that manager that count against the limit: in progress for the caller, open ones for the queue.
/// </param>
/// <param name="ManagerLimit">The limit of that manager, or <see langword="null"/> if there is none.</param>
/// <param name="ManagersWhoSee">For the first to take it: how many managers will see the lead and be told.</param>
public sealed record LeadRouting(
    LeadDistribution Distribution,
    bool ToCaller,
    Guid? ManagerId,
    string? ManagerName,
    int? ManagerLeads,
    int? ManagerLimit,
    int ManagersWhoSee);
