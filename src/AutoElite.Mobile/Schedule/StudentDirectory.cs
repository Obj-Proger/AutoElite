using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The students of the school as a manager or an administrator works with them: found by a part of the name, the email
/// address or the phone number, with the card of a student, their contracts with the payments, their driving lessons
/// ahead, and the actions of the office: booking a driving slot for a student, moving or cancelling a booking, recording
/// a payment and confirming one, and reminding the customer of a payment due. The card, the money, the payments and the
/// lessons are read from the API or, without a network, from the device; the search, the free slots and the other
/// actions need the network, and a payment waits in the queue of actions for it.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class StudentDirectory(OfflineCache cache, Func<AutoEliteApiClient> createApi, TimeProvider timeProvider)
{
    // The students shown for a search: enough to find one, few enough to read at once.
    private const int PageSize = 30;

    // How far ahead the lessons of a student and the free slots to move one to are read, within the 92 days of the API.
    private static readonly TimeSpan _ahead = TimeSpan.FromDays(30);

    /// <summary>Finds the active students of the user's branch scope, sorted by name.</summary>
    /// <param name="search">A part of the name, the email address or the phone number; empty for the first students.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The students found.</returns>
    public async Task<IReadOnlyList<UserListItem>> SearchAsync(string search, CancellationToken cancellationToken)
    {
        var text = search.Trim();
        var page = await createApi().Api.V1.Users.GetAsync(
            request =>
            {
                request.QueryParameters.Role = UserRole.Student;
                request.QueryParameters.IsActive = true;
                request.QueryParameters.Search = text.Length == 0 ? null : text;
                request.QueryParameters.PageSize = PageSize;
            },
            cancellationToken);

        return [.. (page?.Items ?? []).OfType<UserListItem>()];
    }

    /// <summary>Reads the card of a student: who they are and each of their contracts with its money and progress.</summary>
    /// <param name="studentId">The student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The card.</returns>
    public Task<Cached<StudentCard>> ReadCardAsync(Guid studentId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"students/{studentId:N}/card"),
            token => createApi().Api.V1.Students[studentId].Card.GetAsync(cancellationToken: token),
            StudentCard.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the payments of a contract, the latest first.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The payments.</returns>
    public Task<Cached<IReadOnlyList<PaymentItem>>> ReadPaymentsAsync(Guid contractId, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            string.Create(CultureInfo.InvariantCulture, $"contracts/{contractId:N}/payments"),
            token => createApi().Api.V1.Contracts[contractId].Payments.GetAsync(cancellationToken: token),
            PaymentItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the driving lessons a student has booked in the next weeks, the earliest first.</summary>
    /// <param name="studentId">The student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The slots with the active bookings of the student that have not started.</returns>
    public async Task<Cached<IReadOnlyList<DrivingScheduleItem>>> ReadLessonsAheadAsync(
        Guid studentId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var slots = await cache.GetListAsync(
            string.Create(CultureInfo.InvariantCulture, $"students/{studentId:N}/driving-ahead"),
            token => createApi().Api.V1.DrivingSlots.GetAsync(
                request =>
                {
                    request.QueryParameters.FromUtc = now;
                    request.QueryParameters.ToUtc = now + _ahead;
                    request.QueryParameters.Status = DrivingSlotStatus.Booked;
                },
                token),
            DrivingScheduleItem.CreateFromDiscriminatorValue,
            cancellationToken);
        IReadOnlyList<DrivingScheduleItem> lessons =
        [
            .. slots.Value
                .Where(item => item is { Slot.StartUtc: { } start, Booking: { } booking }
                    && start > now
                    && booking.StudentId == studentId
                    && booking.Status == DrivingBookingStatus.Active)
                .OrderBy(item => item.Slot!.StartUtc)
        ];

        return new Cached<IReadOnlyList<DrivingScheduleItem>>(lessons, slots.SavedAt, slots.IsFromCache);
    }

    /// <summary>Finds the free slots of the next weeks on a vehicle of a licence category and a gearbox.</summary>
    /// <param name="category">The licence category of the vehicle.</param>
    /// <param name="transmission">The gearbox of the vehicle.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The slots that have not started, the earliest first.</returns>
    public async Task<IReadOnlyList<DrivingSlotItem>> FindFreeSlotsAsync(
        LicenseCategory? category, Transmission? transmission, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var slots = await createApi().Api.V1.DrivingSlots.GetAsync(
            request =>
            {
                request.QueryParameters.FromUtc = now;
                request.QueryParameters.ToUtc = now + _ahead;
                request.QueryParameters.Status = DrivingSlotStatus.Available;
            },
            cancellationToken);

        return
        [
            .. (slots ?? [])
                .Select(item => item.Slot)
                .OfType<DrivingSlotItem>()
                .Where(slot => slot.Id is not null
                    && slot.StartUtc > now
                    && (category is null || slot.Category == category)
                    && (transmission is null || slot.Transmission == transmission))
                .OrderBy(slot => slot.StartUtc)
        ];
    }

    /// <summary>Cancels the booking of a driving slot, with the reason; the slot becomes free again.</summary>
    /// <param name="slotId">The slot.</param>
    /// <param name="reason">Why the booking is cancelled.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the booking is cancelled.</returns>
    public Task CancelBookingAsync(Guid slotId, string reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingSlots[slotId].CancelBooking.PostAsync(
            new CancelDrivingBookingCommand { SlotId = slotId, Reason = reason }, cancellationToken: cancellationToken);

    /// <summary>Books a free driving slot for a contract of a student.</summary>
    /// <param name="slotId">The slot.</param>
    /// <param name="contractId">The contract, which must fit the vehicle of the slot.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the slot is booked.</returns>
    public Task BookAsync(Guid slotId, Guid contractId, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingSlots[slotId].Book.PostAsync(
            new BookDrivingSlotCommand { SlotId = slotId, ContractId = contractId }, cancellationToken: cancellationToken);

    /// <summary>
    /// Records a payment towards a contract under the identifier the device chose for it, so that it can be sent again
    /// from the queue of actions without being recorded twice.
    /// </summary>
    /// <param name="payment">The payment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the payment is recorded.</returns>
    public Task RegisterPaymentAsync(RegisterContractPayment payment, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payment);

        return payment.SendAsync(createApi(), cancellationToken);
    }

    /// <summary>
    /// Reads the money of a contract: its payment schedule with what is paid of each part, and its parties.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The money.</returns>
    public Task<Cached<ContractMoneyDetails>> ReadMoneyAsync(Guid contractId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"contracts/{contractId:N}/money"),
            token => createApi().Api.V1.Contracts[contractId].Money.GetAsync(cancellationToken: token),
            ContractMoneyDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reminds the customer of a contract of the part of its schedule that is due. It needs the network.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the reminder is sent.</returns>
    public Task RemindAsync(Guid contractId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Contracts[contractId].PaymentReminders.PostAsync(cancellationToken: cancellationToken);

    /// <summary>Confirms a recorded payment, whose money is now received.</summary>
    /// <param name="paymentId">The payment.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the payment is confirmed.</returns>
    public Task ConfirmPaymentAsync(Guid paymentId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Payments[paymentId].Confirm.PostAsync(cancellationToken: cancellationToken);
}
