using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Leads;
using AutoElite.Application.Lists;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Configurations;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>
/// Reads leads with the names of their branch, manager and the people in their journal, the standing of managers for
/// the queue and the leads and students that may be the same person, without tracking.
/// </summary>
internal sealed class LeadQueries(AutoEliteDbContext dbContext) : ILeadQueries
{
    /// <summary>The most leads, and the most students, a search for matches returns.</summary>
    private const int MaxMatches = 10;

    /// <inheritdoc />
    public async Task<PagedList<LeadListItem>> GetListAsync(
        LeadListFilter filter, DataScope scope, PageRequest page, CancellationToken cancellationToken = default)
    {
        var leads = InScope(dbContext.Set<Lead>().AsNoTracking(), scope);

        if (QueryExtensions.ContainsPattern(filter.Search) is { } pattern)
        {
            // Phone and email are value objects stored as text; the casts let SQL search them.
            leads = leads.Where(lead =>
                EF.Functions.ILike(lead.ContactName, pattern, QueryExtensions.LikeEscape)
                || EF.Functions.ILike((string)(object)lead.Phone!, pattern, QueryExtensions.LikeEscape)
                || EF.Functions.ILike((string)(object)lead.Email!, pattern, QueryExtensions.LikeEscape));
        }

        if (filter.Status is { } status)
            leads = leads.Where(lead => lead.Status == status);

        if (filter.SourceId is { } sourceId)
            leads = leads.Where(lead => lead.SourceId == sourceId);

        if (filter.ManagerId is { } managerId)
            leads = leads.Where(lead => lead.ManagerId == managerId);

        if (filter.BranchId is { } branchId)
            leads = leads.Where(lead => lead.BranchId == branchId);

        if (filter.Category is { } category)
            leads = leads.Where(lead => lead.DesiredCategory == category);

        if (filter.NextContactBeforeUtc is { } before)
        {
            leads = leads.Where(lead => lead.NextContactAtUtc < before
                && (lead.Status == LeadStatus.New || lead.Status == LeadStatus.InProgress));
        }

        var rows = Rows(leads, scope);
        var ordered = filter.NextContactBeforeUtc is null
            ? rows.OrderByDescending(row => row.CreatedAtUtc).ThenByDescending(row => row.Id)
            : rows.OrderBy(row => row.NextContactAtUtc).ThenBy(row => row.Id);
        var (pageRows, totalCount) = await ordered.ReadPageAsync(page, cancellationToken);
        LeadListItem[] items =
        [
            .. pageRows.Select(row => new LeadListItem(
                row.Id, row.ContactName, row.Phone?.Value, row.Email?.Value, row.SourceId, row.SourceName, row.DesiredCategory, row.Status,
                row.BranchId, row.BranchName, row.ManagerId,
                PersonNames.Format(row.ManagerLastName, row.ManagerFirstName, row.ManagerMiddleName), row.CreatedAtUtc,
                row.Comment, row.NextContactAtUtc, row.NextContactNote, row.HasMatches))
        ];

        return new PagedList<LeadListItem>(items, page, totalCount);
    }

    /// <inheritdoc />
    public Task<int> CountInProgressAsync(Guid managerId, CancellationToken cancellationToken = default) =>
        dbContext.Set<Lead>().AsNoTracking()
            .CountAsync(lead => lead.ManagerId == managerId && lead.Status == LeadStatus.InProgress, cancellationToken);

    /// <inheritdoc />
    public async Task<LeadDetails?> GetDetailsAsync(Guid leadId, CancellationToken cancellationToken = default)
    {
        var row = await Rows(dbContext.Set<Lead>().AsNoTracking().Where(lead => lead.Id == leadId), null)
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null)
            return null;

        // The consent is read on its own, since the rows of the list do not need it.
        var consent = await dbContext.Set<Lead>().AsNoTracking()
            .Where(lead => lead.Id == leadId && lead.Consent != null)
            .Select(lead => new { lead.Consent!.PolicyVersion, lead.Consent.GivenAtUtc })
            .FirstOrDefaultAsync(cancellationToken);
        var attribution = await dbContext.Set<Lead>().AsNoTracking()
            .Where(lead => lead.Id == leadId)
            .Select(lead => lead.Attribution)
            .FirstOrDefaultAsync(cancellationToken);

