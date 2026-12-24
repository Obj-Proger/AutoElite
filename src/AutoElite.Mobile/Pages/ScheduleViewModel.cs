using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The schedule of the signed-in user: a day, chosen in the strip of its week, as a list of its lessons, or the whole
/// week, as a list by days or, on a wide screen, as a grid of hours, moved by the arrows or a swipe. It shows what the
/// roles of the user have: the lessons of a student with the free slots they can book, the practice slots of a driving
/// instructor, the theory lessons of a theory instructor. A week is read from the API or, without a network, from the
/// device; tapping a lesson shows it with what the user can do with it. The office sees a day by people, a few columns of
/// hours at a time that a swipe turns, or as one list. A driving instructor opens a window by the button or by tapping free
/// time of the week, and fills whole weeks by their typical week; a theory instructor schedules a lesson of a group the
/// same way.
/// </summary>
public sealed class ScheduleViewModel : ViewModel
{
    // How long a lesson the button offers is taken to be; the form then offers the length of the typical week.
    private static readonly TimeSpan _usualLesson = TimeSpan.FromMinutes(90);

    private readonly UserSession _session;
    private readonly StudentSchedule _studentSchedule;
    private readonly InstructorSchedule _instructorSchedule;
    private readonly DrivingBooking _booking;
    private readonly OfflineQueue _queue;
    private readonly OfflineSynchronizer _synchronizer;
    private readonly LessonEntries _entries;
    private readonly PracticeBook _practice;
    private readonly ExamBook _exams;
    private readonly LessonReplacements _replacements;
    private readonly TimeProvider _timeProvider;
    private ScheduleEntry? _chosen;
    private DateOnly? _loadedWeek;
    private IReadOnlyList<ScheduleEntry> _weekEntries = [];
    private IReadOnlyList<SchedulePerson> _people = [];
    private int _peoplePage;

    /// <summary>Initializes a new instance of the <see cref="ScheduleViewModel"/> class.</summary>
    /// <param name="session">The user of the application, whose roles choose what the schedule shows.</param>
    /// <param name="studentSchedule">The lessons of a student.</param>
    /// <param name="instructorSchedule">The lessons of an instructor.</param>
    /// <param name="booking">The contracts of a student and the free slots they can book.</param>
    /// <param name="queue">The actions that wait to be sent.</param>
    /// <param name="synchronizer">Sends the actions.</param>
    /// <param name="entries">Makes the cards of the lessons, with what the user can do with them.</param>
    /// <param name="practice">The instructors whose columns the office sees.</param>
    /// <param name="exams">The exams of the student or of the groups of the instructor.</param>
    /// <param name="replacements">The lessons to move.</param>
    /// <param name="timeProvider">The clock.</param>
    public ScheduleViewModel(
        UserSession session,
        StudentSchedule studentSchedule,
        InstructorSchedule instructorSchedule,
        DrivingBooking booking,
        OfflineQueue queue,
        OfflineSynchronizer synchronizer,
        LessonEntries entries,
        PracticeBook practice,
        ExamBook exams,
        LessonReplacements replacements,
        TimeProvider timeProvider)
    {
        _session = session;
        _studentSchedule = studentSchedule;
        _instructorSchedule = instructorSchedule;
        _booking = booking;
        _queue = queue;
        _synchronizer = synchronizer;
        _entries = entries;
        _entries.Changed = ReloadAsync;
        _practice = practice;
        _exams = exams;
        _replacements = replacements;
        OpenToMoveCommand = new Command(async () => await Routes.OpenAsync(Routes.LessonsToMove));
        _timeProvider = timeProvider;
        SelectedDay = Today;
        PreviousCommand = new Command(async () => await MoveAsync(-1));
        NextCommand = new Command(async () => await MoveAsync(1));
        TodayCommand = new Command(async () => await ShowAsync(Today));
        ShowDayCommand = new Command(() => IsWeekView = false);
        ShowWeekCommand = new Command(() => IsWeekView = true);
        ShowPeopleCommand = new Command(() => IsByPeople = true);
        ShowListCommand = new Command(() => IsByPeople = false);
        NextPeopleCommand = new Command(() => TurnPeople(1), () => _peoplePage < PeoplePages - 1);
        PreviousPeopleCommand = new Command(() => TurnPeople(-1), () => _peoplePage > 0);
        SwipeForwardCommand = new Command(async () => await SwipeAsync(1));
        SwipeBackCommand = new Command(async () => await SwipeAsync(-1));
        ShowDayOfCommand = new Command<DateOnly>(async day => await ShowDayOfAsync(day));
        RefreshCommand = new Command(async () => await RefreshAsync());
        OpenEntryCommand = new Command<ScheduleEntry>(async entry =>
        {
            if (ShowsDayCard)
                Select(entry);
            else
                await OpenAsync(entry);
        });
        PlanAtCommand = new Command<DateTimeOffset>(async start => await PlanAtAsync(start), _ => CanPlan);
        OfferCommand = new Command(async () => await OfferAsync(NextStart()));
        PlanTheoryCommand = new Command(async () => await PlanTheoryAsync(NextStart()));
        TypicalWeekCommand = new Command(async () => await Routes.OpenAsync(Routes.TypicalWeek));
        Days = DaysOf([]);
    }

