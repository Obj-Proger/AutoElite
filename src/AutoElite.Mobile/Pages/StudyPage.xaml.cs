using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The studies, a tab of the shell: for a student their practice tests, contracts and documents, for a theory
/// instructor the questions of the school for the tests.
/// </summary>
public partial class StudyPage : ContentPage
{
    private readonly UserSession _session;
    private readonly StudentContracts _contracts;
    private readonly StudentPathBook _paths;
    private readonly StudentTheory _theory;
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a new instance of the <see cref="StudyPage"/> class.</summary>
    /// <param name="session">The user, whose roles decide what the page offers.</param>
    /// <param name="contracts">The contracts of the student, with their progress.</param>
    /// <param name="paths">The way of the student to the licence.</param>
    /// <param name="theory">The theory programme of the student.</param>
    /// <param name="timeProvider">The clock.</param>
    public StudyPage(UserSession session, StudentContracts contracts, StudentPathBook paths, StudentTheory theory, TimeProvider timeProvider)
    {
        _session = session;
        _contracts = contracts;
        _paths = paths;
        _theory = theory;
        _timeProvider = timeProvider;
        InitializeComponent();
        BindingContext = this;
    }

    /// <summary>Gets a value indicating whether the user is a student.</summary>
    public bool IsStudent
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets a value indicating whether the user is a theory instructor.</summary>
    public bool IsTheoryInstructor
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets the progress of the active contract of a student, or <see langword="null"/>.</summary>
    public ContractFigures? Figures
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasFigures));
        }
    }

    /// <summary>Gets a value indicating whether the progress of a contract is shown.</summary>
    public bool HasFigures => Figures is not null;

    /// <summary>Gets the way of the student to the licence on their current contract, or <see langword="null"/>.</summary>
    public StudentPathEntry? Path
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasPath));
        }
    }

    /// <summary>Gets a value indicating whether the way of the student shows.</summary>
    public bool HasPath => Path is not null;

    /// <summary>Gets the academic hours of theory that count for the student, or the lessons attended without a programme.</summary>
    public string TheoryValue
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    } = string.Empty;

    /// <summary>Gets what the theory figure is out of.</summary>
    public string TheoryUnit
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    } = string.Empty;

    /// <summary>Gets the share of the programme that counts, from 0 to 1.</summary>
    public double TheoryProgress
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets the title of the programme, with the group of the student.</summary>
    public string ProgrammeTitle
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    } = string.Empty;

    /// <summary>Gets the academic hours that count out of those of the programme.</summary>
    public string ProgrammeCounted
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    } = string.Empty;

    /// <summary>Gets how far the group went, what the student attended and the debt.</summary>
    public string ProgrammeSummary
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    } = string.Empty;

    /// <summary>Gets the topics of the programme.</summary>
    public IReadOnlyList<TopicEntry> Topics
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasProgramme));
        }
    } = [];

    /// <summary>Gets a value indicating whether the programme shows.</summary>
    public bool HasProgramme => Topics.Count > 0;

    /// <summary>Gets the warning that the medical certificate of the student runs out or ran out, or <see langword="null"/>.</summary>
    public string? MedicalWarning
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets the command that opens the practice tests.</summary>
    public Command OpenTestsCommand { get; } = new(async () => await Routes.OpenAsync(Routes.Tests));

    /// <summary>Gets the command that opens the practice of the questions.</summary>
    public Command OpenPracticeCommand { get; } = new(async () => await Routes.OpenAsync(Routes.Practice));

    /// <summary>Gets the command that opens the contracts.</summary>
    public Command OpenContractsCommand { get; } = new(async () => await Routes.OpenAsync(Routes.Contracts));

    /// <summary>Gets the command that opens the documents of the student.</summary>
    public Command OpenDocumentsCommand { get; } = new(async () => await Routes.OpenAsync(Routes.Documents));

    /// <summary>Gets the command that opens the questions of the school.</summary>
    public Command OpenQuestionsCommand { get; } = new(async () => await Routes.OpenAsync(Routes.Questions));

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var roles = (await _session.GetProfileAsync(CancellationToken.None)).Value.Roles ?? [];
            IsStudent = roles.Contains(UserRole.Student);
            IsTheoryInstructor = roles.Contains(UserRole.TheoryInstructor);
            Figures = IsStudent ? await ReadFiguresAsync() : null;
            await ReadPathAsync();
            await ReadProgrammeAsync();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Without the profile the page offers what it offered before.
        }
    }

    // The progress of the active contract, from the API or the device.
    private async Task<ContractFigures?> ReadFiguresAsync()
    {
        try
        {
            var contracts = (await _contracts.ReadContractsAsync(CancellationToken.None)).Value;
            if (contracts.FirstOrDefault(contract => contract.Status == ContractStatus.Active) is not { Id: { } contractId })
                return null;

            return ContractFigures.Of((await _contracts.ReadDetailsAsync(contractId, CancellationToken.None)).Value);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    // The way of the current contract: the active one, else the latest one that was not terminated.
    private async Task ReadPathAsync()
    {
        if (!IsStudent)
        {
            Path = null;
            MedicalWarning = null;

            return;
        }

        try
        {
            var contracts = (await _contracts.ReadContractsAsync(CancellationToken.None)).Value;
            var contract = contracts.FirstOrDefault(item => item.Status == ContractStatus.Active)
                ?? contracts.FirstOrDefault(item => item.Status != ContractStatus.Terminated);
            if (contract is not { Id: { } contractId })
            {
                Path = null;
                MedicalWarning = null;

                return;
            }

            var path = (await _paths.ReadAsync(contractId, CancellationToken.None)).Value;
            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var part = path.StateExam?.Progress?.Theory?.PassedOn is null ? ExamKind.Theory : ExamKind.Practice;
            Path = StudentPathEntry.Of(
                path,
                isStudent: true,
                today,
                new PathActions { Report = new Command(async () => await ReportAsync(contractId, part)) });
            MedicalWarning = MedicalWarningOf(path, today);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Without the way the page shows the rest.
            Path = null;
        }
    }

    // The theory programme of the current contract, with the figure of its tile; without one the tile counts lessons.
    private async Task ReadProgrammeAsync()
    {
        TheoryValue = Figures?.TheoryAttended ?? string.Empty;
        TheoryUnit = AppTexts.Get("Today.Attended");
        TheoryProgress = 0;
        Topics = [];
        if (!IsStudent)
            return;

        try
        {
            var contracts = (await _contracts.ReadContractsAsync(CancellationToken.None)).Value;
            var contract = contracts.FirstOrDefault(item => item.Status == ContractStatus.Active)
                ?? contracts.FirstOrDefault(item => item.Status != ContractStatus.Terminated);
            if (contract is not { Id: { } contractId })
                return;

            var theory = (await _theory.ReadAsync(contractId, CancellationToken.None)).Value;
            if (theory.Topics is not { Count: > 0 } topics)
                return;

            var planned = theory.PlannedHours ?? 0;
            var counted = theory.CountedHours ?? 0;
            TheoryValue = counted.ToString(System.Globalization.CultureInfo.CurrentCulture);
            TheoryUnit = AppTexts.Format("MyTheory.OfHours", TheoryTexts.Hours(planned));
            TheoryProgress = planned == 0 ? 0 : Math.Clamp((double)counted / planned, 0, 1);
            ProgrammeTitle = theory.Group?.Name is { } group ? AppTexts.Format("MyTheory.ProgrammeGroup", group) : AppTexts.Get("MyTheory.Programme");
            ProgrammeCounted = AppTexts.Format("MyTheory.CountedOf", counted, TheoryTexts.Hours(planned));
            ProgrammeSummary = SummaryOf(theory);
            Topics =
            [
                .. topics.Where(topic => topic.TopicId is not null).Select(topic => new TopicEntry
                {
                    Icon = TheoryTexts.IconOf(topic),
                    Tone = TheoryTexts.ToneOf(topic),
                    Title = topic.Title ?? string.Empty,
                    Caption = TheoryTexts.CaptionOf(topic),
                    Badge = topic.State switch
                    {
                        TopicState.Missed => AppTexts.Get("MyTheory.DebtBadge"),
                        TopicState.Credited => AppTexts.Get("MyTheory.Counted"),
                        _ => null
                    },
                    BadgeTone = topic.State == TopicState.Missed ? StatusTone.Danger : StatusTone.Success,
                    Open = new Command(async () => await Routes.OpenAsync(
                        Routes.TheoryTopic,
                        new Dictionary<string, object>
                        {
                            [TopicViewModel.TopicParameter] = new TopicRequest(contractId, topic.TopicId!.Value, topic.Title ?? string.Empty)
                        }))
                })
            ];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Without the programme the tile counts the lessons attended.
        }
    }

    // How far the group went, what the student attended, what counted apart and the debt.
    private static string SummaryOf(StudentTheoryDetails theory)
    {
        var topics = theory.Topics ?? [];
        var attended = topics.Sum(topic => Math.Min(topic.Hours ?? 0, topic.AttendedHours ?? 0));
        var parts = new List<string>
        {
            AppTexts.Format("MyTheory.GroupHeld", TheoryTexts.Hours(topics.Sum(topic => topic.CoveredHours ?? 0))),
            AppTexts.Format("MyTheory.AttendedHours", TheoryTexts.Hours(attended))
        };
        if ((theory.CountedHours ?? 0) - attended is > 0 and var separately)
            parts.Add(AppTexts.Format("MyTheory.Separately", TheoryTexts.Hours(separately)));

        if (theory.MissedHours is > 0 and var debt)
            parts.Add(AppTexts.Format("MyTheory.Debt", TheoryTexts.Hours(debt)));

        if (theory.Group?.Format == GroupFormat.SelfStudy)
            parts.Add(AppTexts.Get("MyTheory.SelfStudyGroup"));

        return string.Join(" · ", parts);
    }

    // The student reports an attempt; the report goes to their curator, named on the page when known.
    private async Task ReportAsync(Guid contractId, ExamKind part)
    {
        string? curator = null;
        try
        {
            curator = (await _contracts.ReadCuratorAsync(CancellationToken.None)).Value.Curator?.FullName;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The page then says the report goes to the school.
        }

        await Routes.OpenAsync(
            Routes.StateExamReport,
            new Dictionary<string, object>
            {
                [StateExamReportViewModel.AttemptParameter] = new StateExamReportRequest(contractId, IsStudent: true, part, curator)
            });
    }

    // While the training goes on, the certificate that ran out, or runs out within the reminder of the school.
    private static string? MedicalWarningOf(StudentPathDetails path, DateOnly today)
    {
        if (path.Status != ContractStatus.Active || path.MedicalCertificate is not { DaysLeft: { } left } certificate)
            return null;

        var until = PathTexts.Short(PathTexts.DayOf(certificate.ValidUntil), today);
        if (left < 0)
            return AppTexts.Format("Medical.Expired", until);

        return left <= Math.Max(path.Rules?.MedicalCertificateReminderDays ?? 30, 30) ? AppTexts.Format("Medical.Expiring", until) : null;
    }
}