        var activities = await (
                from activity in dbContext.Set<LeadActivity>().AsNoTracking()
                join author in dbContext.Set<User>() on activity.ByUserId equals (Guid?)author.Id into authors
                from author in authors.DefaultIfEmpty()
                join manager in dbContext.Set<User>() on activity.ManagerId equals (Guid?)manager.Id into managers
                from manager in managers.DefaultIfEmpty()
                where EF.Property<Guid>(activity, LeadConfiguration.LeadKey) == leadId
                orderby activity.OccurredAtUtc, activity.Id
                select new
                {
                    activity.Kind,
                    activity.OccurredAtUtc,
                    activity.ByUserId,
                    ByLastName = author == null ? null : author.FullName.LastName,
                    ByFirstName = author == null ? null : author.FullName.FirstName,
                    ByMiddleName = author == null ? null : author.FullName.MiddleName,
                    activity.ManagerId,
                    ManagerLastName = manager == null ? null : manager.FullName.LastName,
                    ManagerFirstName = manager == null ? null : manager.FullName.FirstName,
                    ManagerMiddleName = manager == null ? null : manager.FullName.MiddleName,
                    activity.ContactAtUtc,
                    activity.Text
                })
            .ToListAsync(cancellationToken);

        var notes = await (
                from note in dbContext.Set<LeadNote>().AsNoTracking()
                join author in dbContext.Set<User>() on note.AuthorId equals author.Id
                where EF.Property<Guid>(note, LeadConfiguration.LeadKey) == leadId
                orderby note.WrittenAtUtc, note.Id
                select new
                {
                    note.Id,
                    note.Text,
                    note.AuthorId,
                    author.FullName.LastName,
                    author.FullName.FirstName,
                    author.FullName.MiddleName,
                    note.WrittenAtUtc
                })
            .ToListAsync(cancellationToken);

        var history = await (
                from change in dbContext.Set<LeadStatusChange>().AsNoTracking()
                join user in dbContext.Set<User>() on change.ChangedByUserId equals (Guid?)user.Id into users
                from user in users.DefaultIfEmpty()
                where EF.Property<Guid>(change, LeadConfiguration.LeadKey) == leadId
                orderby change.ChangedAtUtc, change.Id
                select new
                {
                    change.FromStatus,
                    change.ToStatus,
                    change.ChangedAtUtc,
                    change.ChangedByUserId,
                    LastName = user == null ? null : user.FullName.LastName,
                    FirstName = user == null ? null : user.FullName.FirstName,
                    MiddleName = user == null ? null : user.FullName.MiddleName,
                    change.Reason
                })
            .ToListAsync(cancellationToken);

