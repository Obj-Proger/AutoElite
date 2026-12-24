using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The test on a topic a student makes up on their own: the questions one by one, each answered by tapping an option,
/// then the outcome, which counts the topic once enough answers are right. It needs the network.
/// </summary>
public sealed class TopicCheckViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="TopicRequest"/>.</summary>
    public const string TopicParameter = "topic";

    private readonly StudentTheory _theory;
    private readonly PracticeTests _tests;
    private readonly Dictionary<Guid, Guid> _answers = [];
    private TopicRequest? _request;
    private TopicCheckDetails? _check;
    private int _index;

    /// <summary>Initializes a new instance of the <see cref="TopicCheckViewModel"/> class.</summary>
    /// <param name="theory">The theory of the student.</param>
    /// <param name="tests">Reads the pictures of the questions.</param>
    public TopicCheckViewModel(StudentTheory theory, PracticeTests tests)
    {
        _theory = theory;
        _tests = tests;
        BackCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
    }

    /// <summary>Gets the title of the topic.</summary>
    public string Title
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the number of the question and how many right answers pass.</summary>
    public string Progress
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the share of the questions answered, from 0 to 1.</summary>
    public double QuestionProgress
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the text of the question.</summary>
    public string Question
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the illustration of the question, if any.</summary>
    public byte[]? Image
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the options of the question, each answering it.</summary>
    public IReadOnlyList<EntryAction> Options
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets a value indicating whether a question is being answered.</summary>
    public bool IsInProgress
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the test is over.</summary>
    public bool IsFinished
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the test was passed.</summary>
    public bool IsPassed
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the outcome: passed or not.</summary>
    public string Outcome
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the right answers out of the questions and what follows.</summary>
    public string Score
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets why the test could not start or be checked, or <see langword="null"/>.</summary>
    public string? Error
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that goes back to the topic.</summary>
    public Command BackCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(TopicParameter, out var value) && value is TopicRequest request)
        {
            _request = request;
            Title = request.Title;
        }
    }

    /// <summary>Starts the test, once.</summary>
    /// <returns>A task that completes when the first question shows.</returns>
    public async Task StartAsync()
    {
        if (_request is not { } request || _check is not null)
            return;

        try
        {
            _check = await _theory.StartCheckAsync(request.ContractId, request.TopicId, CancellationToken.None);
            _index = 0;
            _answers.Clear();
            IsInProgress = true;
            await ShowAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Error = ProblemTexts.Of(exception);
        }
    }

    private List<TopicCheckQuestion> Questions => _check?.Questions ?? [];

    private async Task ShowAsync()
    {
        var question = Questions[_index];
        var count = Questions.Count;
        Progress = AppTexts.Format(
            "MyTheory.QuestionOf", _index + 1, count, TheoryTexts.Needed(count, _check?.PassPercent));
        QuestionProgress = (double)_index / count;
        Question = question.Text ?? string.Empty;
        Options =
        [
            .. (question.Options ?? []).Select(option => new EntryAction(
                option.Text ?? string.Empty, new Command(async () => await AnswerAsync(question, option))))
        ];
        Image = null;
        if (question.ImageDocumentId is { } imageId)
        {
            try
            {
                Image = await _tests.ReadImageAsync(imageId, CancellationToken.None);
            }
            catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
            {
                // The question reads without its picture.
            }
        }
    }

    private async Task AnswerAsync(TopicCheckQuestion question, SessionOptionItem option)
    {
        if (!IsInProgress || question.QuestionId is not { } questionId || option.OptionId is not { } optionId)
            return;

        _answers[questionId] = optionId;
        if (_index + 1 < Questions.Count)
        {
            _index++;
            await ShowAsync();

            return;
        }

        IsInProgress = false;
        try
        {
            var result = await _theory.SubmitCheckAsync(_check!.CheckId!.Value, _answers, CancellationToken.None);
            IsPassed = result.Passed == true;
            Outcome = IsPassed ? AppTexts.Get("MyTheory.TestPassed") : AppTexts.Get("MyTheory.TestFailed");
            Score = IsPassed
                ? AppTexts.Format("MyTheory.PassedScore", result.CorrectCount, result.QuestionCount)
                : AppTexts.Format("MyTheory.FailedScore", result.CorrectCount, result.QuestionCount);
            IsFinished = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Error = ProblemTexts.Of(exception);
        }
    }
}
