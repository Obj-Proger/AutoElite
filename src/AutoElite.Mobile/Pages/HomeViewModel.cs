using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Realtime;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Today, the first tab of the signed-in user: the lesson going on or the next one in a highlighted card, with what the
/// user can do with it; the figures of their role (the window held for a student, their practice, skills and debt, the lessons of the day
/// and the free slots of an instructor, the leads of a manager); the tasks of the staff, and for the office the payments
/// that wait for their money, the students who owe money and the summary of the school; the next lessons as rows
/// (HomeViewModel.Lessons.cs); and whether the data is from the device, with the actions that wait to be sent and those
/// the school did not accept. The bell above the tabs counts the notifications; the other sections are tabs.
/// </summary>
public sealed partial class HomeViewModel : ViewModel
{
    private readonly UserSession _session;
    private readonly StudentSchedule _schedule;
    private readonly InstructorSchedule _instructorSchedule;
    private readonly RealtimeConnection _realtime;
    private readonly OfflineQueue _queue;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly TimeProvider _timeProvider;
    private readonly LessonEntries _entries;
    private readonly StaffTasks _tasks;
    private readonly LeadBook _leads;
    private readonly StudentContracts _contracts;
    private readonly StudentTheory _theory;
    private readonly PracticeBook _practice;
    private readonly OfficeMoney _money;
    private readonly FleetBook _fleet;
    private readonly LessonReplacements _replacements;
    private readonly PushRegistration _push;
    private readonly Chats _chats;
    private ScheduleEntry? _driving;
    private List<Guid> _toPrepare = [];
    private bool _isRead;

    /// <summary>Initializes a new instance of the <see cref="HomeViewModel"/> class.</summary>
    /// <param name="session">The user of the application.</param>
    /// <param name="schedule">The lessons of the student.</param>
    /// <param name="instructorSchedule">The lessons of the instructor.</param>
    /// <param name="realtime">The connection to the hub of the API, started when the page appears.</param>
    /// <param name="queue">The actions that wait to be sent.</param>
    /// <param name="synchronizer">Sends the actions.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="entries">Makes the cards of the lessons, with what the user can do with them.</param>
    /// <param name="tasks">The tasks the school gives a member of its staff.</param>
    /// <param name="leads">The leads of the school, for a manager.</param>
    /// <param name="contracts">The contracts of a student, for their hours and debt.</param>
    /// <param name="theory">The theory of a student, for the topics missed.</param>
    /// <param name="practice">The driving practice: the hours, the skills and the window held for a student.</param>
    /// <param name="money">The payments and debts the office follows.</param>
    /// <param name="push">The push notifications of the device, registered once the user is signed in.</param>
    /// <param name="chats">The chats, for the office chat of a student with their manager.</param>
    /// <param name="fleet">The cars of the school.</param>
    /// <param name="replacements">The lessons to move.</param>
    public HomeViewModel(
        UserSession session,
        StudentSchedule schedule,
        InstructorSchedule instructorSchedule,
        RealtimeConnection realtime,
        OfflineQueue queue,
        OfflineSynchronizer synchronizer,
        TimeProvider timeProvider,
        LessonEntries entries,
        StaffTasks tasks,
        LeadBook leads,
        StudentContracts contracts,
        StudentTheory theory,
        PracticeBook practice,
        OfficeMoney money,
        PushRegistration push,
        Chats chats,
        FleetBook fleet,
        LessonReplacements replacements)
    {
        _session = session;
        _schedule = schedule;
        _instructorSchedule = instructorSchedule;
        _realtime = realtime;
        _queue = queue;
        _synchronizer = synchronizer;
        _timeProvider = timeProvider;
        _entries = entries;
        _entries.Changed = LoadAsync;
        _tasks = tasks;
        _leads = leads;
        _contracts = contracts;
        _theory = theory;
        _practice = practice;
        _money = money;
        _push = push;
        _chats = chats;
        _fleet = fleet;
        _replacements = replacements;
        OpenTasksCommand = new Command(async () => await Routes.OpenAsync(Routes.Tasks));
        OpenVehiclesCommand = new Command(async () => await OpenVehiclesAsync());
        OpenToMoveCommand = new Command(async () => await Routes.OpenAsync(Routes.LessonsToMove));
        OpenLeadsCommand = new Command(async () => await Routes.GoToAsync(Routes.Leads));
        OpenWaitingCommand = new Command(async () => await Routes.OpenAsync(Routes.Money));
        OpenSummaryCommand = new Command(async () => await Routes.OpenAsync(Routes.Summary));
        OpenDebtsCommand = new Command(async () => await Routes.OpenAsync(
            Routes.Money, new Dictionary<string, object> { [MoneyViewModel.ViewParameter] = MoneyViewModel.DebtsView }));
        RefreshCommand = new Command(async () => await RefreshAsync());
        DismissRefusalsCommand = new Command(async () => await DismissRefusalsAsync());
        BookCommand = new Command(async () => await Routes.OpenAsync(Routes.Booking));
        OpenScheduleCommand = new Command(async () => await Routes.GoToAsync(Routes.Schedule));
        OpenContractsCommand = new Command(async () => await Routes.OpenAsync(Routes.Contracts));
        OpenDrivingCommand = new Command(async () =>
        {
            if (_driving is { } lesson)
                await TodayCards.OpenAsync(lesson);
        });
        OpenPlaceCommand = new Command(async () => await TodayCards.OpenPlaceAsync(_driving?.MapLink, _driving?.Address));
        OpenStudyCommand = new Command(async () => await Routes.GoToAsync(Routes.Study));
        WriteToCuratorCommand = new Command(async () => await WriteToCuratorAsync(), () => HasCurator);
        CallCuratorCommand = new Command(async () => await CallCuratorAsync(), () => _curatorPhone is not null);
    }

