using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The way of a student on the cards of the app: the stage with how far along the way it is and what stands now, the
/// admission to the internal exam with its conditions, the attempts at the exam in the traffic police and the documents.
/// The student sees their own way and reports an attempt; a manager sees the way of their student with the actions on it.
/// </summary>
public sealed class StudentPathEntry
{
    /// <summary>Gets the title of the first card: «Мой путь» for the student, «Путь» for the staff.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the stage with its place on the way: «Сдаёт в ГИБДД · этап 6 из 7».</summary>
    public required string Stage { get; init; }

    /// <summary>Gets the tone of the stage.</summary>
    public required StatusTone StageTone { get; init; }

    /// <summary>Gets how far along the way the student is, from 0 to 1.</summary>
    public required double Progress { get; init; }

    /// <summary>Gets what stands now: «Теория сдана 15 янв · действует до 15 июл».</summary>
    public required string Summary { get; init; }

    /// <summary>Gets a value indicating whether the card of the admission shows: while the internal exam is ahead.</summary>
    public bool ShowsAdmission { get; init; }

    /// <summary>Gets whether the student is admitted: «Допущен», «Допущен вручную», «Не допущен · 2».</summary>
    public string? AdmissionBadge { get; init; }

    /// <summary>Gets the tone of <see cref="AdmissionBadge"/>.</summary>
    public StatusTone AdmissionTone { get; init; }

    /// <summary>Gets the conditions of the school with whether each is met.</summary>
    public IReadOnlyList<PathCheckEntry> Checks { get; init; } = [];

    /// <summary>Gets who admitted the student by hand and why, or <see langword="null"/>.</summary>
    public string? ManualAdmission { get; init; }

    /// <summary>Gets what the admission button says, or <see langword="null"/> when there is none.</summary>
    public string? AdmitText { get; init; }

    /// <summary>Gets the command that admits the student by hand or takes the admission back.</summary>
    public Command? AdmitCommand { get; init; }

    /// <summary>Gets a value indicating whether the card of the exam in the traffic police shows.</summary>
    public bool ShowsStateExam { get; init; }

    /// <summary>Gets the attempts at the exam in the traffic police, the earliest first.</summary>
    public IReadOnlyList<PathAttemptEntry> Attempts { get; init; } = [];

    /// <summary>Gets what the card of the exam says without attempts, or <see langword="null"/>.</summary>
    public string? StateExamNote { get; init; }

    /// <summary>Gets what the button of the exam says: «Отметить результат» or «Записать результат».</summary>
    public string? ReportText { get; init; }

    /// <summary>Gets the command that opens the page to report or record an attempt, or <see langword="null"/>.</summary>
    public Command? ReportCommand { get; init; }

    /// <summary>Gets the documents: the medical certificate and the certificate of the training.</summary>
    public IReadOnlyList<PathDocumentEntry> Documents { get; init; } = [];

    /// <summary>Gets a value indicating whether there are attempts to show.</summary>
    public bool HasAttempts => Attempts.Count > 0;

    /// <summary>Gets a value indicating whether there is a note under the attempts.</summary>
    public bool HasStateExamNote => StateExamNote is not null;

    /// <summary>Gets a value indicating whether the student was admitted by hand.</summary>
    public bool HasManualAdmission => ManualAdmission is not null;

    /// <summary>Gets a value indicating whether there is an admission button.</summary>
    public bool CanAdmit => AdmitCommand is not null;

    /// <summary>Gets a value indicating whether there is a button to report or record an attempt.</summary>
    public bool CanReport => ReportCommand is not null;

    /// <summary>Builds the cards of a way.</summary>
    /// <param name="path">The way, as the API gives it.</param>
    /// <param name="isStudent">Whether the student looks at their own way.</param>
    /// <param name="today">The current day.</param>
    /// <param name="actions">What the buttons do; an action left out has no button.</param>
    /// <returns>The cards.</returns>
    public static StudentPathEntry Of(StudentPathDetails path, bool isStudent, DateOnly today, PathActions actions)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(actions);

