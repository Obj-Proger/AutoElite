using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A window that opened for a student on the waiting list: when, with whom and where, for how long it is still held for
/// them, and booking it or turning it down. The home page and the page of booking show it.
/// </summary>
public sealed class OfferedWindow : ViewModel
{
    private readonly PracticeBook _practice;
    private readonly Guid _contractId;
    private readonly Guid _slotId;
    private readonly Func<Task> _answered;

    private OfferedWindow(PracticeBook practice, Guid contractId, Guid slotId, Func<Task> answered)
    {
        _practice = practice;
        _contractId = contractId;
        _slotId = slotId;
        _answered = answered;
        BookCommand = new Command(
            async () => await AnswerAsync(() => _practice.BookAsync(_slotId, _contractId, comment: null, CancellationToken.None)), () => !IsBusy);
        PassCommand = new Command(
            async () => await AnswerAsync(() => _practice.PassAsync(_contractId, CancellationToken.None)), () => !IsBusy);
    }

    /// <summary>Gets when the lesson would be.</summary>
    public required string When { get; init; }

    /// <summary>Gets with whom and where the lesson would be.</summary>
    public required string Details { get; init; }

    /// <summary>Gets for how long the window is still held.</summary>
    public required string Held { get; init; }

    /// <summary>Gets why the answer was not taken, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that books the window.</summary>
    public Command BookCommand { get; }

    /// <summary>Gets the command that turns the window down; the student stays on the waiting list.</summary>
    public Command PassCommand { get; }

    private bool IsBusy
    {
        get;
        set
        {
            field = value;
            BookCommand.ChangeCanExecute();
            PassCommand.ChangeCanExecute();
        }
    }

    /// <summary>Makes the card of the window held for the student of a contract.</summary>
    /// <param name="practice">The practice of the contract.</param>
    /// <param name="book">Books the window or turns it down.</param>
    /// <param name="now">The present moment.</param>
    /// <param name="answered">Reads the page again after an answer.</param>
    /// <returns>The card, or <see langword="null"/> when nothing is held for the student.</returns>
    public static OfferedWindow? Of(ContractPractice practice, PracticeBook book, DateTimeOffset now, Func<Task> answered)
    {
        ArgumentNullException.ThrowIfNull(practice);
        if (practice is not { ContractId: { } contractId, Waiting: { Offer: { Id: { } slotId, StartUtc: { } start } slot, OfferExpiresAtUtc: { } expires } }
            || expires <= now)
        {
            return null;
        }

        return new OfferedWindow(book, contractId, slotId, answered)
        {
            When = start.ToLocalTime().ToString("ddd d MMMM, HH:mm", CultureInfo.CurrentCulture),
            Details = LessonTexts.DetailsOf(PracticeTexts.ShortName(slot.InstructorName), slot.PlaceName),
            Held = AppTexts.Format("Offered.Held", AppCounts.Minutes(Math.Max(1, (int)Math.Ceiling((expires - now).TotalMinutes))))
        };
    }

    private async Task AnswerAsync(Func<Task> answer)
    {
        IsBusy = true;
        Message = null;
        try
        {
            await answer();
            await _answered();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