    /// <summary>Gets whether the data is from the device and how many actions wait to be sent, or <see langword="null"/>.</summary>
    public string? Status
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasStatus));
        }
    }

    /// <summary>Gets a value indicating whether there is a status to show.</summary>
    public bool HasStatus => Status is not null;

    /// <summary>Gets a value indicating whether the user is a student, who sees their lessons and books driving ones.</summary>
    public bool IsStudent
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnRolesChanged();
        }
    }

    /// <summary>Gets a value indicating whether the user is a driving instructor, who sees their practice slots.</summary>
    public bool IsDrivingInstructor
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnRolesChanged();
        }
    }

    /// <summary>Gets a value indicating whether the user is a theory instructor, who marks attendance at their lessons.</summary>
    public bool IsTheoryInstructor
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnRolesChanged();
        }
    }

    /// <summary>Gets a value indicating whether the page shows lessons, which it does for every user of the application.</summary>
    public bool ShowsLessons => IsStudent || IsDrivingInstructor || IsTheoryInstructor;

    /// <summary>Gets the lessons of the user, the earliest first.</summary>
    public IReadOnlyList<ScheduleEntry> Lessons
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNoLessons));
        }
    } = [];

    /// <summary>Gets a value indicating whether the user has no lessons ahead, once they are read.</summary>
    public bool HasNoLessons => _isRead && ShowsLessons && Lessons.Count == 0;

    /// <summary>Gets the lesson going on or the next one, or <see langword="null"/> when there is none.</summary>
    public NextLessonCard? Next
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNext));
        }
    }

    /// <summary>Gets a value indicating whether there is a lesson going on or ahead.</summary>
    public bool HasNext => Next is not null;

    /// <summary>Gets the lessons after the next one, a few of them; the schedule has the rest.</summary>
    public IReadOnlyList<LessonRow> Rows
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasRows));
        }
    } = [];

    /// <summary>Gets a value indicating whether there are lessons after the next one.</summary>
    public bool HasRows => Rows.Count > 0;

    /// <summary>Gets the command of an empty schedule: booking a driving lesson for a student, nothing for others.</summary>
    public Command? EmptyCommand => IsStudent ? BookCommand : null;

    /// <summary>Gets a value indicating whether the user is an instructor, who sees the lessons of the day.</summary>
    public bool IsInstructor => IsDrivingInstructor || IsTheoryInstructor;

    /// <summary>Gets how many lessons of the day are held.</summary>
    public string LessonsHeld
    {
        get;
        private set => SetProperty(ref field, value);
    } = "0";

    /// <summary>Gets how many lessons the day has, after the number held.</summary>
    public string LessonsOfDay
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the part of the lessons of the day that is held, from 0 to 1.</summary>
    public double DayProgress
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets how many free slots of a driving instructor wait for a booking in the next seven days.</summary>
    public string FreeSlots
    {
        get;
        private set => SetProperty(ref field, value);
    } = "0";

    /// <summary>Gets the window held for a student on the waiting list, or <see langword="null"/>.</summary>
    public OfferedWindow? Offered
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasOffered));
        }
    }

    /// <summary>Gets a value indicating whether a window is held for the student.</summary>
    public bool HasOffered => Offered is not null;

    /// <summary>Gets a value indicating whether a student has a driving lesson ahead other than the one in the highlighted card.</summary>
    public bool HasDriving
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasDrivingPlace));
        }
    }

    /// <summary>Gets when the next driving lesson of a student starts.</summary>
    public string DrivingWhen
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the vehicle, the instructor and the place of the next driving lesson.</summary>
    public string DrivingWith
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the place of the next driving lesson, or <see langword="null"/>.</summary>
    public string? DrivingPlace
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasDrivingPlace));
        }
    }

    /// <summary>Gets a value indicating whether the place of the driving lesson is shown, with the way to it.</summary>
    public bool HasDrivingPlace => HasDriving && !string.IsNullOrWhiteSpace(DrivingPlace);

    /// <summary>Gets the hours a student has driven of those of the course.</summary>
    public string DrivenHours
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the part of the driving of the course a student has done, from 0 to 1.</summary>
    public double DrivingProgress
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the hours burned by late cancellations and missed lessons, or <see langword="null"/>.</summary>
    public string? BurnedHours
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the skills the instructor opened for the student, with their latest grades.</summary>
    public IReadOnlyList<SkillEntry> Skills
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasSkills));
        }
    } = [];

    /// <summary>Gets a value indicating whether skills are opened for the student.</summary>
    public bool HasSkills => Skills.Count > 0;

    /// <summary>Gets the command that opens the next driving lesson.</summary>
    public Command OpenDrivingCommand { get; }

    /// <summary>Gets the command that shows the place of the next driving lesson on a map.</summary>
    public Command OpenPlaceCommand { get; }

    /// <summary>Gets the academic hours of theory that count for a student, or the lessons attended without a programme.</summary>
    public string TheoryAttended
    {
        get;
        private set => SetProperty(ref field, value);
    } = "0";

    /// <summary>Gets what the theory figure is out of.</summary>
    public string TheoryUnit
    {
        get;
        private set => SetProperty(ref field, value);
    } = AppTexts.Get("Today.Attended");

    /// <summary>Gets the share of the programme that counts, from 0 to 1.</summary>
    public double TheoryProgress
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the topics a student missed and has not made up, each opening the ways to make it up.</summary>
    public IReadOnlyList<TopicEntry> TheoryDebt
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the command that opens the studies.</summary>
    public Command OpenStudyCommand { get; }

    /// <summary>Gets a value indicating whether a student has an active contract, whose progress the page shows.</summary>
    public bool HasContract
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets what a student owes on their active contract, as the title of its row.</summary>
    public string Debt
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the contract the debt is on.</summary>
    public string DebtContract
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether a student owes money on their active contract.</summary>
    public bool HasDebt
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that opens the contracts and payments of a student.</summary>
    public Command OpenContractsCommand { get; }

    /// <summary>Gets the command that opens the schedule.</summary>
    public Command OpenScheduleCommand { get; }

    /// <summary>Gets the actions the school did not accept, each with the reason.</summary>
    public IReadOnlyList<string> Refusals
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasRefusals));
        }
    } = [];

    /// <summary>Gets a value indicating whether the school did not accept some actions.</summary>
    public bool HasRefusals => Refusals.Count > 0;

    /// <summary>Gets or sets a value indicating whether the page is being refreshed by pulling it down.</summary>
    public bool IsRefreshing
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the office may open the summary, as the school allows its role.</summary>
    public bool CanSeeSummary
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the user is a member of the staff, who has tasks.</summary>
    public bool IsStaff
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets how many tasks are open and overdue.</summary>
    public string TasksSummary
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets how many tasks are open.</summary>
    public string TasksCount
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the tone of the tasks: danger when some are overdue.</summary>
    public StatusTone TasksTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that opens the tasks.</summary>
    public Command OpenTasksCommand { get; }

    /// <summary>Gets a value indicating whether the user is a manager or an administrator, who works on the leads.</summary>
    public bool IsManager
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets how many leads are new.</summary>
    public string NewLeads
    {
        get;
        private set => SetProperty(ref field, value);
    } = "0";

    /// <summary>Gets how many leads the user is working on.</summary>
    public string MyLeads
    {
        get;
        private set => SetProperty(ref field, value);
    } = "0";

    /// <summary>Gets the limit of the leads the user may work on, after their number.</summary>
    public string LeadLimit
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the part of their limit the leads of the user take, from 0 to 1.</summary>
    public double LeadsProgress
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that opens the leads.</summary>
    public Command OpenLeadsCommand { get; }

    /// <summary>Gets what the payments that wait for their confirmation come to.</summary>
    public string WaitingSummary
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets how many payments wait for their confirmation.</summary>
    public string WaitingCount
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets how much the students owe.</summary>
    public string DebtsSummary
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets how many contracts have a debt.</summary>
    public string DebtsCount
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the tone of the debts: danger when there are some.</summary>
    public StatusTone DebtsTone
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that opens the payments that wait for their confirmation.</summary>
    public Command OpenWaitingCommand { get; }

    /// <summary>Gets the command that opens the students who owe money.</summary>
    public Command OpenDebtsCommand { get; }

    /// <summary>Gets the command that opens the summary of the school.</summary>
    public Command OpenSummaryCommand { get; }

    /// <summary>Gets the command that sends the waiting actions and reads everything again.</summary>
    public Command RefreshCommand { get; }

    /// <summary>Gets the command that opens the booking of a driving lesson.</summary>
    public Command BookCommand { get; }

    /// <summary>Gets the command that removes the actions the school did not accept, once the user has seen them.</summary>
    public Command DismissRefusalsCommand { get; }

    /// <summary>Reads the profile, the lessons and the queue, each time the page appears.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        DateTimeOffset? offlineSince = null;
        var lines = new List<string>();
        Guid? userId = null;
        try
        {
            var profile = await _session.GetProfileAsync(CancellationToken.None);
            userId = profile.Value.Id;
            IsStudent = profile.Value.Roles?.Contains(UserRole.Student) == true;
            IsDrivingInstructor = profile.Value.Roles?.Contains(UserRole.DrivingInstructor) == true;
            IsTheoryInstructor = profile.Value.Roles?.Contains(UserRole.TheoryInstructor) == true;
            IsStaff = profile.Value.Roles?.Any(role => role is UserRole.Administrator or UserRole.Manager
                or UserRole.DrivingInstructor or UserRole.TheoryInstructor) == true;
            IsManager = profile.Value.Roles?.Any(role => role is UserRole.Administrator or UserRole.Manager) == true;
            CanSeeSummary = IsManager && (UserSession.Holds(profile.Value, Permission.ViewAnalytics)
                || UserSession.Holds(profile.Value, Permission.ViewRevenue));
            if (profile.IsFromCache)
                offlineSince = profile.SavedAt;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Neither the API nor the device has the profile; the page says why and shows what it can read without it.
            lines.Add(ProblemTexts.Of(exception));
        }

        var actions = await _queue.ListAsync(CancellationToken.None);
        var waiting = actions.Where(action => !action.IsRejected)
            .Select(action => LessonEntries.SubjectOf(action.Action))
            .OfType<Guid>()
            .ToHashSet();
        var lessons = new List<ScheduleEntry>();
        if (IsStudent)
            offlineSince = Earliest(offlineSince, await LoadStudentLessonsAsync(lessons, waiting));

        if (IsDrivingInstructor)
            offlineSince = Earliest(offlineSince, await LoadInstructorLessonsAsync(lessons, waiting));

        if (IsTheoryInstructor)
            offlineSince = Earliest(offlineSince, await LoadTheoryInstructorLessonsAsync(lessons, waiting));

        _isRead = true;
        Lessons = [.. lessons.OrderBy(entry => entry.Start)];
        OnPropertyChanged(nameof(HasNoLessons));
        ShowLessons();
        ShowDriving();

        Refusals = [.. actions.Where(action => action.IsRejected).Select(PendingActionTexts.DescribeRefusal)];

        if (offlineSince is { } savedAt)
            lines.Add(AppTexts.Format("Home.Offline", savedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)));

        var waitingCount = actions.Count(action => !action.IsRejected);
        if (waitingCount > 0)
            lines.Add(AppTexts.Format("Home.Pending", waitingCount));

        Status = lines.Count > 0 ? string.Join(Environment.NewLine, lines) : null;
        if (IsStudent)
        {
            await ShowContractAsync();
            await ShowCuratorAsync();
        }

        if (IsStaff)
            await CountTasksAsync();

        if (IsManager || IsDrivingInstructor)
            await CountVehiclesAsync(userId);

        if (IsManager)
        {
            await CountLeadsAsync();
            await CountMoneyAsync();
            await CountToMoveAsync();
        }

        await ConnectAsync();
        await _practice.PrepareAsync(_toPrepare, CancellationToken.None);
        await _push.RegisterAsync();
        await PushRegistration.OpenPendingAsync();
    }

    private static DateTimeOffset? Earliest(DateTimeOffset? first, DateTimeOffset? second) =>
        first is { } a && second is { } b ? (a < b ? a : b) : first ?? second;

    // Shows how many tasks are open and how many of them are overdue; without a network the last numbers stay.
    private async Task CountTasksAsync()
    {
        try
        {
            var counts = (await _tasks.ReadCountsAsync(CancellationToken.None)).Value;
            var (open, overdue) = (counts.Mine ?? 0, counts.MineOverdue ?? 0);
            TasksCount = open.ToString(CultureInfo.CurrentCulture);
            TasksTone = overdue > 0 ? StatusTone.Danger : StatusTone.Neutral;
            TasksSummary = open == 0
                ? AppTexts.Get("Home.NoTasks")
                : overdue > 0 ? AppTexts.Format("Home.TasksOverdue", open, overdue) : AppTexts.Format("Home.Tasks", open);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The numbers are shown once the tasks can be read.
        }
    }

    // Shows how many leads are new and how many the user is working on of the number their limit allows; without a network
    // the last numbers stay.
    private async Task CountLeadsAsync()
    {
        try
        {
            var fresh = (await _leads.ReadNewAsync(CancellationToken.None)).Value.Count;
            var workload = (await _leads.ReadWorkloadAsync(CancellationToken.None)).Value;
            var mine = workload.InProgress ?? 0;
            var limit = workload.Limit ?? 0;
            NewLeads = fresh.ToString(CultureInfo.CurrentCulture);
            MyLeads = mine.ToString(CultureInfo.CurrentCulture);
            LeadLimit = AppTexts.Format("Today.Of", limit);
            LeadsProgress = limit > 0 ? Math.Clamp((double)mine / limit, 0, 1) : 0;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The numbers are shown once the leads can be read.
        }
    }

    // Shows how many payments wait for their money and how many students owe money; without a network the last numbers
    // stay.
    private async Task CountMoneyAsync()
    {
        try
        {
            var waiting = (await _money.ReadWaitingAsync(CancellationToken.None)).Value;
            var debts = (await _money.ReadDebtsAsync(CancellationToken.None)).Value
                .Where(contract => contract.DebtAmount > 0)
                .ToList();
            WaitingCount = waiting.Count.ToString(CultureInfo.CurrentCulture);
            WaitingSummary = waiting.Count == 0
                ? AppTexts.Get("Home.NoWaiting")
                : MoneyViewModel.TotalOf(waiting.Select(payment => (payment.Currency, payment.Amount ?? 0)));
            DebtsCount = debts.Count.ToString(CultureInfo.CurrentCulture);
            DebtsSummary = debts.Count == 0
                ? AppTexts.Get("Home.NoDebts")
                : MoneyViewModel.TotalOf(debts.Select(contract => (contract.Currency, contract.DebtAmount ?? 0)));
            DebtsTone = debts.Count > 0 ? StatusTone.Danger : StatusTone.Neutral;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The numbers are shown once the money can be read.
        }
    }

    // Connects to the hub, so that new notifications and messages update the counts above the tabs at once; without a
    // network it is tried again the next time the page appears, and a lost connection reconnects by itself.
    private async Task ConnectAsync()
    {
        try
        {
            await _realtime.StartAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Updates arrive when the page is next shown with a network.
        }
    }

    private void OnRolesChanged()
    {
        OnPropertyChanged(nameof(ShowsLessons));
        OnPropertyChanged(nameof(HasNoLessons));
        OnPropertyChanged(nameof(IsInstructor));
        OnPropertyChanged(nameof(EmptyCommand));
    }

    private async Task RefreshAsync()
    {
        try
        {
            await _synchronizer.SynchronizeAsync(CancellationToken.None);
            await LoadAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task DismissRefusalsAsync()
    {
        foreach (var action in (await _queue.ListAsync(CancellationToken.None)).Where(action => action.IsRejected))
            await _queue.DismissAsync(action.Id, CancellationToken.None);

        await LoadAsync();
    }
}