        var stage = path.Stage ?? StudentStage.Learning;
        var index = PathTexts.Steps.ToList().IndexOf(stage);
        var isActive = path.Status == ContractStatus.Active;
        var admission = path.Admission;
        var unmet = admission?.Checks?.Count(check => check.Met != true) ?? 0;
        var showsAdmission = isActive && stage is StudentStage.Learning or StudentStage.Admitted or StudentStage.InternalExam;
        var attempts = (path.StateExam?.Attempts ?? []).OfType<StateExamAttemptItem>().ToList();
        var mayReport = !isStudent || path.Rules?.StudentsMayReportStateExam == true;
        var opensStateExam = path.Certificate is not null && stage != StudentStage.Terminated;

        return new StudentPathEntry
        {
            Title = isStudent ? AppTexts.Get("Path.MyTitle") : AppTexts.Get("Path.Title"),
            Stage = index < 0
                ? PathTexts.StageName(stage)
                : AppTexts.Format("Path.StageOf", PathTexts.StageName(stage), index + 1, PathTexts.Steps.Count),
            StageTone = PathTexts.ToneOf(stage),
            Progress = index < 0 ? 0 : (index + 1d) / PathTexts.Steps.Count,
            Summary = SummaryOf(path, stage, today),
            ShowsAdmission = showsAdmission,
            AdmissionBadge = admission?.IsAdmitted == true
                ? admission.Manual is not null ? AppTexts.Get("Admission.ByHand") : AppTexts.Get("Admission.Admitted")
                : AppTexts.Format("Admission.NotAdmitted", unmet),
            AdmissionTone = admission?.IsAdmitted == true ? StatusTone.Success : StatusTone.Warning,
            Checks = [.. (admission?.Checks ?? []).OfType<AdmissionCheck>().Select(check => CheckOf(check, path, today))],
            ManualAdmission = admission?.Manual is { } manual
                ? AppTexts.Format(
                    "Admission.ManualLine",
                    LessonTexts.DetailsOf(
                        PathTexts.Short(manual.AdmittedAtUtc is { } at ? DateOnly.FromDateTime(at.ToLocalTime().DateTime) : null, today),
                        manual.AdmittedByName),
                    manual.Reason ?? string.Empty)
                : null,
            AdmitText = isStudent || !showsAdmission
                ? null
                : admission?.Manual is not null ? AppTexts.Get("Admission.Revoke")
                : admission?.IsAdmitted != true ? AppTexts.Get("Admission.Admit")
                : null,
            AdmitCommand = isStudent || !showsAdmission
                ? null
                : admission?.Manual is not null ? actions.Revoke
                : admission?.IsAdmitted != true ? actions.Admit
                : null,
            ShowsStateExam = opensStateExam || attempts.Count > 0
                || stage is StudentStage.Certified or StudentStage.StateExam or StudentStage.Licensed,
            Attempts = [.. attempts.Select(attempt => AttemptOf(attempt, isStudent, today, actions))],
            StateExamNote = attempts.Count > 0
                ? null
                : !mayReport ? AppTexts.Get("StateExam.SchoolRecords")
                : isStudent ? AppTexts.Get("StateExam.NoneStudent")
                : AppTexts.Get("StateExam.None"),
            ReportText = isStudent ? AppTexts.Get("StateExam.Report") : AppTexts.Get("StateExam.Record"),
            ReportCommand = mayReport && opensStateExam && stage != StudentStage.Licensed ? actions.Report : null,
            Documents = [MedicalOf(path, isStudent, today, actions), CertificateOf(path, stage, isStudent, today, actions)]
        };
    }

    // What stands now on the way, in one line.
    private static string SummaryOf(StudentPathDetails path, StudentStage stage, DateOnly today)
    {
        DateOnly? ReachedOn(StudentStage step) =>
            PathTexts.DayOf(path.Steps?.FirstOrDefault(item => item.Stage == step)?.ReachedOn);

        var exam = path.InternalExam;
        var stateExam = path.StateExam?.Progress;

        return stage switch
        {
            StudentStage.Terminated => AppTexts.Get("PathNow.Terminated"),
            StudentStage.Licensed => AppTexts.Format(
                "PathNow.Licensed", PathTexts.Short(PathTexts.DayOf(stateExam?.LicensedOn) ?? ReachedOn(stage), today)),
            StudentStage.StateExam or StudentStage.Certified when stateExam?.Theory?.PassedOn is { } passed => AppTexts.Format(
                "PathNow.TheoryValid",
                PathTexts.Short(PathTexts.DayOf(passed), today),
                PathTexts.Short(PathTexts.DayOf(stateExam.TheoryValidUntil), today)),
            StudentStage.StateExam when stateExam?.Theory?.PlannedOn is { } planned => AppTexts.Format(
                "PathNow.TheoryPlanned", PathTexts.Short(PathTexts.DayOf(planned), today)),
            StudentStage.StateExam or StudentStage.Certified when path.Certificate is { } certificate => AppTexts.Format(
                "PathNow.Certified", certificate.Number ?? string.Empty, PathTexts.Short(PathTexts.DayOf(certificate.IssuedOn), today)),
            StudentStage.InternalExamPassed => AppTexts.Format(
                "PathNow.InternalExamPassed",
                PathTexts.Short(PathTexts.DayOf(exam?.TheoryPassedOn), today),
                PathTexts.Short(PathTexts.DayOf(exam?.PracticePassedOn), today)),
            StudentStage.InternalExam => LessonTexts.DetailsOf(
                PartOf(exam, ExamKind.Theory, today), PartOf(exam, ExamKind.Practice, today)),
            StudentStage.Admitted => AppTexts.Format("PathNow.Admitted", PathTexts.Short(ReachedOn(stage), today)),
            _ => AppTexts.Format("PathNow.Learning", PathTexts.Short(ReachedOn(StudentStage.Learning), today))
        };
    }

    // «теория сдана 12 дек», «вождение не сдано 20 дек», «вождение ещё не сдавалось».
    private static string PartOf(InternalExamDetails? exam, ExamKind part, DateOnly today)
    {
        var passedOn = PathTexts.DayOf(part == ExamKind.Theory ? exam?.TheoryPassedOn : exam?.PracticePassedOn);
        if (passedOn is { } passed)
        {
            return part == ExamKind.Theory
                ? AppTexts.Format("PathPart.TheoryPassedOn", PathTexts.Short(passed, today))
                : AppTexts.Format("PathPart.PracticePassedOn", PathTexts.Short(passed, today));
        }

        var failed = PathTexts.DayOf(
            exam?.Results?.Where(result => result.Kind == part && result.Passed != true).Select(result => result.Date).LastOrDefault());
        if (failed is { } failedOn)
        {
            return part == ExamKind.Theory
                ? AppTexts.Format("PathPart.TheoryFailedOn", PathTexts.Short(failedOn, today))
                : AppTexts.Format("PathPart.PracticeFailedOn", PathTexts.Short(failedOn, today));
        }

        return part == ExamKind.Theory ? AppTexts.Get("PathPart.TheoryNotYet") : AppTexts.Get("PathPart.PracticeNotYet");
    }

    private static PathCheckEntry CheckOf(AdmissionCheck check, StudentPathDetails path, DateOnly today) => new()
    {
        IsMet = check.Met == true,
        Label = check.Criterion switch
        {
            AdmissionCriterion.Theory => AppTexts.Get("Admit.Theory"),
            AdmissionCriterion.PracticeHours => AppTexts.Get("Admit.Driving"),
            AdmissionCriterion.Payments => AppTexts.Get("Admit.Payments"),
            AdmissionCriterion.PracticeTests => AppTexts.Get("Admit.Tests"),
            _ => AppTexts.Get("Admit.Medical")
        },
        Value = check.Criterion switch
        {
            AdmissionCriterion.Theory => AppTexts.Format("Admit.Lessons", PathTexts.Whole(check.Actual), PathTexts.Whole(check.Required)),
            AdmissionCriterion.PracticeHours => AppTexts.Format("Admit.Hours", PathTexts.Hours(check.Actual), PathTexts.Hours(check.Required)),
            AdmissionCriterion.Payments => check.Met == true
                ? AppTexts.Get("Admit.NoDebt")
                : AppTexts.Format("Admit.Debt", ContractsViewModel.MoneyOf(check.Actual, path.Admission?.OverdueCurrency)),
            AdmissionCriterion.PracticeTests => AppTexts.Format("Admit.OfCount", PathTexts.Whole(check.Actual), PathTexts.Whole(check.Required)),
            _ => path.MedicalCertificate is { } certificate
                ? AppTexts.Format("Admit.Until", PathTexts.Short(PathTexts.DayOf(certificate.ValidUntil), today))
                : AppTexts.Get("Admit.None")
        }
    };

    private static PathAttemptEntry AttemptOf(StateExamAttemptItem attempt, bool isStudent, DateOnly today, PathActions actions)
    {
        var culture = CultureInfo.CurrentCulture;
        var day = PathTexts.Short(PathTexts.DayOf(attempt.TakenOn), today);
        var when = attempt.TakenAt is { } time
            ? string.Create(culture, $"{day}, {new TimeOnly(time.Hour, time.Minute).ToString("t", culture)}")
            : day;
        var score = attempt.Score is { } points
            ? attempt.Part == ExamKind.Practice ? AppTexts.Format("StateExam.Penalty", points) : AppTexts.Format("StateExam.Mistakes", points)
            : null;
        var number = attempt.Outcome == StateExamOutcome.Planned ? null : AppTexts.Format("StateExam.Number", attempt.Number ?? 1);
        var isPending = attempt.ReportedByStudent == true && attempt.IsConfirmed != true;

        return new PathAttemptEntry
        {
            Title = PathTexts.PartTitle(attempt.Part),
            Subtitle = LessonTexts.DetailsOf(when, number, score, attempt.Office),
            Outcome = PathTexts.OutcomeName(attempt.Outcome),
            OutcomeTone = PathTexts.ToneOf(attempt.Outcome),
            Note = isPending ? AppTexts.Get("StateExam.Pending") : null,
            ConfirmCommand = isPending && !isStudent && attempt.Id is { } attemptId && actions.Confirm is { } confirm
                ? new Command(async () => await confirm(attemptId))
                : null
        };
    }

    private static PathDocumentEntry MedicalOf(StudentPathDetails path, bool isStudent, DateOnly today, PathActions actions)
    {
        var certificate = path.MedicalCertificate;
        var reminder = Math.Max(path.Rules?.MedicalCertificateReminderDays ?? 30, 30);

        return new PathDocumentEntry
        {
            Title = AppTexts.Get("PathDocument.Medical"),
            Subtitle = certificate is null
                ? AppTexts.Get("PathDocument.NoMedical")
                : LessonTexts.DetailsOf(
                    AppTexts.Format("PathDocument.Number", certificate.Number ?? string.Empty),
                    AppTexts.Format("Admit.Until", PathTexts.Short(PathTexts.DayOf(certificate.ValidUntil), today))),
            Status = certificate?.DaysLeft switch
            {
                null => null,
                < 0 => AppTexts.Get("PathDocument.Expired"),
                { } left when left <= reminder => AppTexts.Get("PathDocument.Expiring"),
                _ => AppTexts.Get("PathDocument.Valid")
            },
            StatusTone = certificate?.DaysLeft switch
            {
                < 0 => StatusTone.Danger,
                { } left when left <= reminder => StatusTone.Warning,
                _ => StatusTone.Success
            },
            ActionText = isStudent || actions.Medical is null
                ? null
                : certificate is null ? AppTexts.Get("PathDocument.Record") : AppTexts.Get("PathDocument.Change"),
            Command = isStudent ? null : actions.Medical
        };
    }

    private static PathDocumentEntry CertificateOf(
        StudentPathDetails path, StudentStage stage, bool isStudent, DateOnly today, PathActions actions)
    {
        var certificate = path.Certificate;
        var canIssue = !isStudent && certificate is null && stage == StudentStage.InternalExamPassed && actions.Certificate is not null;

        return new PathDocumentEntry
        {
            Title = AppTexts.Get("PathDocument.Certificate"),
            Subtitle = certificate is not null
                ? LessonTexts.DetailsOf(
                    AppTexts.Format("PathDocument.Number", certificate.Number ?? string.Empty),
                    PathTexts.Short(PathTexts.DayOf(certificate.IssuedOn), today))
                : canIssue ? AppTexts.Get("PathDocument.CanIssue") : AppTexts.Get("PathDocument.AfterExam"),
            Status = certificate is not null ? AppTexts.Get("PathDocument.Issued") : null,
            StatusTone = StatusTone.Success,
            ActionText = canIssue ? AppTexts.Get("PathDocument.Issue") : null,
            Command = canIssue ? actions.Certificate : null
        };
    }
}

