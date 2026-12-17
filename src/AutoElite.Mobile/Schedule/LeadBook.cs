using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The leads of the school as a manager works with them in the application: those whose next contact is due today, the
/// new ones of their branch scope, those they are working on and every lead, a lead with its notes and its journal, read
/// from the API or, without a network, from the device; the earlier leads and the students with the same phone number or
/// email address; and the actions of the funnel short of a contract, which is drawn up on the website: recording a lead
/// that came by phone or in person, taking a lead on, writing a note, marking it lost and opening it again; and how many
/// leads the user works on of the number their limit allows. These actions need the network; the next contact of a lead
/// is planned through the offline queue.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class LeadBook(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    // The leads read at once: more than a manager works on at a time.
    private const int PageSize = 100;

    /// <summary>Reads the new leads of the user's branch scope, the newest first.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The leads.</returns>
    public Task<Cached<IReadOnlyList<LeadListItem>>> ReadNewAsync(CancellationToken cancellationToken) =>
        ReadAsync("leads/new", LeadStatus.New, null, cancellationToken);

    /// <summary>Reads the leads a manager is working on, or every lead in progress, the newest first.</summary>
    /// <param name="managerId">The manager, or <see langword="null"/> for every lead in progress.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The leads.</returns>
    public Task<Cached<IReadOnlyList<LeadListItem>>> ReadInProgressAsync(Guid? managerId, CancellationToken cancellationToken) =>
        ReadAsync("leads/mine", LeadStatus.InProgress, managerId, cancellationToken);

    /// <summary>
    /// Reads the open leads of a manager, or every open lead, whose next contact is due by a moment, such as the end of
    /// today.
    /// </summary>
    /// <param name="managerId">The manager, or <see langword="null"/> for every open lead.</param>
    /// <param name="dueBy">The moment by which the contact is due.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The leads.</returns>
    public Task<Cached<IReadOnlyList<LeadListItem>>> ReadDueAsync(
        Guid? managerId, DateTimeOffset dueBy, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            "leads/today",
            async token => (await createApi().Api.V1.Leads.GetAsync(
                request =>
                {
                    request.QueryParameters.ManagerId = managerId;
                    request.QueryParameters.NextContactBeforeUtc = dueBy;
                    request.QueryParameters.PageSize = PageSize;
                },
                token))?.Items,
            LeadListItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the leads of the user's branch scope in every status, the newest first.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The leads.</returns>
    public Task<Cached<IReadOnlyList<LeadListItem>>> ReadAllAsync(CancellationToken cancellationToken) =>
        ReadAsync("leads/all", null, null, cancellationToken);

    /// <summary>
    /// Finds the earlier leads and the students with the same phone number or email address, so that a person who already
    /// came is not handled twice; it needs the network.
    /// </summary>
    /// <param name="phone">The phone number, if any.</param>
    /// <param name="email">The email address, if any.</param>
    /// <param name="exceptLeadId">The lead that is looked at, which is left out, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The leads and the students found.</returns>
    public async Task<LeadMatches> FindMatchesAsync(
        string? phone, string? email, Guid? exceptLeadId, CancellationToken cancellationToken) =>
        await createApi().Api.V1.Leads.Matches.GetAsync(
            request =>
            {
                request.QueryParameters.Phone = phone;
                request.QueryParameters.Email = email;
                request.QueryParameters.ExceptLeadId = exceptLeadId;
            },
            cancellationToken)
        ?? new LeadMatches();

    /// <summary>Reads how many leads the user works on and how many their limit allows.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The leads in progress and the limit.</returns>
    public Task<Cached<LeadWorkload>> ReadWorkloadAsync(CancellationToken cancellationToken) =>
        cache.GetAsync(
            "leads/workload",
            token => createApi().Api.V1.Me.LeadWorkload.GetAsync(cancellationToken: token),
            LeadWorkload.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads a lead with its notes.</summary>
    /// <param name="leadId">The lead.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The lead.</returns>
    public Task<Cached<LeadDetails>> ReadAsync(Guid leadId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"leads/{leadId:N}"),
            token => createApi().Api.V1.Leads[leadId].GetAsync(cancellationToken: token),
            LeadDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>
    /// Records a lead that came by phone, in person or another way; a manager's lead goes to their branch and to them.
    /// </summary>
    /// <param name="lead">The name, the contacts, the source, the category wanted and the comment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The lead.</returns>
    public async Task<Guid> CreateAsync(CreateLeadCommand lead, CancellationToken cancellationToken)
    {
        var created = await createApi().Api.V1.Leads.PostAsync(lead, cancellationToken: cancellationToken);

        return created?.Id ?? throw new InvalidOperationException("The API answered without the lead.");
    }

    /// <summary>Makes a manager responsible for a lead.</summary>
    /// <param name="leadId">The lead.</param>
    /// <param name="managerId">The manager.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the manager is assigned.</returns>
    public Task AssignAsync(Guid leadId, Guid managerId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Leads[leadId].Manager.PutAsync(
            new AssignLeadManagerCommand { LeadId = leadId, ManagerId = managerId }, cancellationToken: cancellationToken);

    /// <summary>
    /// Starts the work on a new lead; a manager who takes on a lead without a manager becomes its manager. A manager cannot
    /// take on more leads than their limit.
    /// </summary>
    /// <param name="leadId">The lead.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the lead is in progress.</returns>
    public Task StartAsync(Guid leadId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Leads[leadId].StartWork.PostAsync(cancellationToken: cancellationToken);

    /// <summary>Writes a note on a lead, such as what was said on the phone.</summary>
    /// <param name="leadId">The lead.</param>
    /// <param name="text">The note.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the note is written.</returns>
    public Task AddNoteAsync(Guid leadId, string text, CancellationToken cancellationToken) =>
        createApi().Api.V1.Leads[leadId].Notes.PostAsync(
            new AddLeadNoteCommand { LeadId = leadId, Text = text }, cancellationToken: cancellationToken);

    /// <summary>Marks an open lead lost, with the reason from the school's list.</summary>
    /// <param name="leadId">The lead.</param>
    /// <param name="reasonId">The item of the lost reasons that says why.</param>
    /// <param name="comment">More about why, if anything.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the lead is lost.</returns>
    public Task MarkLostAsync(Guid leadId, Guid reasonId, string? comment, CancellationToken cancellationToken) =>
        createApi().Api.V1.Leads[leadId].Lost.PostAsync(
            new MarkLeadLostCommand { LeadId = leadId, ReasonId = reasonId, Comment = comment }, cancellationToken: cancellationToken);

    /// <summary>Reads the items of one of the school's lists, such as the sources of leads, named in the user's language.</summary>
    /// <param name="list">The list.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>Every item in the order of the list, hidden ones marked, from the API or as last read.</returns>
    public Task<Cached<IReadOnlyList<ListItemOption>>> ReadOptionsAsync(SchoolList list, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            $"lists/{list}",
            token => createApi().Api.V1.Lists[list.ToString()].OptionsPath.GetAsync(cancellationToken: token),
            ListItemOption.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Opens a lost lead again.</summary>
    /// <param name="leadId">The lead.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the lead is in progress again.</returns>
    public Task ReopenAsync(Guid leadId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Leads[leadId].Reopen.PostAsync(cancellationToken: cancellationToken);

    private Task<Cached<IReadOnlyList<LeadListItem>>> ReadAsync(
        string key, LeadStatus? status, Guid? managerId, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            key,
            async token => (await createApi().Api.V1.Leads.GetAsync(
                request =>
                {
                    request.QueryParameters.Status = status;
                    request.QueryParameters.ManagerId = managerId;
                    request.QueryParameters.PageSize = PageSize;
                },
                token))?.Items,
            LeadListItem.CreateFromDiscriminatorValue,
            cancellationToken);
}
