using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// What a member of the staff sees of their own work: the hours and the pay of a month, and the absences. Reading works
/// without a network once it was read; an absence is entered with one, as it closes windows of the schedule at once.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class OwnWork(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the hours and the pay of the user for a month.</summary>
    /// <param name="month">The first day of the month.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The hours, with the pay when the school shows it to its staff.</returns>
    public Task<Cached<MyPay>> ReadPayAsync(DateOnly month, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"pay/me/{month:yyyy-MM}"),
            token => createApi().Api.V1.Pay.Me.GetAsync(request => request.QueryParameters.Month = DateOf(month), token),
            MyPay.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the card of the user in the staff of the school, with their absences.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The card.</returns>
    public Task<Cached<StaffCard>> ReadCardAsync(CancellationToken cancellationToken) =>
        cache.GetAsync(
            "staff/me",
            token => createApi().Api.V1.Staff.Me.GetAsync(cancellationToken: token),
            StaffCard.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Tells what an absence on the given days would do to the schedule and the tasks of the user.</summary>
    /// <param name="from">The first day away.</param>
    /// <param name="until">The last day away.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The windows, lessons and tasks of those days.</returns>
    public async Task<AbsencePreview> PreviewAbsenceAsync(DateOnly from, DateOnly until, CancellationToken cancellationToken) =>
        await createApi().Api.V1.Staff.Absences.Preview.GetAsync(
            request =>
            {
                request.QueryParameters.From = DateOf(from);
                request.QueryParameters.Until = DateOf(until);
            },
            cancellationToken) ?? new AbsencePreview();

    /// <summary>Enters an absence of the user, which may wait for the decision of an administrator.</summary>
    /// <param name="kind">Why the user is away.</param>
    /// <param name="from">The first day away.</param>
    /// <param name="until">The last day away.</param>
    /// <param name="comment">A comment, if given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What became of the absence and of the schedule.</returns>
    public async Task<AbsenceOutcome> EnterAbsenceAsync(
        AbsenceKind kind, DateOnly from, DateOnly until, string? comment, CancellationToken cancellationToken) =>
        await createApi().Api.V1.Staff.Absences.PostAsync(
            new EnterAbsenceCommand { Kind = kind, From = DateOf(from), Until = DateOf(until), Comment = comment },
            cancellationToken: cancellationToken) ?? new AbsenceOutcome();

    /// <summary>Calls an absence off.</summary>
    /// <param name="absenceId">The absence.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the absence is called off.</returns>
    public Task CancelAbsenceAsync(Guid absenceId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Staff.Absences[absenceId].DeleteAsync(cancellationToken: cancellationToken);

    private static Date DateOf(DateOnly day) => new(day.Year, day.Month, day.Day);
}