    /// <summary>Gets the day shown, or a day of the week shown.</summary>
    public DateOnly SelectedDay
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(GridFirstDay));
            OnPropertyChanged(nameof(Period));
            OnPropertyChanged(nameof(IsAwayFromToday));
            Days = DaysOf(Entries);
            SelectInDay();
            ShowExamsOfDay();
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(IsGridEmpty));
        }
    }

    /// <summary>Gets a value indicating whether the whole week is shown rather than a day.</summary>
    public bool IsWeekView
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(IsDayView));
            OnPropertyChanged(nameof(GridFirstDay));
            OnPropertyChanged(nameof(GridDayCount));
            OnPropertyChanged(nameof(Period));
            OnPropertyChanged(nameof(IsAwayFromToday));
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(ShowsGrid));
            OnPropertyChanged(nameof(ShowsPlanHint));
            OnPropertyChanged(nameof(ShowsList));
            OnPropertyChanged(nameof(IsGridEmpty));
            OnPropertyChanged(nameof(ShowsDayCard));
            OnPeopleViewChanged();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the page is wide enough for a grid of hours, with seven readable columns
    /// for a week; the page sets it from its width.
    /// </summary>
    public bool IsWide
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(ShowsGrid));
            OnPropertyChanged(nameof(ShowsPlanHint));
            OnPropertyChanged(nameof(ShowsList));
            OnPropertyChanged(nameof(IsGridEmpty));
            OnPropertyChanged(nameof(ShowsDayCard));
        }
    }

    /// <summary>Gets a value indicating whether the week is shown as a grid of hours, on a wide page.</summary>
    public bool ShowsGrid => IsWeekView && IsWide;

    /// <summary>Gets a value indicating whether the period is shown as a list: a day but for the office by people, and a week on a narrow screen.</summary>
    public bool ShowsList => IsRead && !ShowsGrid && !ShowsPeople;

    /// <summary>
    /// Gets the lesson chosen in the day on a wide page, on a highlighted card beside the list with what can be done with
    /// it, as calendars show the lesson opened beside the day; at first the lesson going on or the next one.
    /// </summary>
    public NextLessonCard? DayCard
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(ShowsDayCard));
        }
    }

    /// <summary>Gets a value indicating whether the card of the chosen lesson stands beside the list of a day.</summary>
    public bool ShowsDayCard => IsWide && IsDayView && !ShowsPeople && DayCard is not null;

    /// <summary>Gets a value indicating whether a week was read, before which the page does not say that there are no lessons.</summary>
    public bool IsRead
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(IsGridEmpty));
            OnPropertyChanged(nameof(ShowsList));
        }
    }

    /// <summary>Gets a value indicating whether the grid of the week is shown and has no lessons; the list says so itself.</summary>
    public bool IsGridEmpty => ShowsGrid && IsEmpty;

    /// <summary>Gets a value indicating whether a day is shown.</summary>
    public bool IsDayView => !IsWeekView;

    /// <summary>Gets the first day of the grid.</summary>
    public DateOnly GridFirstDay => IsWeekView ? ScheduleWeek.FirstDayOf(SelectedDay) : SelectedDay;

    /// <summary>Gets the number of days of the grid.</summary>
    public int GridDayCount => IsWeekView ? ScheduleWeek.Days : 1;

    /// <summary>Gets the period shown, such as "Monday, 16 November" or "16 – 22 November".</summary>
    public string Period
    {
        get
        {
            var culture = CultureInfo.CurrentCulture;
            if (!IsWeekView)
            {
                var day = SelectedDay.ToString("dddd, d MMMM", culture);

                return string.Concat(day[..1].ToUpper(culture), day[1..]);
            }

            var first = ScheduleWeek.FirstDayOf(SelectedDay);
            var last = first.AddDays(ScheduleWeek.Days - 1);

            return first.Month == last.Month
                ? string.Create(culture, $"{first.Day} – {last.ToString("d MMMM", culture)}")
                : string.Create(culture, $"{first.ToString("d MMM", culture)} – {last.ToString("d MMM", culture)}");
        }
    }

    /// <summary>Gets a value indicating whether the day or the week shown is not that of today, which offers the way back.</summary>
    public bool IsAwayFromToday => IsWeekView
        ? ScheduleWeek.FirstDayOf(SelectedDay) != ScheduleWeek.FirstDayOf(Today)
        : SelectedDay != Today;

    /// <summary>Gets the days of the week of the selected day, for the strip above the grid.</summary>
    public IReadOnlyList<DayChip> Days
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the lessons of the week, of the instructor chosen by a manager if they chose one.</summary>
    public IReadOnlyList<ScheduleEntry> Entries
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            Days = DaysOf(value);
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(IsGridEmpty));
            SelectInDay();
        }
    } = [];

    /// <summary>Gets a value indicating whether the period shown has no lessons, once the week is read.</summary>
    public bool IsEmpty
    {
        get
        {
            if (_loadedWeek is null)
                return false;

            var first = GridFirstDay;
            var last = first.AddDays(GridDayCount);

            return !Entries.Any(entry => DayOf(entry.Start) >= first && DayOf(entry.Start) < last);
        }
    }

    /// <summary>Gets how many booked lessons need another car, instructor or time, or <see langword="null"/>.</summary>
    public string? ToMove
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasToMove));
        }
    }

    /// <summary>Gets a value indicating whether there are lessons to move.</summary>
    public bool HasToMove => ToMove is not null;

    /// <summary>Gets the command that opens the lessons to move.</summary>
    public Command OpenToMoveCommand { get; }

    /// <summary>Gets whether the week is from the device, or that it could not be read, or <see langword="null"/>.</summary>
    public string? Notice
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNotice));
        }
    }

    /// <summary>Gets a value indicating whether there is a notice.</summary>
    public bool HasNotice => Notice is not null;

    /// <summary>Gets or sets a value indicating whether the schedule is being refreshed by pulling it down.</summary>
    public bool IsRefreshing
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets the command that shows the previous day or week.</summary>
    public Command PreviousCommand { get; }

    /// <summary>Gets the command that shows the next day or week.</summary>
    public Command NextCommand { get; }

    /// <summary>Gets the command that shows today.</summary>
    public Command TodayCommand { get; }

    /// <summary>Gets the command that shows a day.</summary>
    public Command ShowDayCommand { get; }

    /// <summary>Gets the command that shows the whole week.</summary>
    public Command ShowWeekCommand { get; }

    /// <summary>Gets the command that shows a day of the week, tapped by its name, as a day.</summary>
    public Command<DateOnly> ShowDayOfCommand { get; }

    /// <summary>Gets the command that sends the waiting actions and reads the week again.</summary>
    public Command RefreshCommand { get; }

    /// <summary>Gets the command that shows a lesson with what the user can do with it.</summary>
    public Command<ScheduleEntry> OpenEntryCommand { get; }

    /// <summary>Gets a value indicating whether the user is a driving instructor, who offers slots.</summary>
    public bool IsDrivingInstructor
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(CanPlan));
            OnPropertyChanged(nameof(ShowsPlanHint));
            PlanAtCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets a value indicating whether the user is a theory instructor, who schedules lessons of their groups.</summary>
    public bool IsTheoryInstructor
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(CanPlan));
            OnPropertyChanged(nameof(ShowsPlanHint));
            PlanAtCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets a value indicating whether the user plans lessons or slots on the schedule.</summary>
    public bool CanPlan => IsDrivingInstructor || IsTheoryInstructor;

    /// <summary>Gets a value indicating whether the page tells that free time of the grid can be tapped to plan in it.</summary>
    public bool ShowsPlanHint => CanPlan && ShowsGrid;

    /// <summary>
    /// Gets a value indicating whether the user is a manager or an administrator, who sees the lessons of every
    /// instructor, books students on free slots and may narrow the schedule to one instructor.
    /// </summary>
    public bool IsManager
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPeopleViewChanged();
        }
    }

    /// <summary>Gets a value indicating whether the office prefers a day by people to one list.</summary>
    public bool IsByPeople
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(IsByList));
            OnPeopleViewChanged();
        }
    } = true;

    /// <summary>Gets a value indicating whether the office prefers a day as one list.</summary>
    public bool IsByList => !IsByPeople;

    /// <summary>Gets a value indicating whether the office chooses between a day by people and as one list.</summary>
    public bool HasPeopleChoice => IsManager && IsDayView && _people.Count > 0;

    /// <summary>Gets a value indicating whether a day is shown by people, each instructor in a column of hours.</summary>
    public bool ShowsPeople => HasPeopleChoice && IsByPeople;

    /// <summary>Gets a value indicating whether the office narrows the schedule to an instructor: in a list and in a week.</summary>
    public bool ShowsInstructorPicker => IsManager && !ShowsPeople;

    /// <summary>
    /// Gets or sets how many people stand side by side: two on a phone, more on a wide page, which sets it from its width.
    /// </summary>
    public int PeoplePerPage
    {
        get;
        set
        {
            if (!SetProperty(ref field, Math.Max(2, value)))
                return;

            // Other people stand on each page of another size, so the first page is shown.
            _peoplePage = 0;
            ShowPeoplePage();
        }
    } = 2;

    /// <summary>Gets the instructors on the page of people shown, or <see langword="null"/> before they are read.</summary>
    public IReadOnlyList<SchedulePerson>? ShownPeople
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets which of the people are shown, such as "1–2 of 5".</summary>
    public string PeopleRange
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the pages of people, the one shown marked.</summary>
    public IReadOnlyList<PageDot> PeopleDots
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets a value indicating whether there are more people than fit side by side.</summary>
    public bool HasPeoplePages => ShowsPeople && PeoplePages > 1;

    /// <summary>Gets the lessons of the week of everyone, for the columns of people.</summary>
    public IReadOnlyList<ScheduleEntry> PeopleEntries
    {
        get;
        private set => SetProperty(ref field, value);
    } = [];

    /// <summary>Gets the exams of the day, which belong to no instructor and stand over the columns of people.</summary>
    public IReadOnlyList<ScheduleEntry> DayExams
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(ShowsDayExams));
        }
    } = [];

    /// <summary>Gets a value indicating whether exams stand over the columns of people.</summary>
    public bool ShowsDayExams => ShowsPeople && DayExams.Count > 0;

    /// <summary>Gets the command that shows a day by people.</summary>
    public Command ShowPeopleCommand { get; }

    /// <summary>Gets the command that shows a day as one list.</summary>
    public Command ShowListCommand { get; }

    /// <summary>Gets the command that shows the next people.</summary>
    public Command NextPeopleCommand { get; }

    /// <summary>Gets the command that shows the previous people.</summary>
    public Command PreviousPeopleCommand { get; }

    /// <summary>Gets the command of a swipe to the left: the next people, or the next day or week.</summary>
    public Command SwipeForwardCommand { get; }

    /// <summary>Gets the command of a swipe to the right: the previous people, or the previous day or week.</summary>
    public Command SwipeBackCommand { get; }

    /// <summary>Gets the choice of all instructors and the instructors of the week, for a manager.</summary>
    public IReadOnlyList<PersonChoice> Instructors
    {
        get;
        private set => SetProperty(ref field, value);
    } = [PersonChoice.All];

    /// <summary>Gets or sets the instructor whose lessons a manager sees, or all of them.</summary>
    public PersonChoice SelectedInstructor
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? PersonChoice.All))
                Entries = Filter(_weekEntries);
        }
    } = PersonChoice.All;

    /// <summary>Gets the command that offers a slot or schedules a lesson at the free time tapped on the grid.</summary>
    public Command<DateTimeOffset> PlanAtCommand { get; }

    /// <summary>Gets the command that schedules a theory lesson on the day shown, at the next full hour.</summary>
    public Command PlanTheoryCommand { get; }

    /// <summary>Gets the command that offers a slot on the day shown, at the next full hour.</summary>
    public Command OfferCommand { get; }

    /// <summary>Gets the command that opens the typical week, by which the windows open by themselves.</summary>
    public Command TypicalWeekCommand { get; }

    private int PeoplePages => (_people.Count + PeoplePerPage - 1) / PeoplePerPage;

    private DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    /// <summary>Reads the week of the selected day again, each time the page appears, since lessons may have changed.</summary>
    /// <returns>A task that completes when the week is shown.</returns>
    public Task AppearAsync() => ReloadAsync();

    // Reads the week of the selected day, unless it is already shown, when the user moves to another day.
    private Task LoadAsync() =>
        _loadedWeek == ScheduleWeek.FirstDayOf(SelectedDay) ? Task.CompletedTask : ReloadAsync();

    private static DateOnly DayOf(DateTimeOffset moment) => DateOnly.FromDateTime(moment.ToLocalTime().DateTime);

    // Chooses a lesson of the day shown for its card: the one chosen before if it is still there, else the lesson going
    // on or the next one, else the first of the day.
    private void SelectInDay()
    {
        var day = Entries.Where(entry => DayOf(entry.Start) == SelectedDay).ToList();
        var now = _timeProvider.GetLocalNow();
        var kept = _chosen is { } chosen
            ? day.FirstOrDefault(entry => entry.Start == chosen.Start && entry.Title == chosen.Title && entry.Kind == chosen.Kind)
            : null;
        Select(kept ?? TodayCards.NextOf(day, now) ?? day.FirstOrDefault());
    }

    private void Select(ScheduleEntry? entry)
    {
        _chosen = entry;
        DayCard = entry is null ? null : TodayCards.CardOf(entry, _timeProvider.GetLocalNow(), AppTexts.Get("Schedule.Lesson"));
    }

    private static DateTimeOffset? Earliest(DateTimeOffset? first, DateTimeOffset? second) =>
        first is { } a && second is { } b ? (a < b ? a : b) : first ?? second;

    private List<DayChip> DaysOf(IReadOnlyList<ScheduleEntry> entries)
    {
        var culture = CultureInfo.CurrentCulture;
        var first = ScheduleWeek.FirstDayOf(SelectedDay);
        var busy = entries.Select(entry => DayOf(entry.Start)).ToHashSet();

        return
        [
            .. Enumerable.Range(0, ScheduleWeek.Days).Select(offset => first.AddDays(offset)).Select(day => new DayChip
            {
                Date = day,
                Name = day.ToString("ddd", culture),
                Number = day.Day.ToString(culture),
                Description = day.ToString("dddd, d MMMM", culture),
                IsSelected = day == SelectedDay,
                IsToday = day == Today,
                HasLessons = busy.Contains(day),
                SelectCommand = new Command(async () => await ShowAsync(day))
            })
        ];
    }

    private Task MoveAsync(int direction) => ShowAsync(SelectedDay.AddDays(direction * GridDayCount));

    private async Task ShowDayOfAsync(DateOnly day)
    {
        IsWeekView = false;
        await ShowAsync(day);
    }

    private async Task ShowAsync(DateOnly day)
    {
        SelectedDay = day;
        await LoadAsync();
    }

    private async Task RefreshAsync()
    {
        try
        {
            await _synchronizer.SynchronizeAsync(CancellationToken.None);
            await ReloadAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    // Reads the week of the selected day; when the user has moved to another week meanwhile, that one is read instead.
    private async Task ReloadAsync()
    {
        var week = ScheduleWeek.FirstDayOf(SelectedDay);
        var roles = new HashSet<UserRole>();
        try
        {
            roles = [.. ((await _session.GetProfileAsync(CancellationToken.None)).Value.Roles ?? []).OfType<UserRole>()];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // Without the profile the schedule cannot tell what to show; it is read again the next time.
        }

        var waiting = (await _queue.ListAsync(CancellationToken.None))
            .Where(action => !action.IsRejected)
            .Select(action => LessonEntries.SubjectOf(action.Action))
            .OfType<Guid>()
            .ToHashSet();
        var entries = new List<ScheduleEntry>();
        DateTimeOffset? offlineSince = null;
        var isIncomplete = roles.Count == 0;
        try
        {
            if (roles.Contains(UserRole.Student))
                offlineSince = Earliest(offlineSince, await ReadStudentWeekAsync(week, entries, waiting));

            if (IsManagerOnly(roles))
            {
                var slots = await _instructorSchedule.ReadDrivingWeekAsync(week, CancellationToken.None);
                var canBook = await _session.HoldsAsync(Permission.ManageDrivingBookings, CancellationToken.None);
                entries.AddRange(slots.Value.Select(slot => _entries.ManagedDrivingSlot(slot, waiting, canBook)).OfType<ScheduleEntry>());
                var lessons = await _instructorSchedule.ReadTheoryWeekAsync(week, CancellationToken.None);
                entries.AddRange(lessons.Value.Select(LessonEntries.ManagedTheoryLesson).OfType<ScheduleEntry>());
                offlineSince = Earliest(offlineSince, slots.IsFromCache ? slots.SavedAt : null);
                offlineSince = Earliest(offlineSince, lessons.IsFromCache ? lessons.SavedAt : null);
            }

            if (roles.Contains(UserRole.DrivingInstructor))
            {
                var slots = await _instructorSchedule.ReadDrivingWeekAsync(week, CancellationToken.None);
                entries.AddRange(slots.Value.Select(slot => _entries.DrivingSlot(slot, waiting)).OfType<ScheduleEntry>());
                offlineSince = Earliest(offlineSince, slots.IsFromCache ? slots.SavedAt : null);
            }

            if (roles.Contains(UserRole.TheoryInstructor))
            {
                var lessons = await _instructorSchedule.ReadTheoryWeekAsync(week, CancellationToken.None);
                entries.AddRange(lessons.Value.Select(lesson => _entries.TheoryLesson(lesson, waiting)).OfType<ScheduleEntry>());
                offlineSince = Earliest(offlineSince, lessons.IsFromCache ? lessons.SavedAt : null);
            }

            offlineSince = Earliest(offlineSince, await ReadExamsAsync(week, roles, entries));
            if (IsManagerOnly(roles))
            {
                _people = await ReadPeopleAsync(entries);
                await CountToMoveAsync();
            }
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // A week never read on this device and no network: it is shown once it can be read.
            isIncomplete = true;
        }

        if (week != ScheduleWeek.FirstDayOf(SelectedDay))
        {
            await ReloadAsync();

            return;
        }

        _loadedWeek = week;
        IsRead = true;
        IsDrivingInstructor = roles.Contains(UserRole.DrivingInstructor);
        IsTheoryInstructor = roles.Contains(UserRole.TheoryInstructor);
        IsManager = IsManagerOnly(roles);
        _weekEntries = [.. entries.OrderBy(entry => entry.Start)];
        ShowInstructors();
        PeopleEntries = _weekEntries;
        Entries = Filter(_weekEntries);
        ShowExamsOfDay();
        ShowPeoplePage();
        OnPeopleViewChanged();
        Notice = isIncomplete
            ? AppTexts.Get("Schedule.Unavailable")
            : offlineSince is { } savedAt
                ? AppTexts.Format("Schedule.Offline", savedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture))
                : null;
    }

    // A manager or an administrator who gives no lessons sees the lessons of every instructor; one who also teaches sees
    // their own lessons as an instructor.
    private static bool IsManagerOnly(HashSet<UserRole> roles) =>
        (roles.Contains(UserRole.Manager) || roles.Contains(UserRole.Administrator))
        && !roles.Contains(UserRole.DrivingInstructor)
        && !roles.Contains(UserRole.TheoryInstructor);

    // Shows how many lessons are to be moved; the schedule is shown without the number when it cannot be read.
    private async Task CountToMoveAsync()
    {
        try
        {
            var count = (await _replacements.ReadAsync(CancellationToken.None)).Value.Count;
            ToMove = count > 0 ? AppTexts.Format("Schedule.ToMove", AppCounts.Lessons(count)) : null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The number read before stays.
        }
    }

    // The instructors with their columns, the driving ones first; one who no longer works keeps a column while the week has
    // their lessons.
    private async Task<IReadOnlyList<SchedulePerson>> ReadPeopleAsync(List<ScheduleEntry> entries)
    {
        var columns = (await _practice.ReadColumnsAsync(CancellationToken.None)).Value;
        List<SchedulePerson> people =
        [
            .. (columns.Instructors ?? []).OfType<ScheduleInstructor>().Where(instructor => instructor.Id is not null)
                .OrderByDescending(instructor => instructor.TeachesDriving == true)
                .ThenBy(instructor => instructor.Name, StringComparer.CurrentCulture)
                .Select(instructor => new SchedulePerson(
                    instructor.Id!.Value,
                    PracticeTexts.ShortName(instructor.Name),
                    instructor.Name ?? string.Empty,
                    instructor.TeachesDriving == true ? instructor.Vehicle ?? string.Empty : null))
        ];
        people.AddRange(entries.Select(entry => entry.Instructor).OfType<(Guid Id, string Name)>()
            .DistinctBy(instructor => instructor.Id)
            .Where(instructor => people.All(person => person.Id != instructor.Id))
            .Select(instructor => new SchedulePerson(
                instructor.Id, PracticeTexts.ShortName(instructor.Name), instructor.Name, string.Empty)));

        return people;
    }

    // The people of the page shown; the last page is full too, so that its columns are as wide as the others.
    private void ShowPeoplePage()
    {
        _peoplePage = Math.Clamp(_peoplePage, 0, Math.Max(0, PeoplePages - 1));
        var first = Math.Max(0, Math.Min(_peoplePage * PeoplePerPage, _people.Count - PeoplePerPage));
        ShownPeople = [.. _people.Skip(first).Take(PeoplePerPage)];
        PeopleRange = AppTexts.Format("Schedule.PeopleRange", first + 1, first + ShownPeople.Count, _people.Count);
        PeopleDots = [.. Enumerable.Range(0, PeoplePages).Select(page => new PageDot(page == _peoplePage))];
        OnPropertyChanged(nameof(HasPeoplePages));
        NextPeopleCommand.ChangeCanExecute();
        PreviousPeopleCommand.ChangeCanExecute();
    }

    private void TurnPeople(int direction)
    {
        _peoplePage += direction;
        ShowPeoplePage();
    }

    // A swipe turns the people of a day; it moves to another day or week in the other views.
    private async Task SwipeAsync(int direction)
    {
        if (!ShowsPeople)
            await MoveAsync(direction);
        else if ((direction > 0 ? NextPeopleCommand : PreviousPeopleCommand).CanExecute(null))
            TurnPeople(direction);
    }

    private void ShowExamsOfDay() =>
        DayExams = [.. _weekEntries.Where(entry => entry.Category == ScheduleCategory.Exam && DayOf(entry.Start) == SelectedDay)];

    private void OnPeopleViewChanged()
    {
        OnPropertyChanged(nameof(HasPeopleChoice));
        OnPropertyChanged(nameof(ShowsPeople));
        OnPropertyChanged(nameof(ShowsInstructorPicker));
        OnPropertyChanged(nameof(ShowsList));
        OnPropertyChanged(nameof(ShowsDayCard));
        OnPropertyChanged(nameof(ShowsDayExams));
        OnPropertyChanged(nameof(HasPeoplePages));
    }

    // The instructors of the week for a manager to choose from, keeping the one chosen while they have lessons.
    private void ShowInstructors()
    {
        List<PersonChoice> instructors =
        [
            PersonChoice.All,
            .. _weekEntries
                .Select(entry => entry.Instructor)
                .OfType<(Guid Id, string Name)>()
                .DistinctBy(instructor => instructor.Id)
                .OrderBy(instructor => instructor.Name, StringComparer.CurrentCulture)
                .Select(instructor => new PersonChoice(instructor.Id, instructor.Name))
        ];
        Instructors = instructors;
        if (!instructors.Contains(SelectedInstructor))
            SelectedInstructor = PersonChoice.All;
    }

    // The lessons of the instructor chosen; an exam has none, so it shows only with all of them.
    private IReadOnlyList<ScheduleEntry> Filter(IReadOnlyList<ScheduleEntry> entries) =>
        SelectedInstructor.Id is { } instructorId
            ? [.. entries.Where(entry => entry.Instructor?.Id == instructorId)]
            : entries;

    // Adds the exams of the week: a student's own, the practice exams of a driving instructor's branch and the exams of
    // a theory instructor's groups or, for a manager, of the school; gives when they were read, if they come from the device.
    private async Task<DateTimeOffset?> ReadExamsAsync(DateOnly week, HashSet<UserRole> roles, List<ScheduleEntry> entries)
    {
        DateTimeOffset? offlineSince = null;
        if (roles.Contains(UserRole.Student))
        {
            var (from, to) = (ScheduleWeek.StartOf(week), ScheduleWeek.StartOf(week.AddDays(ScheduleWeek.Days)));
            var mine = await _exams.ReadMineAsync(CancellationToken.None);
            entries.AddRange(mine.Value
                .Where(item => item.Exam?.ScheduledAtUtc is { } at && at >= from && at < to)
                .Select(LessonEntries.StudentExam)
                .OfType<ScheduleEntry>());
            offlineSince = mine.IsFromCache ? mine.SavedAt : null;
        }

        var isTheory = roles.Contains(UserRole.TheoryInstructor);
        var isManager = IsManagerOnly(roles);
        if (isTheory || isManager || roles.Contains(UserRole.DrivingInstructor))
        {
            var exams = await _exams.ReadWeekAsync(week, CancellationToken.None);
            entries.AddRange(exams.Value
                .Where(exam => isTheory || isManager || exam.Kind == ExamKind.Practice)
                .Select(LessonEntries.Exam)
                .OfType<ScheduleEntry>());
            offlineSince = Earliest(offlineSince, exams.IsFromCache ? exams.SavedAt : null);
        }

        return offlineSince;
    }

    // Adds the lessons of a student and the free slots their contracts can book; gives when they were read, if they
    // come from the device.
    private async Task<DateTimeOffset?> ReadStudentWeekAsync(DateOnly week, List<ScheduleEntry> entries, HashSet<Guid> waiting)
    {
        var lessons = await _studentSchedule.ReadWeekAsync(week, CancellationToken.None);
        entries.AddRange(lessons.Driving.Value.Select(lesson => _entries.StudentDriving(lesson, waiting)).OfType<ScheduleEntry>());
        entries.AddRange(lessons.Theory.Value.Select(LessonEntries.StudentTheory).OfType<ScheduleEntry>());

        var contracts = await _booking.ReadActiveContractsAsync(CancellationToken.None);
        var free = new Dictionary<Guid, (DrivingSlotItem Slot, List<ContractListItem> Contracts)>();
        foreach (var contract in contracts.Value)
        {
            if (contract.Id is not { } contractId)
                continue;

            foreach (var slot in await _booking.ReadAvailableWeekAsync(contractId, week, CancellationToken.None))
            {
                if (slot.Id is not { } slotId)
                    continue;

                if (!free.TryGetValue(slotId, out var offer))
                    free[slotId] = offer = (slot, []);

                offer.Contracts.Add(contract);
            }
        }

        entries.AddRange(free.Values.Select(offer => LessonEntries.FreeSlot(offer.Slot, offer.Contracts, waiting)).OfType<ScheduleEntry>());

        return Earliest(
            lessons.Driving.IsFromCache ? lessons.Driving.SavedAt : null,
            lessons.Theory.IsFromCache ? lessons.Theory.SavedAt : null);
    }

    // The next full hour on the day shown, or the morning of a later day; the page of the slot keeps it in the future.
    private DateTimeOffset NextStart()
    {
        var now = _timeProvider.GetLocalNow();
        var start = SelectedDay > Today
            ? SelectedDay.ToDateTime(new TimeOnly(9, 0))
            : now.DateTime.Date.AddHours(now.Hour + 1);

        // The first time a usual lesson fits between the lessons and the windows of the instructor.
        foreach (var entry in _weekEntries)
        {
            if (entry.Start.LocalDateTime < start + _usualLesson && entry.End.LocalDateTime > start)
                start = entry.End.LocalDateTime;
        }

        return new DateTimeOffset(start);
    }

    // A slot for a driving instructor, a lesson for a theory instructor; a user who is both chooses.
    private async Task PlanAtAsync(DateTimeOffset start)
    {
        if (!IsTheoryInstructor)
        {
            await OfferAsync(start);

            return;
        }

        if (!IsDrivingInstructor)
        {
            await PlanTheoryAsync(start);

            return;
        }

        var slot = AppTexts.Get("Schedule.Offer");
        var lesson = AppTexts.Get("Schedule.PlanTheory");
        var choice = await Shell.Current.DisplayActionSheetAsync(null, AppTexts.Get("Common.Cancel"), null, slot, lesson);
        if (choice == slot)
            await OfferAsync(start);
        else if (choice == lesson)
            await PlanTheoryAsync(start);
    }

    private static Task PlanTheoryAsync(DateTimeOffset start) =>
        Routes.OpenAsync(
            Routes.PlanTheory, new Dictionary<string, object> { [PlanTheoryViewModel.LessonParameter] = new TheoryLessonRequest(start) });

    private static Task OfferAsync(DateTimeOffset start) =>
        Routes.OpenAsync(Routes.OfferSlot, new Dictionary<string, object> { [OfferSlotViewModel.SlotParameter] = new SlotRequest(start) });

    // Opens a lesson on a page of its own, with its details and what the user can do with it.
    private static Task OpenAsync(ScheduleEntry entry) => TodayCards.OpenAsync(entry);
}
