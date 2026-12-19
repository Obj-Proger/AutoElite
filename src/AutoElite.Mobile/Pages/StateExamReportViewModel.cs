using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// An attempt at the exam in the traffic police: the part, how it went or that the student is booked, the day, the time of
/// a booked attempt, the score and the office. The student reports their own, which goes to their curator and counts once
/// the school confirms it; a manager records one that counts at once. Without a network the attempt waits on the device
/// and goes when the network returns.
/// </summary>
public sealed class StateExamReportViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="StateExamReportRequest"/>.</summary>
    public const string AttemptParameter = "attempt";

    private static readonly ExamKind[] _parts = [ExamKind.Theory, ExamKind.Practice];

    private static readonly StateExamOutcome[] _outcomes =
        [StateExamOutcome.Planned, StateExamOutcome.Passed, StateExamOutcome.Failed, StateExamOutcome.NoShow];

    private readonly StudentPathBook _paths;
    private readonly OfflineSynchronizer _synchronizer;

    // The identifier of the attempt, chosen once for the page, so that sending it again records it once.
    private readonly Guid _attemptId = Guid.CreateVersion7();

    private StateExamReportRequest? _request;

    /// <summary>Initializes a new instance of the <see cref="StateExamReportViewModel"/> class.</summary>
    /// <param name="paths">The ways of the students.</param>
    /// <param name="synchronizer">Sends the attempt, or keeps it on the device without a network.</param>
    /// <param name="timeProvider">The clock.</param>
    public StateExamReportViewModel(StudentPathBook paths, OfflineSynchronizer synchronizer, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _paths = paths;
        _synchronizer = synchronizer;
        Date = timeProvider.GetLocalNow().Date;
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
        Parts = [.. _parts.Select((part, index) => Choice(PathTexts.PartTitle(part), () => ChoosePart(index)))];
        Outcomes = [.. _outcomes.Select((outcome, index) => Choice(OutcomeChoice(outcome), () => ChooseOutcome(index)))];
        ChoosePart(0);
        ChooseOutcome(1);
    }

    /// <summary>Gets the parts of the exam as segments.</summary>
    public IReadOnlyList<ChoiceEntry> Parts { get; }

    /// <summary>Gets how the attempt went, or that it is booked, as segments.</summary>
    public IReadOnlyList<ChoiceEntry> Outcomes { get; }

    /// <summary>Gets or sets the day of the attempt.</summary>
    public DateTime Date
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets the time of a booked attempt.</summary>
    public TimeSpan Time
    {
        get;
        set => SetProperty(ref field, value);
    } = new(9, 0, 0);

    /// <summary>Gets or sets the penalty points of driving or the mistakes of theory, if known.</summary>
    public string Score
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the office of the traffic police.</summary>
    public string Office
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the attempt is booked, which asks for the time instead of the score.</summary>
    public bool IsPlanned
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasScore));
        }
    }

    /// <summary>Gets a value indicating whether the attempt was taken, which asks for the score.</summary>
    public bool HasScore => !IsPlanned && Outcome != StateExamOutcome.NoShow;

    /// <summary>Gets what the score means for the part chosen.</summary>
    public string ScoreLabel => Part == ExamKind.Practice ? AppTexts.Get("StateExamReport.Penalty") : AppTexts.Get("StateExamReport.Mistakes");

    /// <summary>Gets where the report goes and when it counts.</summary>
    public string Hint
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the attempt was not recorded, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what the button says.</summary>
    public string SaveText
    {
        get;
        private set => SetProperty(ref field, value);
    } = AppTexts.Get("StateExamReport.Save");

    /// <summary>Gets a value indicating whether the attempt is being sent.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that sends the attempt and closes the page.</summary>
    public Command SaveCommand { get; }

    private ExamKind Part => _parts[Math.Max(0, Parts.ToList().FindIndex(choice => choice.IsChosen))];

    private StateExamOutcome Outcome => _outcomes[Math.Max(0, Outcomes.ToList().FindIndex(choice => choice.IsChosen))];

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(AttemptParameter, out var value) || value is not StateExamReportRequest request)
            return;

        _request = request;
        ChoosePart(Math.Max(0, Array.IndexOf(_parts, request.Part)));
        Hint = !request.IsStudent
            ? AppTexts.Get("StateExamReport.HintStaff")
            : request.Curator is { } curator
                ? AppTexts.Format("StateExamReport.HintCurator", curator)
                : AppTexts.Get("StateExamReport.HintSchool");
        SaveText = request.IsStudent ? AppTexts.Get("StateExamReport.Send") : AppTexts.Get("StateExamReport.Save");
    }

    private static string OutcomeChoice(StateExamOutcome outcome) => outcome switch
    {
        StateExamOutcome.Planned => AppTexts.Get("StateExamReport.Planned"),
        StateExamOutcome.Passed => AppTexts.Get("StateExamReport.Passed"),
        StateExamOutcome.Failed => AppTexts.Get("StateExamReport.Failed"),
        _ => AppTexts.Get("StateExamReport.NoShow")
    };

    private static ChoiceEntry Choice(string name, Action choose) => new() { Name = name, ChooseCommand = new Command(choose) };

    private void Choose(IReadOnlyList<ChoiceEntry> choices, int index)
    {
        for (var i = 0; i < choices.Count; i++)
            choices[i].IsChosen = i == index;

        OnPropertyChanged(nameof(ScoreLabel));
    }

    private void ChoosePart(int index) => Choose(Parts, index);

    private void ChooseOutcome(int index)
    {
        Choose(Outcomes, index);
        IsPlanned = _outcomes[index] == StateExamOutcome.Planned;
        OnPropertyChanged(nameof(HasScore));
    }

    private async Task SaveAsync()
    {
        if (_request is not { } request)
            return;

        int? score = null;
        if (HasScore && !string.IsNullOrWhiteSpace(Score))
        {
            if (!int.TryParse(Score.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var value) || value < 0)
            {
                Message = AppTexts.Get("StateExamReport.WrongScore");

                return;
            }

            score = value;
        }

        IsBusy = true;
        Message = null;
        var attempt = new RecordStateExamAttempt(
            _attemptId,
            request.ContractId,
            Part,
            Outcome,
            DateOnly.FromDateTime(Date),
            IsPlanned ? TimeOnly.FromTimeSpan(Time) : null,
            score,
            string.IsNullOrWhiteSpace(Office) ? null : Office.Trim());
        try
        {
            await _paths.RecordAttemptAsync(attempt, CancellationToken.None);
            await Shell.Current.GoToAsync("..");
        }
        catch (ApiException exception) when (exception.ResponseStatusCode is >= 400 and < 500 and not (401 or 408 or 429))
        {
            // The school refused the attempt, and says why.
            Message = ProblemTexts.Of(exception);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The API could not be reached: the attempt waits on the device and goes when the network returns.
            var result = await _synchronizer.SubmitAsync(attempt, CancellationToken.None);
            await Shell.Current.DisplayAlertAsync(
                AppTexts.Get("StateExamReport.Title"),
                result.IsComplete ? AppTexts.Get("StateExamReport.Sent") : AppTexts.Get("StateExamReport.Queued"),
                AppTexts.Get("Common.Ok"));
            await Shell.Current.GoToAsync("..");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
