using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Cancelling the booking of a driving lesson before it starts, with the reason. A student is told first whether it is
/// still free or what it costs by the rules of the school; the staff cancels at no cost to the student, who reads why.
/// Cancelling needs the network, since the slot becomes free for others.
/// </summary>
public sealed class CancelLessonViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The navigation parameter that carries the <see cref="CancelLessonRequest"/>.</summary>
    public const string LessonParameter = "lesson";

    private readonly PracticeBook _practice;
    private readonly TimeProvider _timeProvider;
    private CancelLessonRequest? _request;

    // Whether the rules of the school are read, without which the page cannot tell a student what cancelling costs.
    private bool _isCostKnown;

    /// <summary>Initializes a new instance of the <see cref="CancelLessonViewModel"/> class.</summary>
    /// <param name="practice">The practice, with the rules of the school.</param>
    /// <param name="timeProvider">The clock.</param>
    public CancelLessonViewModel(PracticeBook practice, TimeProvider timeProvider)
    {
        _practice = practice;
        _timeProvider = timeProvider;
        CancelCommand = new Command(async () => await CancelAsync(), () => !IsBusy);
        KeepCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
        SubmitText = AppTexts.Get("Lesson.CancelConfirm");
    }

    /// <summary>Gets when the lesson is.</summary>
    public string When
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets with whom the lesson is and how long until it starts.</summary>
    public string Details
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets what cancelling now costs, or <see langword="null"/> when it is free.</summary>
    public string? Cost
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(IsLate));
        }
    }

    /// <summary>Gets a value indicating whether cancelling costs something, which its button shows.</summary>
    public bool IsLate => Cost is not null;

    /// <summary>Gets what is said besides: until when it is free, or that the student is told.</summary>
    public string? Note
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what helps to write the reason, or <see langword="null"/>.</summary>
    public string? ReasonHint
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasReasonHint));
        }
    }

    /// <summary>Gets a value indicating whether there is a hint about the reason.</summary>
    public bool HasReasonHint => ReasonHint is not null;

    /// <summary>Gets or sets why the lesson is cancelled.</summary>
    public string Reason
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the text of the button that cancels, which names the cost.</summary>
    public string SubmitText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the lesson could not be cancelled, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the booking is being cancelled.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                CancelCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that cancels the booking.</summary>
    public Command CancelCommand { get; }

    /// <summary>Gets the command that leaves the booking as it is.</summary>
    public Command KeepCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(LessonParameter, out var value) || value is not CancelLessonRequest request)
            return;

        _request = request;
        When = LessonTexts.TimeOf(request.Start, request.End);
        Details = LessonTexts.DetailsOf(
            request.Student ?? request.Instructor,
            AppTexts.Format("CancelLesson.Until", TodayCards.DurationOf(request.Start - _timeProvider.GetUtcNow())));
        if (request.Student is not null)
            Note = AppTexts.Get("CancelLesson.StaffNote");
    }

    /// <summary>Reads the rules of the school and shows what cancelling costs a student.</summary>
    /// <returns>A task that completes when it is shown.</returns>
    public async Task LoadAsync()
    {
        if (_request is not { Student: null, ContractId: { } contractId } request)
        {
            _isCostKnown = true;

            return;
        }

        try
        {
            var practice = (await _practice.ReadAsync(contractId, CancellationToken.None)).Value;
            _isCostKnown = true;
            Message = null;
            var now = _timeProvider.GetUtcNow();
            if (PracticeTexts.FreeUntil(practice, request.Start) is not { } deadline)
                return;

            if (deadline > now)
            {
                Note = PracticeTexts.CancellationTerms(practice, request.Start, now);

                return;
            }

            var isCharged = practice.MissedLesson == MissedLessonConsequence.ChargeService;
            Cost = isCharged
                ? AppTexts.Format("CancelLesson.LateCharge", PracticeTexts.CostOf(practice))
                : AppTexts.Format("CancelLesson.LateBurn", TodayCards.DurationOf(request.End - request.Start));
            SubmitText = isCharged ? AppTexts.Get("CancelLesson.SubmitCharge") : AppTexts.Get("CancelLesson.SubmitBurn");
            ReasonHint = AppTexts.Get("CancelLesson.MayForgive");
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    private async Task CancelAsync()
    {
        if (_request is not { } request)
            return;

        if (string.IsNullOrWhiteSpace(Reason))
        {
            Message = AppTexts.Get("Lesson.CancelReason");

            return;
        }

        // The rules could not be read before: the student sees the cost first and then presses again.
        if (!_isCostKnown)
        {
            await LoadAsync();

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            await _practice.CancelAsync(request.SlotId, Reason.Trim(), CancellationToken.None);
            await Shell.Current.GoToAsync("..");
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