        return new LeadDetails(
            row.Id, row.ContactName, row.Phone?.Value, row.Email?.Value, row.SourceId, row.SourceName, row.DesiredCategory,
            row.Comment, row.Status, row.LostReasonId, row.LostReasonName, row.LostComment, row.ContractId, row.BranchId, row.BranchName, row.ManagerId,
            PersonNames.Format(row.ManagerLastName, row.ManagerFirstName, row.ManagerMiddleName), row.CreatedAtUtc,
            consent?.PolicyVersion, consent?.GivenAtUtc,
            [
                .. notes.Select(note => new LeadNoteItem(
                    note.Id, note.Text, note.AuthorId, PersonNames.Format(note.LastName, note.FirstName, note.MiddleName)!,
                    note.WrittenAtUtc))
            ],
            [
                .. history.Select(change => new LeadStatusChangeItem(
                    change.FromStatus, change.ToStatus, change.ChangedAtUtc, change.ChangedByUserId,
                    PersonNames.Format(change.LastName, change.FirstName, change.MiddleName), change.Reason))
            ],
            attribution is null
                ? null
                : new LeadAttributionItem(attribution.Source, attribution.Medium, attribution.Campaign, attribution.LandingPage),
            row.NextContactAtUtc,
            row.NextContactNote,
            [
                .. activities.Select(activity => new LeadActivityItem(
                    activity.Kind, activity.OccurredAtUtc, activity.ByUserId,
                    PersonNames.Format(activity.ByLastName, activity.ByFirstName, activity.ByMiddleName),
                    activity.ManagerId,
                    PersonNames.Format(activity.ManagerLastName, activity.ManagerFirstName, activity.ManagerMiddleName),
                    activity.ContactAtUtc, activity.Text))
            ]);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LeadQueueStanding>> GetQueueStandingsAsync(
        IReadOnlyCollection<Guid> managerIds, CancellationToken cancellationToken = default)
    {
        var leads = dbContext.Set<Lead>().AsNoTracking();
        var activities = dbContext.Set<LeadActivity>().AsNoTracking();
        var rows = await dbContext.Set<User>().AsNoTracking()
            .Where(user => managerIds.Contains(user.Id))
            .Select(user => new
            {
                user.Id,
                user.FullName.LastName,
                user.FullName.FirstName,
                user.FullName.MiddleName,
                user.LeadLimit,
                OpenLeads = leads.Count(lead => lead.ManagerId == user.Id
                    && (lead.Status == LeadStatus.New || lead.Status == LeadStatus.InProgress)),
                InProgressLeads = leads.Count(lead => lead.ManagerId == user.Id && lead.Status == LeadStatus.InProgress),
                LastQueueLeadAtUtc = activities
                    .Where(activity => activity.ManagerId == user.Id && activity.Kind == LeadActivityKind.ManagerAssigned
                        && activity.ByUserId == null)
                    .Max(activity => (DateTime?)activity.OccurredAtUtc)
            })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.Select(row => new LeadQueueStanding(
                row.Id, PersonNames.Format(row.LastName, row.FirstName, row.MiddleName)!, row.LeadLimit, row.OpenLeads,
                row.InProgressLeads, row.LastQueueLeadAtUtc))
        ];
    }

    /// <inheritdoc />
    public async Task<LeadMatches> FindMatchesAsync(
        PhoneNumber? phone, Email? email, Guid? exceptLeadId, DataScope scope, CancellationToken cancellationToken = default)
    {
        var leads = InScope(dbContext.Set<Lead>().AsNoTracking(), scope)
            .Where(lead => lead.Id != exceptLeadId && ((phone != null && lead.Phone == phone) || (email != null && lead.Email == email)));
        var notes = dbContext.Set<LeadNote>().AsNoTracking();
        var leadRows = await (
                from lead in leads
                join manager in dbContext.Set<User>() on lead.ManagerId equals (Guid?)manager.Id into managers
                from manager in managers.DefaultIfEmpty()
                join reason in dbContext.Set<ListItem>() on lead.LostReasonId equals (Guid?)reason.Id into reasons
                from reason in reasons.DefaultIfEmpty()
                orderby lead.CreatedAtUtc descending, lead.Id descending
                select new
                {
                    lead.Id,
                    lead.ContactName,
                    lead.Status,
                    lead.CreatedAtUtc,
                    lead.LostReasonId,
                    ReasonCode = reason == null ? null : reason.Code,
                    ReasonCustomName = reason == null ? null : reason.CustomName,
                    ManagerLastName = manager == null ? null : manager.FullName.LastName,
                    ManagerFirstName = manager == null ? null : manager.FullName.FirstName,
                    ManagerMiddleName = manager == null ? null : manager.FullName.MiddleName,
                    LastNote = notes
                        .Where(note => EF.Property<Guid>(note, LeadConfiguration.LeadKey) == lead.Id)
                        .OrderByDescending(note => note.WrittenAtUtc)
                        .Select(note => note.Text)
                        .FirstOrDefault(),
                    ByPhone = phone != null && lead.Phone == phone,
                    ByEmail = email != null && lead.Email == email
                })
            .Take(MaxMatches)
            .ToListAsync(cancellationToken);

        var contracts = dbContext.Set<Contract>().AsNoTracking();
        var studentRows = await (
                from user in Students()
                where (phone != null && user.Phone == phone) || (email != null && user.Email == email)
                let contract = contracts
                    .Where(contract => contract.StudentId == user.Id)
                    .OrderByDescending(contract => contract.CreatedAtUtc)
                    .FirstOrDefault()
                where contract == null || scope.IsSchoolWide || contract.BranchId == null
                    || scope.BranchIds.Contains(contract.BranchId.Value)
                join curator in dbContext.Set<User>() on contract.CuratorId equals (Guid?)curator.Id into curators
                from curator in curators.DefaultIfEmpty()
                orderby user.FullName.LastName, user.FullName.FirstName, user.Id
                select new
                {
                    user.Id,
                    user.FullName.LastName,
                    user.FullName.FirstName,
                    user.FullName.MiddleName,
                    ContractId = contract == null ? (Guid?)null : contract.Id,
                    ContractNumber = contract == null ? null : contract.Number,
                    ContractStatus = contract == null ? (ContractStatus?)null : contract.Status,
                    Category = contract == null ? (LicenseCategory?)null : contract.Category,
                    CuratorLastName = curator == null ? null : curator.FullName.LastName,
                    CuratorFirstName = curator == null ? null : curator.FullName.FirstName,
                    CuratorMiddleName = curator == null ? null : curator.FullName.MiddleName,
                    ByPhone = phone != null && user.Phone == phone,
                    ByEmail = email != null && user.Email == email
                })
            .Take(MaxMatches)
            .ToListAsync(cancellationToken);

        return new LeadMatches(
            [
                .. leadRows.Select(row => new LeadMatchItem(
                    row.Id, row.ContactName, row.Status, row.CreatedAtUtc,
                    row.LostReasonId is null ? null : new ListItemName(SchoolList.LostReasons, row.ReasonCode, row.ReasonCustomName).ToString(),
                    PersonNames.Format(row.ManagerLastName, row.ManagerFirstName, row.ManagerMiddleName), row.LastNote,
                    row.ByPhone, row.ByEmail))
            ],
            [
                .. studentRows.Select(row => new StudentMatchItem(
                    row.Id, PersonNames.Format(row.LastName, row.FirstName, row.MiddleName)!, row.ContractId, row.ContractNumber,
                    row.ContractStatus, row.Category,
                    PersonNames.Format(row.CuratorLastName, row.CuratorFirstName, row.CuratorMiddleName), row.ByPhone, row.ByEmail))
            ]);
    }

    private static IQueryable<Lead> InScope(IQueryable<Lead> leads, DataScope scope) =>
        scope.IsSchoolWide ? leads : leads.Where(lead => lead.BranchId == null || scope.BranchIds.Contains(lead.BranchId.Value));

    private IQueryable<User> Students() =>
        dbContext.Set<User>().AsNoTracking().Where(user => dbContext.Set<UserRoleAssignment>()
            .Any(assignment => assignment.UserId == user.Id && assignment.Role == UserRole.Student));

    private IQueryable<LeadRow> Rows(IQueryable<Lead> leads, DataScope? matchScope) =>
        from lead in leads
        join branch in dbContext.Set<Branch>() on lead.BranchId equals (Guid?)branch.Id into branches
        from branch in branches.DefaultIfEmpty()
        join manager in dbContext.Set<User>() on lead.ManagerId equals (Guid?)manager.Id into managers
        from manager in managers.DefaultIfEmpty()
        join source in dbContext.Set<ListItem>() on lead.SourceId equals source.Id
        join reason in dbContext.Set<ListItem>() on lead.LostReasonId equals (Guid?)reason.Id into reasons
        from reason in reasons.DefaultIfEmpty()
        select new LeadRow
        {
            Id = lead.Id,
            ContactName = lead.ContactName,
            Phone = lead.Phone,
            Email = lead.Email,
            SourceId = lead.SourceId,
            SourceCode = source.Code,
            SourceCustomName = source.CustomName,
            DesiredCategory = lead.DesiredCategory,
            Comment = lead.Comment,
            Status = lead.Status,
            LostReasonId = lead.LostReasonId,
            LostReasonCode = reason == null ? null : reason.Code,
            LostReasonCustomName = reason == null ? null : reason.CustomName,
            LostComment = lead.LostComment,
            ContractId = lead.ContractId,
            BranchId = lead.BranchId,
            BranchName = branch == null ? null : branch.Name,
            ManagerId = lead.ManagerId,
            ManagerLastName = manager == null ? null : manager.FullName.LastName,
            ManagerFirstName = manager == null ? null : manager.FullName.FirstName,
            ManagerMiddleName = manager == null ? null : manager.FullName.MiddleName,
            CreatedAtUtc = lead.CreatedAtUtc,
            NextContactAtUtc = lead.NextContactAtUtc,
            NextContactNote = lead.NextContactNote,
            HasMatches = matchScope != null
                && ((lead.Phone != null
                        && (InScope(dbContext.Set<Lead>(), matchScope).Any(other => other.Id != lead.Id && other.Phone == lead.Phone)
                            || Students().Any(user => user.Phone == lead.Phone)))
                    || (lead.Email != null
                        && (InScope(dbContext.Set<Lead>(), matchScope).Any(other => other.Id != lead.Id && other.Email == lead.Email)
                            || Students().Any(user => user.Email == lead.Email))))
        };

    /// <summary>The columns of a lead that the read models are built from.</summary>
    private sealed class LeadRow
    {
        public Guid Id { get; init; }

        public string ContactName { get; init; } = null!;

        public PhoneNumber? Phone { get; init; }

        public Email? Email { get; init; }

        public Guid SourceId { get; init; }

        public string? SourceCode { get; init; }

        public string? SourceCustomName { get; init; }

        /// <summary>Gets the name of the source in the language of the request.</summary>
        public string SourceName => new ListItemName(SchoolList.LeadSources, SourceCode, SourceCustomName).ToString();

        public LicenseCategory? DesiredCategory { get; init; }

        public string? Comment { get; init; }

        public LeadStatus Status { get; init; }

        public Guid? LostReasonId { get; init; }

        public string? LostReasonCode { get; init; }

        public string? LostReasonCustomName { get; init; }

        public string? LostComment { get; init; }

        /// <summary>Gets the name of the lost reason in the language of the request, if the lead is lost.</summary>
        public string? LostReasonName =>
            LostReasonId is null ? null : new ListItemName(SchoolList.LostReasons, LostReasonCode, LostReasonCustomName).ToString();

        public Guid? ContractId { get; init; }

        public Guid? BranchId { get; init; }

        public string? BranchName { get; init; }

        public Guid? ManagerId { get; init; }

        public string? ManagerLastName { get; init; }

        public string? ManagerFirstName { get; init; }

        public string? ManagerMiddleName { get; init; }

        public DateTime CreatedAtUtc { get; init; }

        public DateTime? NextContactAtUtc { get; init; }

        public string? NextContactNote { get; init; }

        public bool HasMatches { get; init; }
    }
}
