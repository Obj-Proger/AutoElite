using System.Text.RegularExpressions;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A topic of the programme of a student: for a topic they missed, the ways to make it up the school allows (on one's own
/// with the materials and a test, with another group as a guest, with the instructor), then the materials once they are
/// open, the test on the topic and the student's lessons on it. A video, a link and a file open in another application.
/// Reading works offline; the rest needs the network.
/// </summary>
public sealed partial class TopicViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="TopicRequest"/>.</summary>
    public const string TopicParameter = "topic";

    private readonly StudentTheory _theory;
    private readonly DocumentFiles _files;
    private TopicRequest? _request;

    /// <summary>Initializes a new instance of the <see cref="TopicViewModel"/> class.</summary>
    /// <param name="theory">The theory of the student.</param>
    /// <param name="files">Opens the files of the materials.</param>
    public TopicViewModel(StudentTheory theory, DocumentFiles files)
    {
        _theory = theory;
        _files = files;
        StartCommand = new Command(async () => await StartAsync(), () => !IsBusy);
        StudiedCommand = new Command(async () => await RunAsync(request => _theory.MarkStudiedAsync(request.ContractId, request.TopicId, CancellationToken.None)), () => !IsBusy);
    }

    /// <summary>Gets the title of the topic.</summary>
    public string Title
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets where the student stands on the topic.</summary>
    public string State
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the tone of where the student stands.</summary>
    public StatusTone StateTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the length of the topic and what the student attended of it.</summary>
    public string Facts
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the student missed the topic, which shows the ways to make it up.</summary>
    public bool IsMissed
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the school allows a way to make the topic up.</summary>
    public bool HasWays
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNoWays));
        }
    }

    /// <summary>Gets a value indicating whether the school allows no way to make the topic up.</summary>
    public bool HasNoWays => !HasWays;

    /// <summary>Gets a value indicating whether the school allows making the topic up on one's own.</summary>
    public bool OffersSelfStudy
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what studying on one's own takes: the materials and the test.</summary>
    public string SelfStudyText
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the student starts a test to make the topic up on their own.</summary>
    public bool CanStartSelfStudy
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the student marks the topic studied, as it has no test.</summary>
    public bool CanMarkStudied
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the school allows coming with another group.</summary>
    public bool OffersGroup
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the lessons of other groups on the topic the student may come to.</summary>
    public IReadOnlyList<GuestLessonEntry> GuestLessons
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNoGuestLessons));
        }
    } = [];

    /// <summary>Gets a value indicating whether no lesson of another group is in the schedule.</summary>
    public bool HasNoGuestLessons => OffersGroup && GuestLessons.Count == 0;

    /// <summary>Gets a value indicating whether the school allows making the topic up with the instructor.</summary>
    public bool OffersIndividual
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the description of the topic, if any.</summary>
    public string? Description
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasDescription));
        }
    }

    /// <summary>Gets a value indicating whether the topic has a description.</summary>
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    /// <summary>Gets the materials of the topic.</summary>
    public IReadOnlyList<MaterialEntry> Materials
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNoMaterials));
        }
    } = [];

    /// <summary>Gets why the topic shows no materials, or <see langword="null"/>.</summary>
    public string? NoMaterials
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the topic shows no materials.</summary>
    public bool HasNoMaterials => Materials.Count == 0;

    /// <summary>Gets a value indicating whether the student may take the test on the topic.</summary>
    public bool HasTest
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets how many questions the test has, how many right answers it needs and the last try.</summary>
    public string TestText
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the lessons of the student on the topic.</summary>
    public IReadOnlyList<TopicLessonEntry> Lessons
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasLessons));
        }
    } = [];

    /// <summary>Gets a value indicating whether the student has lessons on the topic.</summary>
    public bool HasLessons => Lessons.Count > 0;

    /// <summary>Gets that the topic is from the device or could not be done, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether something is being done.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                StartCommand.ChangeCanExecute();
                StudiedCommand.ChangeCanExecute();
            }
        }
    }

    /// <summary>Gets the command that opens the test on the topic.</summary>
    public Command StartCommand { get; }

    /// <summary>Gets the command that marks a topic with no test studied.</summary>
    public Command StudiedCommand { get; }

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

    /// <summary>Reads the topic.</summary>
    /// <returns>A task that completes when the page shows it.</returns>
    public async Task LoadAsync()
    {
        if (_request is not { } request)
            return;

        try
        {
            var topic = await _theory.ReadTopicAsync(request.ContractId, request.TopicId, CancellationToken.None);
            Show(topic.Value);
            Message = topic.IsFromCache ? AppTexts.Get("MyTheory.FromDevice") : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = AppTexts.Get("MyTheory.TopicFailed");
        }
    }

    private void Show(StudentTopicDetails details)
    {
        var topic = details.Topic ?? new ProgrammeTopicItem();
        var ways = details.MakeUp ?? new MakeUpWays();
        var materials = (details.Materials ?? []).OrderBy(material => material.Position).ToList();
        var questions = details.QuestionCount ?? 0;
        var needed = TheoryTexts.Needed(questions, ways.PassPercent);

        Title = topic.Title ?? Title;
        State = TheoryTexts.StateName(topic.State);
        StateTone = TheoryTexts.ToneOf(topic);
        Facts = LessonTexts.DetailsOf(
            TheoryTexts.Hours(topic.Hours),
            AppTexts.Format("MyTheory.AttendedOf", topic.AttendedHours ?? 0, topic.Hours ?? 0),
            topic.Credit is { } credit ? AppTexts.Format("MyTheory.StateCredited", TheoryTexts.CreditName(credit)) : null);

        IsMissed = topic.State == TopicState.Missed;
        OffersSelfStudy = ways.SelfStudy == true;
        OffersGroup = ways.Group == true;
        OffersIndividual = ways.Individual == true;
        HasWays = OffersSelfStudy || OffersGroup || OffersIndividual;
        SelfStudyText = (materials.Count, questions) switch
        {
            (0, > 0) => AppTexts.Format("MyTheory.WaySelfTestOnly", questions, needed),
            (_, > 0) => AppTexts.Format("MyTheory.WaySelfHint", AppTexts.Format("MyTheory.MaterialCount", materials.Count), questions, needed),
            _ => AppTexts.Format("MyTheory.WaySelfNoTest", AppTexts.Format("MyTheory.MaterialCount", materials.Count))
        };
        CanStartSelfStudy = details.CanSelfStudy == true && questions > 0;
        CanMarkStudied = details.CanSelfStudy == true && questions == 0;
        GuestLessons = [.. (details.GuestLessons ?? []).Select(GuestOf).OfType<GuestLessonEntry>()];
        OnPropertyChanged(nameof(HasNoGuestLessons));

        Description = details.Description;
        Materials = [.. materials.Select(MaterialOf)];
        NoMaterials = Materials.Count > 0 ? null
            : topic.MaterialsOpen == true ? AppTexts.Get("MyTheory.NoMaterials") : AppTexts.Get("MyTheory.MaterialsLater");
        HasTest = details.CanSelfStudy == true && questions > 0;
        TestText = details.LastCheck is { SubmittedAtUtc: not null, Passed: false } last
            ? LessonTexts.DetailsOf(
                AppTexts.Format("MyTheory.TestCaption", questions, needed),
                AppTexts.Format("MyTheory.LastTestResult", last.CorrectCount, last.QuestionCount))
            : AppTexts.Format("MyTheory.TestCaption", questions, needed);
        Lessons = [.. (details.Lessons ?? []).OrderBy(lesson => lesson.StartUtc).Select(LessonOf).OfType<TopicLessonEntry>()];
    }

    private GuestLessonEntry? GuestOf(GuestLessonOption option)
    {
        if (option.Lesson is not { LessonId: { } lessonId, StartUtc: { } start, EndUtc: { } end } lesson)
            return null;

        var registered = option.Registered == true;

        return new GuestLessonEntry
        {
            Details = LessonTexts.DetailsOf(
                lesson.GroupName,
                LessonTexts.TimeOf(start, end),
                lesson.Format == LessonFormat.Online ? AppTexts.Get("MyTheory.Online") : lesson.ClassroomName,
                AppTexts.Format("MyTheory.FreeSeats", option.FreeSeats ?? 0)),
            IsRegistered = registered,
            Action = registered ? AppTexts.Get("MyTheory.GiveUp") : AppTexts.Get("MyTheory.SignUp"),
            Command = new Command(
                async () => await RunAsync(request => registered
                    ? _theory.LeaveAsGuestAsync(request.ContractId, lessonId, CancellationToken.None)
                    : _theory.JoinAsGuestAsync(request.ContractId, lessonId, CancellationToken.None)),
                () => registered || option.FreeSeats is not <= 0)
        };
    }

    private MaterialEntry MaterialOf(TopicMaterialItem material)
    {
        var entry = new MaterialEntry
        {
            Icon = TheoryTexts.KindIcon(material.Kind),
            Title = material.Title ?? string.Empty,
            Caption = TheoryTexts.MaterialCaption(material),
            Body = material.Kind == MaterialKind.Article ? PlainText(material.Body) : null
        };
        entry.Open = new Command(async () => await OpenAsync(material, entry));

        return entry;
    }

    private static TopicLessonEntry? LessonOf(ProgrammeLessonItem lesson)
    {
        if (lesson is not { StartUtc: { } start, EndUtc: { } end })
            return null;

        var link = lesson.JoinUrl;

        return new TopicLessonEntry
        {
            Time = LessonTexts.TimeOf(start, end),
            Details = LessonTexts.DetailsOf(
                TheoryTexts.Parts(lesson.Parts),
                lesson.IsGuest == true ? AppTexts.Format("MyTheory.AsGuest", lesson.GroupName) : null,
                lesson.Status == TheoryLessonStatus.Cancelled ? AppTexts.Get("Lesson.Cancelled") : null),
            Mark = lesson.IsPresent switch
            {
                true => AppTexts.Get("Lesson.Attended"),
                false => AppTexts.Get("Lesson.Absent"),
                _ => null
            },
            MarkTone = lesson.IsPresent == true ? StatusTone.Success : StatusTone.Danger,
            Join = lesson.IsPresent is null && !string.IsNullOrWhiteSpace(link) && Uri.TryCreate(link, UriKind.Absolute, out var uri)
                ? new Command(async () => await Browser.Default.OpenAsync(uri, BrowserLaunchMode.External))
                : null
        };
    }

    private async Task OpenAsync(TopicMaterialItem material, MaterialEntry entry)
    {
        switch (material.Kind)
        {
            case MaterialKind.Article:
                entry.IsExpanded = !entry.IsExpanded;
                break;
            case MaterialKind.File when material.DocumentId is { } documentId:
                IsBusy = true;
                try
                {
                    await _files.OpenAsync(documentId, material.FileName ?? material.Title ?? "file", CancellationToken.None);
                }
                catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
                {
                    Message = ProblemTexts.Of(exception);
                }
                finally
                {
                    IsBusy = false;
                }

                break;
            default:
                if (Uri.TryCreate(material.Url, UriKind.Absolute, out var link))
                    await Browser.Default.OpenAsync(link, BrowserLaunchMode.External);

                break;
        }
    }

    private async Task StartAsync()
    {
        if (_request is { } request)
            await Routes.OpenAsync(Routes.TopicCheck, new Dictionary<string, object> { [TopicCheckViewModel.TopicParameter] = request });
    }

    private async Task RunAsync(Func<TopicRequest, Task> action)
    {
        if (_request is not { } request)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            await action(request);
            await LoadAsync();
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

    // The text of an article without its marks: headings and items of lists stay on lines of their own.
    private static string PlainText(string? body) =>
        Emphasis().Replace(Heading().Replace(Item().Replace(body ?? string.Empty, "• "), string.Empty), "$1").Trim();

    [GeneratedRegex(@"^\s*-\s+", RegexOptions.Multiline)]
    private static partial Regex Item();

    [GeneratedRegex(@"^\s*#{1,3}\s+", RegexOptions.Multiline)]
    private static partial Regex Heading();

    [GeneratedRegex(@"\*{1,2}([^*]+)\*{1,2}")]
    private static partial Regex Emphasis();
}
