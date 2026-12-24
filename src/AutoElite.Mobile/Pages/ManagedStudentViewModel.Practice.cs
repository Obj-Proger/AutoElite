using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The driving of the student on their card: the hours, the instructor, whom the office changes, the lessons that cost
/// the student something, which it gives back with a reason, and what the student waits for.
/// </summary>
public sealed partial class ManagedStudentViewModel
{
    private const int MaxReasonLength = 500;

    /// <summary>Gets the driving of the active contract, or <see langword="null"/> without one.</summary>
    public PracticeCard? Practice
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasPractice));
        }
    }

    /// <summary>Gets a value indicating whether the driving of the student is shown.</summary>
    public bool HasPractice => Practice is not null;

    // The driving of the active contract; without a contract, or never read on this device, the card is left out.
    private async Task ReadPracticeAsync(StudentCard student)
    {
        var contract = (student.Contracts ?? []).Select(item => item?.Contract).OfType<ContractDetails>()
            .FirstOrDefault(item => item.Status == ContractStatus.Active);
        if (contract is not { Id: { } contractId })
        {
            Practice = null;

            return;
        }

        try
        {
            var practice = (await _practice.ReadAsync(contractId, CancellationToken.None)).Value;
            var lessons = (await _practice.ReadLessonsAsync(contractId, CancellationToken.None)).Value;
            var canManage = await _session.HoldsAsync(Permission.ManageDrivingBookings, CancellationToken.None);
            Practice = PracticeCard.Of(
                practice,
                lessons,
                _timeProvider.GetUtcNow(),
                canManage ? new Command(async () => await ChooseInstructorAsync(contractId)) : null,
                canManage ? ForgiveAsync : null);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Practice = null;
        }
    }

    private static Task ChooseInstructorAsync(Guid contractId) => Routes.OpenAsync(
        Routes.ChooseInstructor,
        new Dictionary<string, object> { [ChooseInstructorViewModel.ContractParameter] = new ContractPracticeRequest(contractId) });

    // Gives back the hours or the service of a missed lesson; the student is told, with the reason.
    private async Task ForgiveAsync(StudentDrivingLessonItem lesson)
    {
        if (lesson is not { Slot.Id: { } slotId, Booking: { Id: { } bookingId } booking })
            return;

        var reason = await Shell.Current.DisplayPromptAsync(
            AppTexts.Get("Missed.ForgiveTitle"),
            AppTexts.Format(
                "Missed.ForgiveText",
                lesson.Slot.StartUtc?.ToLocalTime().ToString("d MMMM, HH:mm", CultureInfo.CurrentCulture),
                PracticeTexts.ConsequenceOf(booking)),
            AppTexts.Get("Missed.ForgiveConfirm"),
            AppTexts.Get("Common.Cancel"),
            AppTexts.Get("CancelLesson.Reason"),
            maxLength: MaxReasonLength);
        if (reason is null)
            return;

        if (string.IsNullOrWhiteSpace(reason))
        {
            Notice = AppTexts.Get("Missed.MissingReason");

            return;
        }

        await RunAsync(() => _practice.ForgiveAsync(slotId, bookingId, reason.Trim(), CancellationToken.None));
    }
}