/// <summary>What the buttons on the way do; an action left out has no button.</summary>
public sealed class PathActions
{
    /// <summary>Gets the command that opens the page to report or record an attempt at the exam in the traffic police.</summary>
    public Command? Report { get; init; }

    /// <summary>Gets the command that admits the student by hand, with the reason.</summary>
    public Command? Admit { get; init; }

    /// <summary>Gets the command that takes back the admission by hand.</summary>
    public Command? Revoke { get; init; }

    /// <summary>Gets what confirms an attempt the student reported.</summary>
    public Func<Guid, Task>? Confirm { get; init; }

    /// <summary>Gets the command that opens the medical certificate of the student.</summary>
    public Command? Medical { get; init; }

    /// <summary>Gets the command that issues the certificate of the training.</summary>
    public Command? Certificate { get; init; }
}

/// <summary>A condition of the admission: «Вождение 56/56 ч» with whether it is met.</summary>
public sealed class PathCheckEntry
{
    /// <summary>Gets the condition.</summary>
    public required string Label { get; init; }

    /// <summary>Gets where the student stands on it.</summary>
    public required string Value { get; init; }

    /// <summary>Gets a value indicating whether the condition is met.</summary>
    public required bool IsMet { get; init; }

    /// <summary>Gets the icon of the condition.</summary>
    public string Icon => IsMet ? "check" : "x";

