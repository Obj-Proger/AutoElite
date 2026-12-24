using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The state of the page of a new task. The office gives tasks to the staff it manages, everyone else sets them for
/// themselves; a task is due by the evening of the next day unless another term is chosen.
/// </summary>
public sealed class NewTaskViewModel : ViewModel
{
    private static readonly TimeSpan _evening = new(18, 0, 0);

    private static readonly TaskPriority[] _priorities = [TaskPriority.Normal, TaskPriority.High, TaskPriority.Urgent];

    private static readonly TaskRecurrence[] _recurrences =
        [TaskRecurrence.None, TaskRecurrence.Daily, TaskRecurrence.Weekly, TaskRecurrence.Monthly];

    private readonly StaffTasks _tasks;
    private readonly UserSession _session;
    private TaskPriority _priority = TaskPriority.Normal;
    private List<Guid> _peopleIds = [];
    private Guid? _userId;

    /// <summary>Initializes a new instance of the <see cref="NewTaskViewModel"/> class.</summary>
    /// <param name="tasks">The tasks of the staff.</param>
    /// <param name="session">The session of the user.</param>
    /// <param name="timeProvider">The clock.</param>
    public NewTaskViewModel(StaffTasks tasks, UserSession session, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _tasks = tasks;
        _session = session;
        Today = timeProvider.GetLocalNow().Date;
        Day = Today.AddDays(1);
        Priorities =
        [
            .. _priorities.Select(priority => new ChoiceEntry
            {
                Name = TaskTexts.PriorityOf(priority).Text,
                IsChosen = priority == _priority,
                ChooseCommand = new Command(() => Choose(priority))
            })
        ];
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
    }

    /// <summary>Gets or sets what is to be done.</summary>
    public string Title
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets or sets the details.</summary>
    public string Description
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the names of those the task can be given to.</summary>
    public IReadOnlyList<string> People
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasPeople));
        }
    } = [];

    /// <summary>Gets a value indicating whether the user chooses who does the task.</summary>
    public bool HasPeople => People.Count > 0;

    /// <summary>Gets or sets who does the task, by the place in <see cref="People"/>.</summary>
    public int PersonIndex
    {
        get;
        set => SetProperty(ref field, value);
    } = -1;

    /// <summary>Gets the current day, the first one a task can be due on.</summary>
    public DateTime Today { get; }

    /// <summary>Gets or sets the day the task is due.</summary>
    public DateTime Day
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets the time the task is due.</summary>
    public TimeSpan Time
    {
        get;
        set => SetProperty(ref field, value);
    } = _evening;

    /// <summary>Gets the choice of how important the task is.</summary>
    public IReadOnlyList<ChoiceEntry> Priorities { get; }

    /// <summary>Gets the choices of how often the task comes back.</summary>
    public IReadOnlyList<string> Recurrences { get; } = [.. _recurrences.Select(recurrence => TaskTexts.RecurrenceOf(recurrence))];

    /// <summary>Gets or sets how often the task comes back, by the place in <see cref="Recurrences"/>.</summary>
    public int RecurrenceIndex
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the user checks the task before it is closed.</summary>
    public bool NeedsReview
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the task is not given, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the task is being sent.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that gives the task.</summary>
    public Command SaveCommand { get; }

    /// <summary>Reads those the task can be given to.</summary>
    /// <returns>A task that completes when they can be chosen.</returns>
    public async Task LoadAsync()
    {
        if (_userId is not null)
            return;

        try
        {
            var profile = (await _session.GetProfileAsync(CancellationToken.None)).Value;
            _userId = profile.Id;
            if (profile.Roles?.Any(role => role is UserRole.Administrator or UserRole.Manager) != true)
                return;

            var staff = (await _tasks.ReadStaffAsync(CancellationToken.None)).Value.Where(person => person.Id is not null).ToList();
            _peopleIds = [.. staff.Select(person => person.Id!.Value)];
            People = [.. staff.Select(person => person.Name ?? string.Empty)];
            PersonIndex = _peopleIds.FindIndex(id => id == _userId);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    private void Choose(TaskPriority priority)
    {
        _priority = priority;
        for (var index = 0; index < _priorities.Length; index++)
            Priorities[index].IsChosen = _priorities[index] == priority;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            Message = AppTexts.Get("Tasks.MissingTitle");

            return;
        }

        IsBusy = true;
        Message = null;
        try
        {
            var due = DateTime.SpecifyKind(Day.Date + Time, DateTimeKind.Local);
            await _tasks.CreateAsync(
                new CreateStaffTaskCommand
                {
                    Title = Title.Trim(),
                    Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                    AssigneeId = PersonIndex >= 0 && PersonIndex < _peopleIds.Count ? _peopleIds[PersonIndex] : _userId,
                    DueAtUtc = new DateTimeOffset(due).ToUniversalTime(),
                    Priority = _priority,
                    Recurrence = _recurrences[Math.Max(0, RecurrenceIndex)],
                    NeedsReview = NeedsReview,
                    WatcherIds = []
                },
                CancellationToken.None);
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