    /// <summary>Gets the tone of the condition.</summary>
    public StatusTone Tone => IsMet ? StatusTone.Success : StatusTone.Danger;
}

/// <summary>An attempt at the exam in the traffic police.</summary>
public sealed class PathAttemptEntry
{
    /// <summary>Gets the part: «Вождение».</summary>
    public required string Title { get; init; }

    /// <summary>Gets the day, the number of the attempt, the score and the office.</summary>
    public required string Subtitle { get; init; }

    /// <summary>Gets the outcome: «Сдано».</summary>
    public required string Outcome { get; init; }

    /// <summary>Gets the tone of the outcome.</summary>
    public required StatusTone OutcomeTone { get; init; }

    /// <summary>Gets that the student reported it and it waits for the school, or <see langword="null"/>.</summary>
    public string? Note { get; init; }

    /// <summary>Gets the command that confirms the attempt, for the staff.</summary>
    public Command? ConfirmCommand { get; init; }

    /// <summary>Gets a value indicating whether there is a note.</summary>
    public bool HasNote => Note is not null;

    /// <summary>Gets a value indicating whether the attempt can be confirmed.</summary>
    public bool CanConfirm => ConfirmCommand is not null;
}

/// <summary>A document of the way: the medical certificate or the certificate of the training.</summary>
public sealed class PathDocumentEntry
{
    /// <summary>Gets the document.</summary>
    public required string Title { get; init; }

    /// <summary>Gets its number and dates, or what is missing.</summary>
    public required string Subtitle { get; init; }

    /// <summary>Gets its state on a pill, or <see langword="null"/>.</summary>
    public string? Status { get; init; }

    /// <summary>Gets the tone of the state.</summary>
    public StatusTone StatusTone { get; init; }

    /// <summary>Gets what the action says, or <see langword="null"/>.</summary>
    public string? ActionText { get; init; }

    /// <summary>Gets the command of the action.</summary>
    public Command? Command { get; init; }

    /// <summary>Gets a value indicating whether the document has a state.</summary>
    public bool HasStatus => Status is not null;

    /// <summary>Gets a value indicating whether the document has an action.</summary>
    public bool HasAction => ActionText is not null && Command is not null;
}
